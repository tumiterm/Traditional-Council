// <copyright file="HeadsmenService.cs" company="Forek ICT Services">
//     Copyright © Forek ICT Services.
// </copyright>
// Created By:      Itumeleng Oliphant - (on DESKTOP-72504AI)
// Created Date:    30/May/2025 03:50 PM
// Purpose:         Defines the Headsmen Service

#region Usings
using AutoMapper;
using ForekBase.Domain.Entities.Enums;
using ForekBase.Application.Common.Utility;
using ForekBase.Application.Common.Interfaces;
using ForekBase.Domain.Entities;
using ForekBase.Domain.Entities.Common;
using ForekBase.Domain.Entities.ViewModels;
using ForekBase.Domain.Entities.ViewModels.TraditionalLeaders;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
#endregion

namespace ForekBase.Application.Service.TraditionalLeaders
{
    public class HeadsmenService : IHeadsmenService
    {
        #region Fields

        /// <summary>
        /// The unit of work used for accessing repositories and committing changes.
        /// </summary>
        private readonly IUnitOfWork _context;

        /// <summary>
        /// Logger instance for logging service operations and errors.
        /// </summary
        private readonly ILogger<HeadsmenService> _logger;

        /// <summary>
        /// Auto-Mapper instance for for mapping.
        /// </summary
        private readonly IMapper _mapper;
        private readonly ICurrentUserContext _currentUser;

        /// <summary>Audit actor used when no user is attached to the request.</summary>
        private const string SystemActor = "System";
        #endregion

        /// <summary>
        /// Initializes a new instance of the <see cref="HeadsmenService"/> class.
        /// </summary>
        /// <param name="context">The unit of work for data access and persistence.</param>
        /// <param name="logger">The logger used for logging operations.</param>
        public HeadsmenService(
            IUnitOfWork context,
            ILogger<HeadsmenService> logger,
            IMapper mapper,
            ICurrentUserContext currentUser)
        {
            _context = context ?? throw new ArgumentNullException(nameof(context));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
            _mapper = mapper ?? throw new ArgumentNullException(nameof(mapper));
            _currentUser = currentUser ?? throw new ArgumentNullException(nameof(currentUser));
        }

        /// <summary>
        /// Adds a new headsman to the database if one with the same full name and last name does not already exist.
        /// </summary>
        /// <param name="headsmenViewModel">The view model containing headsman details to be added.</param>
        /// <returns>
        /// A <see cref="ValidationResponse"/> indicating the result of the operation.
        /// Returns an error message if the input is null, the headsman already exists,
        /// or if an error occurs during creation.
        /// </returns>
        /// <exception cref="Exception">Thrown when an unexpected error occurs during the operation.</exception>
        public async Task<ValidationResponse> AddHeadsmenAsync(HeadsmenViewModel headsmenViewModel)
        {
            if (headsmenViewModel == null)
            {
                return new ValidationResponse("Input data is null");
            }

            // Shares the rules with every other person record; nothing validated a headman
            // before, so a blank name or an invented ID number was accepted.
            PersonValidation.Normalize(headsmenViewModel);
            var validation = PersonValidation.Validate(headsmenViewModel, requireIdNumber: false);

            if (validation.IsError)
            {
                _logger.LogInformation("Rejected headman: {Reason}", validation.ErrorDescription);
                return validation;
            }

            if (headsmenViewModel.ChiefId == Guid.Empty)
            {
                return new ValidationResponse("A senior traditional leader must be selected.");
            }

            if (headsmenViewModel.AppointedDate == default)
            {
                return new ValidationResponse("An appointment date is required.");
            }

            if (headsmenViewModel.AppointedDate.Date > DateTime.UtcNow.Date)
            {
                return new ValidationResponse("The appointment date cannot be in the future.");
            }

            // Identity first where one was supplied. The only check used to be on
            // FullName + LastName, so two different people who happen to share a name could
            // never both be headmen, while the same person could be added twice under a
            // slightly different spelling.
            if (!string.IsNullOrWhiteSpace(headsmenViewModel.IDNumber))
            {
                // Scoped to serving headmen, which is what the filtered unique index
                // enforces. A headman whose tenure has ended must not stand in the way of a
                // later record for the same person - that is the whole point of freeing the
                // number when the standing ends, and the check used to ignore it.
                var idNumber = headsmenViewModel.IDNumber;
                var idTaken = await _context.Headsmen.DoesEntityExistAsync<Headsman>(
                    h => h.IDNumber == idNumber && h.IsActive);

                if (idTaken)
                {
                    return new ValidationResponse($"A headman with ID number '{idNumber}' already exists.");
                }
            }

            try
            {
                var actor = GetActor();
                var timestamp = DateTime.UtcNow;

                var headsman = new Headsman
                {
                    Id = Guid.NewGuid(),
                    Title = headsmenViewModel.Title,
                    FullName = headsmenViewModel.FullName,
                    LastName = headsmenViewModel.LastName,
                    IDNumber = headsmenViewModel.IDNumber,
                    AppointedDate = headsmenViewModel.AppointedDate,
                    AppointmentStatus = headsmenViewModel.AppointmentStatus,

                    // Only the foreign key. Assigning the view model's Chief and Villages
                    // entities attached detached graphs to the context, so saving a headman
                    // could try to re-insert the chief and rewrite villages from stale
                    // copies. Villages are linked from the village side, via Village.HeadsmenId.
                    ChiefId = headsmenViewModel.ChiefId,

                    CreatedBy = actor,
                    CreatedOn = timestamp,
                    ModifiedBy = actor,
                    ModifiedOn = timestamp,

                    // IsActive follows the standing. This was hardcoded `true` while
                    // AppointmentStatus came off the form, so a headman could be registered as
                    // retired, deceased or dismissed and still count as serving - the same
                    // defect found in ChiefService and CouncillorService. `tms_local` held two
                    // such headmen, both retired, both still holding live jurisdictions.
                    //
                    // Registering someone whose tenure has already ended is legitimate - a
                    // predecessor captured for the record - so it is allowed. The two columns
                    // disagreeing is not.
                    IsActive = !EndsTenure(headsmenViewModel.AppointmentStatus),
                };

                var result = await _context.Headsmen.CreateEntityAsync(headsman);

                if (result == null)
                {
                    return new ValidationResponse("Something went wrong while creating the headsman");
                }

                // The appointment is the first line of the headman's history, so a register
                // that has always had one can show where every tenure began.
                await AppendChangeAsync(
                    headsman,
                    eHeadsmanChangeType.Appointment,
                    previous: null,
                    newValue: headsman.AppointmentStatus.GetDisplayName(),
                    reason: null,
                    authority: null,
                    effective: headsman.AppointedDate.Date,
                    actor: actor);

                var finalResults = await _context.SaveChangesAsync();

                return new ValidationResponse();

            }
            catch (Exception ex)
            {
                // Rethrowing new Exception(ex.Message) discarded the exception type and the
                // whole stack trace.
                _logger.LogError(ex, "Failed to add a headman.");
                return new ValidationResponse("An unexpected error occurred while adding the headman.");
            }
        }

        /// <summary>
        /// Retrieves a list of all headsmen from the database, including their associated chief information.
        /// </summary>
        /// <returns>
        /// A task that represents the asynchronous operation. 
        /// The task result contains a collection of <see cref="HeadsmenViewModel"/> representing the headsmen data.
        /// </returns>
        public async Task<IEnumerable<HeadsmenViewModel>> GetHeadsmenAsync()
        {
            try
            {
                var headsmen = await _context.Headsmen.GetAllAsync<Headsman>(
                    sort: q => q.OrderBy(h => h.LastName).ThenBy(h => h.FullName),
                    includes: "Chief,Jurisdictions,Jurisdictions.Village,Jurisdictions.VillageSection");

                if (headsmen == null || headsmen.Count == 0)
                {
                    return Enumerable.Empty<HeadsmenViewModel>();
                }

                return headsmen.Select(hm => new HeadsmenViewModel
                {
                    Id = hm.Id,
                    Title = hm.Title,
                    FullName = hm.FullName,
                    LastName = hm.LastName,
                    IDNumber = hm.IDNumber,
                    AppointmentStatus = hm.AppointmentStatus,

                    // Projected so the register can tell a serving headman from a departed
                    // one. It listed every headman with no way to distinguish them, because
                    // this was never carried through.
                    IsActive = hm.IsActive,
                    Chief = hm.Chief,
                    ChiefId = hm.ChiefId,
                    // The areas this headman covers, read off the jurisdiction rows rather
                    // than a Villages collection: a jurisdiction may be a whole village or one
                    // section within it.
                    Jurisdictions = hm.Jurisdictions == null
                        ? new List<string>()
                        : hm.Jurisdictions
                            .Where(j => j.IsActive && j.Village != null)
                            .Select(j => j.VillageSection == null
                                ? j.Village.Name
                                : $"{j.VillageSection.SectionName}, {j.Village.Name}")
                            .OrderBy(s => s)
                            .ToList(),
                    // Was hardcoded to DateTime.Now, so every headman in the list showed
                    // today as their appointment date.
                    AppointedDate = hm.AppointedDate,
                }).ToList();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to retrieve headsmen.");
                return Enumerable.Empty<HeadsmenViewModel>();
            }
        }

        /// <summary>
        /// Retrieves a specific headsman by their unique identifier, including associated chief information.
        /// </summary>
        /// <param name="id">The unique identifier of the headsman.</param>
        /// <returns>
        /// A task that represents the asynchronous operation. 
        /// The task result contains a <see cref="HeadsmenViewModel"/> representing the headsman data.
        /// </returns>
        /// <exception cref="ArgumentNullException">Thrown when the provided <paramref name="id"/> is empty.</exception>
        public async Task<HeadsmenViewModel> GetHeadsmenByIdAsync(Guid id)
        {
            if(id == Guid.Empty)
            {
                throw new ArgumentNullException(nameof(id));    
            }

            var headsman = await _context.Headsmen.GetEntityAsync<Headsman>(hm => hm.Id == id, includes: "Chief");

            var getHeadsmen = _mapper.Map<HeadsmenViewModel>(headsman);

            return getHeadsmen;
        }

        /// <summary>
        /// Asynchronously retrieves a collection of headsmen formatted for selection controls,
        /// </summary>
        /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
        /// <returns>
        /// A task that represents the asynchronous operation. The task result contains a collection of <see cref="SelectViewModel"/> instances.
        /// </returns>
        public async Task<IEnumerable<SelectViewModel>> GetHeadsmanForSelectAsync(CancellationToken cancellationToken = default)
        {
            try
            {
                // Was routed through _context.Ward -- the ward repository -- and only worked
                // because the generic methods resolve the set from their own type parameter.
                // The includes were pointless alongside a projection, too.
                var headsmen = await _context.Headsmen.GetAllByAsync<Headsman, HeadsmanNameProjection>(
                    filter: hm => hm.IsActive,
                    selector: hm => new HeadsmanNameProjection
                    {
                        Id = hm.Id,
                        Title = hm.Title,
                        FullName = hm.FullName,
                        LastName = hm.LastName,
                    },
                    sort: q => q.OrderBy(hm => hm.LastName).ThenBy(hm => hm.FullName),
                    cancellationToken: cancellationToken);

                if (headsmen == null || headsmen.Count == 0)
                {
                    return Enumerable.Empty<SelectViewModel>();
                }

                // Composed in memory. Interpolating hm.Title inside the projection made it
                // part of the SQL, where the enum is its underlying integer, so dropdowns
                // read "3 - Tumelo Dlamini".
                return headsmen
                    .Select(hm => new SelectViewModel
                    {
                        Id = hm.Id,
                        DisplayText = PersonValidation.ToDisplayName(hm),
                    })
                    .ToList();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to retrieve headsmen for selection.");
                return Enumerable.Empty<SelectViewModel>();
            }
        }

        /// <summary>
        /// Updates an existing headman.
        /// </summary>
        /// <param name="headsmenViewModel">The updated details.</param>
        /// <returns>A <see cref="ValidationResponse"/> describing the outcome.</returns>
        /// <remarks>Previously threw <see cref="NotImplementedException"/>.</remarks>
        public async Task<ValidationResponse> UpdateHeadsmen(HeadsmenViewModel headsmenViewModel)
        {
            if (headsmenViewModel == null || headsmenViewModel.Id == Guid.Empty)
            {
                return new ValidationResponse("A headman must be identified.");
            }

            PersonValidation.Normalize(headsmenViewModel);
            var validation = PersonValidation.Validate(headsmenViewModel, requireIdNumber: false);

            if (validation.IsError)
            {
                return validation;
            }

            try
            {
                var headsman = await _context.Headsmen.GetEntityAsync<Headsman>(
                    hm => hm.Id == headsmenViewModel.Id, asNoTracking: false);

                if (headsman == null)
                {
                    return new ValidationResponse("Headman not found.");
                }

                if (!string.IsNullOrWhiteSpace(headsmenViewModel.IDNumber))
                {
                    var idNumber = headsmenViewModel.IDNumber;
                    var taken = await _context.Headsmen.DoesEntityExistAsync<Headsman>(
                        h => h.IDNumber == idNumber && h.Id != headsman.Id && h.IsActive);

                    if (taken)
                    {
                        return new ValidationResponse("Another headman already has that ID number.");
                    }
                }

                var actor = GetActor();

                headsman.Title = headsmenViewModel.Title;
                headsman.FullName = headsmenViewModel.FullName;
                headsman.LastName = headsmenViewModel.LastName;
                headsman.IDNumber = headsmenViewModel.IDNumber;
                headsman.AppointedDate = headsmenViewModel.AppointedDate;

                // AppointmentStatus is deliberately NOT taken from the edit form any more.
                // It used to be, which made the edit screen a silent way to end someone's
                // tenure: the status moved, IsActive did not follow, no reason was recorded
                // and nothing appeared in any history. A standing now changes only through
                // SetStatusAsync, which does all four. ChiefService and CouncillorService
                // already worked this way; this module was the one that did not.
                headsman.ModifiedBy = actor;
                headsman.ModifiedOn = DateTime.UtcNow;

                // Only the foreign key, never the Chief entity carried on the view model.
                if (headsmenViewModel.ChiefId != Guid.Empty)
                {
                    headsman.ChiefId = headsmenViewModel.ChiefId;
                }

                await _context.SaveChangesAsync();

                _logger.LogInformation("Updated headman {HeadsmanId}.", headsman.Id);

                return new ValidationResponse { Message = "Headman updated." };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to update headman {HeadsmanId}.", headsmenViewModel.Id);
                return new ValidationResponse("An error occurred while updating the headman.");
            }
        }

        /// <summary>
        /// Records a change in a headman's standing, and releases their jurisdictions when
        /// the standing ends their tenure.
        /// </summary>
        /// <param name="id">The headman.</param>
        /// <param name="status">The standing to record.</param>
        /// <param name="reason">Why. Required when the standing ends the tenure.</param>
        /// <param name="effectiveOn">When it took effect. Defaults to today.</param>
        /// <param name="authority">Under whose authority, where one applies.</param>
        /// <param name="cancellationToken">A token to observe while waiting.</param>
        /// <returns>A <see cref="ValidationResponse"/> describing the outcome.</returns>
        /// <remarks>
        /// The module had no path of this kind at all. A standing could only be changed on
        /// the edit form, which moved the column and nothing else - so a retired headman kept
        /// their jurisdictions, kept their identification number, and left no record of when
        /// or why the tenure ended. All four now move together, in one save.
        /// </remarks>
        public async Task<ValidationResponse> SetStatusAsync(
            Guid id,
            eAppointmentStatus status,
            string reason,
            DateTime? effectiveOn = null,
            string authority = null,
            CancellationToken cancellationToken = default)
        {
            if (id == Guid.Empty)
            {
                return new ValidationResponse("A headman identifier is required.");
            }

            if (EndsTenure(status) && string.IsNullOrWhiteSpace(reason))
            {
                return new ValidationResponse(
                    $"A reason is required to record a headman as {status.GetDisplayName().ToLowerInvariant()}.");
            }

            if (effectiveOn.HasValue && effectiveOn.Value.Date > DateTime.UtcNow.Date)
            {
                return new ValidationResponse("A change in standing cannot take effect in the future.");
            }

            try
            {
                var headsman = await _context.Headsmen.GetEntityAsync<Headsman>(
                    h => h.Id == id, asNoTracking: false, cancellationToken: cancellationToken);

                if (headsman == null)
                {
                    return new ValidationResponse("Headman not found.");
                }

                if (headsman.AppointmentStatus == status)
                {
                    return new ValidationResponse(
                        $"{PersonValidation.ToDisplayName(headsman)} is already recorded as {status.GetDisplayName().ToLowerInvariant()}.");
                }

                // A tenure that has ended is not reinstated - returning to office is a new
                // appointment. A suspension is the exception: it does not end the tenure, so
                // coming back from one is a reinstatement and is allowed.
                if (!EndsTenure(status) && EndsTenure(headsman.AppointmentStatus))
                {
                    return new ValidationResponse(
                        $"{PersonValidation.ToDisplayName(headsman)}'s tenure ended ({headsman.AppointmentStatus.GetDisplayName().ToLowerInvariant()}). "
                        + "Record a new appointment rather than changing this one.");
                }

                var actor = GetActor();
                var effective = (effectiveOn ?? DateTime.UtcNow).Date;
                var previous = headsman.AppointmentStatus;

                headsman.AppointmentStatus = status;
                headsman.ModifiedBy = actor;
                headsman.ModifiedOn = DateTime.UtcNow;

                // IsActive follows the standing, which is also what frees the identification
                // number: the duplicate index is filtered on it.
                headsman.IsActive = !EndsTenure(status);

                await AppendChangeAsync(
                    headsman,
                    eHeadsmanChangeType.Status,
                    previous.GetDisplayName(),
                    status.GetDisplayName(),
                    Trimmed(reason),
                    Trimmed(authority),
                    effective,
                    actor,
                    cancellationToken);

                // The jurisdictions go with the tenure. A headman who has retired does not
                // still administer a village, and leaving the assignment in place meant the
                // village showed a serving headman who was not one. Each release is recorded,
                // so the history says which areas fell to the senior leader and when.
                if (EndsTenure(status))
                {
                    await ReleaseJurisdictionsAsync(headsman, Trimmed(reason), effective, actor, cancellationToken);
                }

                await _context.SaveChangesAsync(cancellationToken);

                _logger.LogInformation(
                    "Headman {Name} moved from {Previous} to {Status} by {Actor}. Reason: {Reason}",
                    PersonValidation.ToDisplayName(headsman),
                    previous,
                    status,
                    actor,
                    Trimmed(reason) ?? "(none given)");

                return new ValidationResponse();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to set the status of headman {HeadsmanId}.", id);
                return new ValidationResponse("An unexpected error occurred while changing the headman's standing.");
            }
        }

        /// <summary>Returns a headman's recorded history, oldest first.</summary>
        /// <param name="id">The headman.</param>
        /// <param name="cancellationToken">A token to observe while waiting.</param>
        /// <returns>The recorded changes.</returns>
        public async Task<IEnumerable<HeadsmanChangeViewModel>> GetHistoryAsync(
            Guid id, CancellationToken cancellationToken = default)
        {
            var changes = await _context.HeadsmanChange.GetAllAsync<HeadsmanChange>(
                filter: c => c.HeadsmanId == id, cancellationToken: cancellationToken);

            return changes
                .OrderBy(c => c.EffectiveOn)
                .ThenBy(c => c.CreatedOn)
                .Select(c => new HeadsmanChangeViewModel
                {
                    Id = c.Id,
                    HeadsmanId = c.HeadsmanId,
                    ChangeType = c.ChangeType,
                    What = c.ChangeType.GetDisplayName(),
                    PreviousValue = c.PreviousValue,
                    NewValue = c.NewValue,
                    Reason = c.Reason,
                    Authority = c.Authority,
                    EffectiveOn = c.EffectiveOn,
                    RecordedBy = c.CreatedBy,
                    RecordedOn = c.CreatedOn,
                })
                .ToList();
        }

        /// <summary>
        /// Ends every jurisdiction a departing headman still holds, recording each.
        /// </summary>
        /// <param name="headsman">The departing headman.</param>
        /// <param name="reason">Why the tenure ended.</param>
        /// <param name="effective">When it took effect.</param>
        /// <param name="actor">Who recorded it.</param>
        /// <param name="cancellationToken">A token to observe while waiting.</param>
        private async Task ReleaseJurisdictionsAsync(
            Headsman headsman,
            string reason,
            DateTime effective,
            string actor,
            CancellationToken cancellationToken)
        {
            var held = await _context.HeadmanJurisdiction.GetAllAsync<HeadmanJurisdiction>(
                filter: j => j.HeadsmanId == headsman.Id && j.IsActive,
                includes: "Village,VillageSection",
                asNoTracking: false,
                cancellationToken: cancellationToken);

            foreach (var jurisdiction in held)
            {
                jurisdiction.IsActive = false;
                jurisdiction.ModifiedBy = actor;
                jurisdiction.ModifiedOn = DateTime.UtcNow;

                await AppendChangeAsync(
                    headsman,
                    eHeadsmanChangeType.Jurisdiction,
                    previous: jurisdiction.Name,
                    newValue: null,
                    reason: reason,
                    authority: null,
                    effective: effective,
                    actor: actor,
                    cancellationToken);
            }
        }

        /// <summary>Appends one history row. Does not save.</summary>
        /// <param name="headsman">The headman the change belongs to.</param>
        /// <param name="type">What kind of change this is.</param>
        /// <param name="previous">The value before.</param>
        /// <param name="newValue">The value after.</param>
        /// <param name="reason">Why.</param>
        /// <param name="authority">Under whose authority.</param>
        /// <param name="effective">When it took effect.</param>
        /// <param name="actor">Who recorded it.</param>
        /// <param name="cancellationToken">A token to observe while waiting.</param>
        /// <remarks>
        /// Deliberately does not save, so the change and the record of it land in one
        /// <c>SaveChanges</c> or neither. A standing that moved without its history row would
        /// be exactly the hole this table was added to close.
        /// </remarks>
        private async Task AppendChangeAsync(
            Headsman headsman,
            eHeadsmanChangeType type,
            string previous,
            string newValue,
            string reason,
            string authority,
            DateTime effective,
            string actor,
            CancellationToken cancellationToken = default)
        {
            await _context.HeadsmanChange.CreateEntityAsync(
                new HeadsmanChange
                {
                    Id = Guid.NewGuid(),
                    HeadsmanId = headsman.Id,
                    ChangeType = type,
                    PreviousValue = previous,
                    NewValue = newValue,
                    Reason = reason,
                    Authority = authority,
                    EffectiveOn = effective,
                    Name = type == eHeadsmanChangeType.Appointment
                        ? $"Appointed {newValue}"
                        : $"{previous ?? "(none)"} to {newValue ?? "(none)"}",
                    CreatedBy = actor,
                    ModifiedBy = actor,
                },
                cancellationToken: cancellationToken);
        }

        /// <summary>
        /// Whether a standing ends the headman's tenure.
        /// </summary>
        /// <param name="status">The standing.</param>
        /// <returns><see langword="true"/> when the tenure is over.</returns>
        /// <remarks>
        /// The same five the chief and the councillor use. <b>Suspended is absent on
        /// purpose</b>: a suspended headman has not lost the office, so they keep their
        /// jurisdictions and their identification number stays claimed.
        /// </remarks>
        private static bool EndsTenure(eAppointmentStatus status)
            => status is eAppointmentStatus.Resigned
                or eAppointmentStatus.Retired
                or eAppointmentStatus.Deceased
                or eAppointmentStatus.Dismissed
                or eAppointmentStatus.TermExpired;

        /// <summary>Returns <paramref name="value"/> trimmed, or null when it holds nothing.</summary>
        /// <param name="value">The value to trim.</param>
        /// <returns>The trimmed value, or null.</returns>
        private static string Trimmed(string value)
            => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

        /// <summary>Returns the acting user for audit fields.</summary>
        private string GetActor()
        {
            var name = _currentUser.Principal?.Identity?.Name;
            return string.IsNullOrWhiteSpace(name) ? SystemActor : name;
        }

        /// <summary>Narrow projection used to build selection lists.</summary>
        public sealed class HeadsmanNameProjection : Domain.Entities.Common.IPerson
        {
            /// <summary>Gets or sets the headman identifier.</summary>
            public Guid Id { get; set; }

            /// <inheritdoc />
            public eTitle Title { get; set; }

            /// <inheritdoc />
            public string FullName { get; set; }

            /// <inheritdoc />
            public string LastName { get; set; }

            /// <inheritdoc />
            public string IDNumber { get; set; }
        }
    }
}
