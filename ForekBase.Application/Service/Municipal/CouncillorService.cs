// <copyright file="CouncillorService.cs" company="Forek ICT Services">
//     Copyright © Forek ICT Services.
// </copyright>
// Created By:      Itumeleng Oliphant - (on DESKTOP-72504AI)
// Created Date:    30/05/2025 15:20 PM
// Purpose:         Defines the CouncillorService implementation

#region Usings
using AutoMapper;
using ForekBase.Application.Common.Interfaces;
using ForekBase.Application.Common.Utility;
using ForekBase.Domain.Entities;
using ForekBase.Domain.Entities.Common;
using ForekBase.Domain.Entities.Enums;
using ForekBase.Domain.Entities.ViewModels;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
#endregion

namespace ForekBase.Application.Service.Municipal
{
    /// <summary>
    /// Service responsible for managing municipal councillor records.
    /// </summary>
    /// <remarks>
    /// Module 04 Phase A: the councillor record itself. What this service could do before was
    /// add a councillor and read one by id. <c>GetAllCouncillorsAsync</c> was
    /// <c>throw new NotImplementedException()</c>, so once a councillor was registered there
    /// was no way to see them, and there was no update at all.
    /// </remarks>
    public class CouncillorService : ICouncillorService
    {
        #region Private Fields
        private readonly IUnitOfWork _context;
        private readonly ILogger<CouncillorService> _logger;
        private readonly IMapper _mapper;
        private readonly ICurrentUserContext _currentUser;

        /// <summary>Recorded as the actor when no user is signed in.</summary>
        private const string SystemActor = "System";
        #endregion

        /// <summary>
        /// Initializes a new instance of the <see cref="CouncillorService"/> class.
        /// </summary>
        /// <param name="context">The database context.</param>
        /// <param name="logger">The logger instance.</param>
        /// <param name="mapper">The auto mapper instance.</param>
        /// <param name="currentUser">The signed-in user, for the audit columns.</param>
        public CouncillorService(IUnitOfWork context, ILogger<CouncillorService> logger, IMapper mapper, ICurrentUserContext currentUser)
        {
            _context = context;
            _logger = logger;
            _mapper = mapper;
            _currentUser = currentUser ?? throw new ArgumentNullException(nameof(currentUser));
        }

        /// <summary>
        /// Registers a new councillor.
        /// </summary>
        /// <param name="councillorViewModel">The councillor's details.</param>
        /// <param name="cancellationToken">A token to observe while waiting.</param>
        /// <returns>A <see cref="ValidationResponse"/> indicating the result.</returns>
        public async Task<ValidationResponse> AddCouncillorAsync(CouncillorViewModel councillorViewModel, CancellationToken cancellationToken = default)
        {
            if (councillorViewModel == null)
            {
                return new ValidationResponse("Input data is null");
            }

            // The same name and identity rules every other person record is held to -
            // including the South African ID structural check, which a councillor escaped
            // entirely while chiefs and headmen did not.
            PersonValidation.Normalize(councillorViewModel);

            var personCheck = PersonValidation.Validate(
                councillorViewModel,
                isForeignNational: councillorViewModel.IsForeignNational,
                requireIdNumber: true);

            if (personCheck.IsError)
            {
                return personCheck;
            }

            var municipalityCheck = await ValidateMunicipalityAsync(councillorViewModel.MunicipalityId, cancellationToken);

            if (municipalityCheck.IsError)
            {
                return municipalityCheck;
            }

            var termCheck = ValidateTerm(councillorViewModel);

            if (termCheck.IsError)
            {
                return termCheck;
            }

            var wardCheck = await ValidateWardAsync(councillorViewModel, councillorId: null, cancellationToken);

            if (wardCheck.IsError)
            {
                return wardCheck;
            }

            // Was queried through _context.Ward - the ward repository, for a councillor. It
            // worked only because the generic member takes the entity type, which is how the
            // mistake survived. The duplicate rule covers ACTIVE councillors, matching the
            // filtered unique index behind it: the same person may appear again for a later
            // term.
            var duplicate = await _context.Councillor.DoesEntityExistAsync<Councillor>(
                c => c.IdNumber == councillorViewModel.IdNumber && c.IsActive, cancellationToken);

            if (duplicate)
            {
                return new ValidationResponse(
                    $"An active councillor with ID number '{councillorViewModel.IdNumber}' is already registered.");
            }

            try
            {
                var actor = GetActor();

                var councillor = new Councillor
                {
                    Id = Guid.NewGuid(),
                    Title = councillorViewModel.Title,
                    FullName = councillorViewModel.FullName,
                    LastName = councillorViewModel.LastName,
                    IdNumber = councillorViewModel.IdNumber,
                    Gender = councillorViewModel.Gender,
                    Race = councillorViewModel.Race,
                    CouncillorType = councillorViewModel.CouncillorType,
                    PartyAffiliation = Trimmed(councillorViewModel.PartyAffiliation),
                    ContactNumber = Trimmed(councillorViewModel.ContactNumber),
                    Email = Trimmed(councillorViewModel.Email),
                    MunicipalityId = councillorViewModel.MunicipalityId,

                    // Municipality is NOT assigned from the view model. It used to be, which
                    // let a posted form carry an entity graph into a table every council in
                    // the system shares.
                    TermStartDate = councillorViewModel.TermStartDate,
                    TermEndDate = councillorViewModel.TermEndDate,
                    ElectionDate = councillorViewModel.ElectionDate,
                    AppointmentStatus = councillorViewModel.AppointmentStatus,
                    CreatedBy = actor,
                    ModifiedBy = actor,

                    // IsActive follows the standing, exactly as SetStatusAsync makes it. It was
                    // hardcoded `true` while AppointmentStatus came off the form, so a
                    // councillor could be registered as resigned, retired or term-expired and
                    // still count as serving. The same defect was in ChiefService and is fixed
                    // there in the same change.
                    IsActive = !LeavesOffice(councillorViewModel.AppointmentStatus),
                };

                var result = await _context.Councillor.CreateEntityAsync(councillor, cancellationToken: cancellationToken);

                if (result == null)
                {
                    return new ValidationResponse("Something went wrong while creating the councillor");
                }

                // A ward councillor named a ward on the form, so the assignment is created in
                // the same save. The ward rule is checked above, before anything is written.
                //
                // Someone registered with a standing that has already ended does NOT take the
                // ward. The assignment would be substantive and open-ended, and the ward's
                // occupancy index is filtered on exactly that - so a councillor captured as
                // resigned for the historical record would hold the ward against the person
                // actually serving it, and the refusal would arrive when the real councillor
                // was registered rather than here.
                if (councillorViewModel.CouncillorType == eCouncillorType.WardCouncillor
                    && councillorViewModel.WardId.HasValue
                    && !LeavesOffice(councillorViewModel.AppointmentStatus))
                {
                    await _context.CouncillorWard.CreateEntityAsync(
                        new CouncillorWard
                        {
                            Id = Guid.NewGuid(),
                            CouncillorId = councillor.Id,
                            WardId = councillorViewModel.WardId.Value,
                            StartedOn = councillorViewModel.TermStartDate.Date,
                            IsSubstantive = true,
                            Name = PersonValidation.ToDisplayName(councillor),
                            CreatedBy = actor,
                            ModifiedBy = actor,
                        },
                        cancellationToken: cancellationToken);
                }

                await _context.SaveChangesAsync(cancellationToken);

                _logger.LogInformation(
                    "Councillor {Name} ({IdNumber}) registered by {Actor}.",
                    PersonValidation.ToDisplayName(councillor),
                    councillor.IdNumber,
                    actor);

                return new ValidationResponse();
            }
            catch (DbUpdateException ex)
            {
                _logger.LogWarning(ex, "Councillor was refused by the database on insert.");
                return new ValidationResponse(
                    "That councillor could not be registered - an active councillor with that ID number already exists.");
            }
            catch (Exception ex)
            {
                // Was `throw new Exception(ex.Message)`, which discarded the type and stack
                // and escaped the service, so the controller's error handling never ran.
                _logger.LogError(ex, "Failed to add councillor.");
                return new ValidationResponse("An unexpected error occurred while adding the councillor.");
            }
        }

        /// <summary>
        /// Updates a councillor's personal, contact and office details.
        /// </summary>
        /// <param name="councillorViewModel">The updated details.</param>
        /// <param name="cancellationToken">A token to observe while waiting.</param>
        /// <returns>A <see cref="ValidationResponse"/> indicating the result.</returns>
        /// <remarks>
        /// New. A councillor could not be corrected after registration - there was no update
        /// method, and the view model carried no identifier to address one to.
        /// <para>
        /// The appointment status is not among the fields. Resigning, suspending or retiring
        /// a councillor is a recorded event with a reason and a date, not a dropdown on an
        /// edit form; that is Phase C.
        /// </para>
        /// </remarks>
        public async Task<ValidationResponse> UpdateCouncillorAsync(CouncillorViewModel councillorViewModel, CancellationToken cancellationToken = default)
        {
            if (councillorViewModel == null)
            {
                return new ValidationResponse("Input data is null");
            }

            if (councillorViewModel.Id == Guid.Empty)
            {
                return new ValidationResponse("No councillor was identified.");
            }

            PersonValidation.Normalize(councillorViewModel);

            var personCheck = PersonValidation.Validate(
                councillorViewModel,
                isForeignNational: councillorViewModel.IsForeignNational,
                requireIdNumber: true);

            if (personCheck.IsError)
            {
                return personCheck;
            }

            var municipalityCheck = await ValidateMunicipalityAsync(councillorViewModel.MunicipalityId, cancellationToken);

            if (municipalityCheck.IsError)
            {
                return municipalityCheck;
            }

            var termCheck = ValidateTerm(councillorViewModel);

            if (termCheck.IsError)
            {
                return termCheck;
            }

            var wardCheck = await ValidateWardAsync(councillorViewModel, councillorViewModel.Id, cancellationToken);

            if (wardCheck.IsError)
            {
                return wardCheck;
            }

            try
            {
                var councillor = await _context.Councillor.GetEntityAsync<Councillor>(
                    c => c.Id == councillorViewModel.Id, asNoTracking: false, cancellationToken: cancellationToken);

                if (councillor == null)
                {
                    return new ValidationResponse("Councillor not found.");
                }

                if (!string.Equals(councillor.IdNumber, councillorViewModel.IdNumber, StringComparison.OrdinalIgnoreCase)
                    && await _context.Councillor.DoesEntityExistAsync<Councillor>(
                        c => c.IdNumber == councillorViewModel.IdNumber && c.IsActive && c.Id != councillor.Id,
                        cancellationToken))
                {
                    return new ValidationResponse(
                        $"An active councillor with ID number '{councillorViewModel.IdNumber}' is already registered.");
                }

                var previousParty = councillor.PartyAffiliation;

                councillor.Title = councillorViewModel.Title;
                councillor.FullName = councillorViewModel.FullName;
                councillor.LastName = councillorViewModel.LastName;
                councillor.IdNumber = councillorViewModel.IdNumber;
                councillor.Gender = councillorViewModel.Gender;
                councillor.Race = councillorViewModel.Race;
                councillor.CouncillorType = councillorViewModel.CouncillorType;
                councillor.PartyAffiliation = Trimmed(councillorViewModel.PartyAffiliation);
                councillor.ContactNumber = Trimmed(councillorViewModel.ContactNumber);
                councillor.Email = Trimmed(councillorViewModel.Email);
                councillor.MunicipalityId = councillorViewModel.MunicipalityId;
                councillor.TermStartDate = councillorViewModel.TermStartDate;
                councillor.TermEndDate = councillorViewModel.TermEndDate;
                councillor.ElectionDate = councillorViewModel.ElectionDate;
                var actor = GetActor();
                councillor.ModifiedBy = actor;
                councillor.ModifiedOn = DateTime.UtcNow;

                await _context.Councillor.UpdateEntityAsync(councillor, cancellationToken: cancellationToken);

                // Recorded before the save, so the change and the new value land together.
                await RecordPartyChangeAsync(councillor, previousParty, councillor.PartyAffiliation, actor, cancellationToken);

                var wardChange = await ApplyWardChangeAsync(councillor, councillorViewModel, actor, cancellationToken);

                if (wardChange.IsError)
                {
                    return wardChange;
                }

                // One save at the end, covering the councillor, any party change and any ward
                // change together. The party change used to ride on the save inside the ward
                // change, so an edit that altered only the party was never written.
                await _context.SaveChangesAsync(cancellationToken);

                _logger.LogInformation("Updated councillor {CouncillorId}.", councillor.Id);

                return new ValidationResponse();
            }
            catch (DbUpdateException ex)
            {
                _logger.LogWarning(ex, "Councillor {CouncillorId} was refused by the database on update.", councillorViewModel.Id);
                return new ValidationResponse(
                    "That councillor could not be saved - an active councillor with that ID number already exists.");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "An error occurred while updating councillor {CouncillorId}.", councillorViewModel.Id);
                return new ValidationResponse("An error occurred while updating the councillor.");
            }
        }

        /// <summary>
        /// Retrieves councillors, optionally searched and filtered.
        /// </summary>
        /// <param name="search">Free text matched against name, surname, ID number and party.</param>
        /// <param name="municipalityId">Limit to one municipality.</param>
        /// <param name="councillorType">Limit to Ward or PR councillors.</param>
        /// <param name="appointmentStatus">Limit to one appointment status.</param>
        /// <param name="includeFormer">Include councillors no longer active.</param>
        /// <param name="cancellationToken">A token to observe while waiting.</param>
        /// <returns>The matching councillors.</returns>
        /// <remarks>
        /// This was <c>throw new NotImplementedException()</c>. Requirements 49, 50 and 51
        /// all rest on it, and so does being able to see a councillor at all.
        /// <para>
        /// The search runs in the database rather than over a materialised list: the filter
        /// is composed into the query and only matching rows come back.
        /// </para>
        /// </remarks>
        public async Task<IEnumerable<CouncillorViewModel>> GetAllCouncillorsAsync(
            string search = null,
            Guid? municipalityId = null,
            eCouncillorType? councillorType = null,
            eAppointmentStatus? appointmentStatus = null,
            bool includeFormer = false,
            CancellationToken cancellationToken = default)
        {
            try
            {
                var term = Trimmed(search);

                // Councillor is shared across tenants, so the global query filter does not
                // narrow this - the scoping is done here instead, and it has to be, because
                // it depends on the wards this council has declared rather than on a column.
                //
                // A councillor is this council's business when either:
                //   - they hold, or held, one of the municipal wards the council declared; or
                //   - they are a PR councillor in a municipality where the council has at
                //     least one declared ward. A PR councillor holds no ward by definition,
                //     so a ward-only rule would hide every one of them from everyone.
                //
                // A council that has declared no municipal wards sees no councillors. That is
                // deliberate: the alternative - showing everything until the wards are
                // declared - is the failure mode that made 40-odd entities readable across
                // every council before tenant isolation.
                var declaredWards = await _context.TraditionalCouncilMunicipalWard
                    .GetAllByAsync<TraditionalCouncilMunicipalWard, Guid>(
                        filter: w => w.IsActive,
                        selector: w => w.WardId,
                        cancellationToken: cancellationToken);

                var wardIds = declaredWards.Distinct().ToList();

                if (wardIds.Count == 0)
                {
                    _logger.LogInformation(
                        "No municipal wards are declared for this council, so no councillors are in scope.");

                    return Enumerable.Empty<CouncillorViewModel>();
                }

                var municipalityIds = await _context.Ward.GetAllByAsync<Ward, Guid>(
                    filter: w => wardIds.Contains(w.Id),
                    selector: w => w.MunicipalityId,
                    cancellationToken: cancellationToken);

                var scopedMunicipalities = municipalityIds.Distinct().ToList();

                var councillors = await _context.Councillor.GetAllAsync<Councillor>(
                    filter: c => (includeFormer || c.IsActive)
                        && (c.WardAssignments.Any(a => wardIds.Contains(a.WardId))
                            || (c.CouncillorType == eCouncillorType.PRCouncillor
                                && scopedMunicipalities.Contains(c.MunicipalityId)))
                        && (municipalityId == null || c.MunicipalityId == municipalityId)
                        && (councillorType == null || c.CouncillorType == councillorType)
                        && (appointmentStatus == null || c.AppointmentStatus == appointmentStatus)
                        && (term == null
                            || c.FullName.Contains(term)
                            || c.LastName.Contains(term)
                            || c.IdNumber.Contains(term)
                            || c.PartyAffiliation.Contains(term)),
                    sort: q => q.OrderBy(c => c.LastName).ThenBy(c => c.FullName),
                    includes: "Municipality,WardAssignments,WardAssignments.Ward",
                    cancellationToken: cancellationToken);

                if (councillors == null || councillors.Count == 0)
                {
                    return Enumerable.Empty<CouncillorViewModel>();
                }

                return councillors.Select(ToViewModel).ToList();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "An error occurred while retrieving councillors.");
                throw;
            }
        }

        /// <summary>
        /// Retrieves a councillor by identifier.
        /// </summary>
        /// <param name="id">The councillor's unique identifier.</param>
        /// <param name="cancellationToken">A token to observe while waiting.</param>
        /// <returns>The councillor, or null when there is no such record.</returns>
        /// <remarks>
        /// Returns null rather than throwing. It threw <c>ArgumentNullException</c> for an
        /// empty id and a bare <c>Exception("Error: councillor not found")</c> for a missing
        /// record, so asking for one that is not there produced a 500. It also included
        /// nothing, so the municipality came back null.
        /// </remarks>
        public async Task<CouncillorViewModel> GetCouncillorByIdAsync(Guid id, CancellationToken cancellationToken = default)
        {
            if (id == Guid.Empty)
            {
                return null;
            }

            var councillor = await _context.Councillor.GetEntityAsync<Councillor>(
                c => c.Id == id, includes: "Municipality", cancellationToken: cancellationToken);

            return councillor == null ? null : ToViewModel(councillor);
        }


        /// <summary>
        /// Changes a councillor's standing, recording why and when.
        /// </summary>
        /// <param name="id">The councillor's unique identifier.</param>
        /// <param name="status">The standing to move them to.</param>
        /// <param name="reason">
        /// Why. Required for anything that takes a councillor out of office - a removal with
        /// no recorded reason cannot be answered for afterwards.
        /// </param>
        /// <param name="effectiveOn">When it took effect. Defaults to today.</param>
        /// <param name="cancellationToken">A token to observe while waiting.</param>
        /// <returns>A <see cref="ValidationResponse"/> indicating the result.</returns>
        /// <remarks>
        /// Requirements 25, 26, 27, 28 and 30. Where the new standing means the councillor has
        /// left office, their current ward assignments are ended in the same operation - so
        /// the ward becomes vacant and can be filled, which is requirement 27. Leaving the
        /// assignment open was the gap recorded at the end of Phase B.
        /// </remarks>
        public async Task<ValidationResponse> SetStatusAsync(
            Guid id,
            eAppointmentStatus status,
            string reason,
            DateTime? effectiveOn = null,
            CancellationToken cancellationToken = default)
        {
            if (id == Guid.Empty)
            {
                return new ValidationResponse("No councillor was identified.");
            }

            if (LeavesOffice(status) && string.IsNullOrWhiteSpace(reason))
            {
                return new ValidationResponse(
                    $"A reason is required to record a councillor as {status.GetDisplayName().ToLowerInvariant()}.");
            }

            try
            {
                var councillor = await _context.Councillor.GetEntityAsync<Councillor>(
                    c => c.Id == id, asNoTracking: false, cancellationToken: cancellationToken);

                if (councillor == null)
                {
                    return new ValidationResponse("Councillor not found.");
                }

                if (councillor.AppointmentStatus == status)
                {
                    return new ValidationResponse(
                        $"{PersonValidation.ToDisplayName(councillor)} is already recorded as {status.GetDisplayName().ToLowerInvariant()}.");
                }

                var actor = GetActor();
                var effective = (effectiveOn ?? DateTime.UtcNow).Date;
                var previous = councillor.AppointmentStatus;

                councillor.AppointmentStatus = status;
                councillor.ModifiedBy = actor;
                councillor.ModifiedOn = DateTime.UtcNow;

                // IsActive follows the standing: a councillor out of office drops out of the
                // listings and frees their ID number for a later term, which is what the
                // filtered duplicate index is for.
                councillor.IsActive = !LeavesOffice(status);

                await _context.CouncillorChange.CreateEntityAsync(
                    new CouncillorChange
                    {
                        Id = Guid.NewGuid(),
                        CouncillorId = councillor.Id,
                        ChangeType = eCouncillorChangeType.Status,
                        PreviousValue = previous.GetDisplayName(),
                        NewValue = status.GetDisplayName(),
                        Reason = Trimmed(reason),
                        EffectiveOn = effective,
                        Name = $"{previous.GetDisplayName()} to {status.GetDisplayName()}",
                        CreatedBy = actor,
                        ModifiedBy = actor,
                    },
                    cancellationToken: cancellationToken);

                if (LeavesOffice(status))
                {
                    await EndWardAssignmentsAsync(councillor, status, effective, actor, cancellationToken);
                }

                await _context.SaveChangesAsync(cancellationToken);

                _logger.LogInformation(
                    "Councillor {Name} moved from {Previous} to {Status} by {Actor}. Reason: {Reason}",
                    PersonValidation.ToDisplayName(councillor),
                    previous,
                    status,
                    actor,
                    Trimmed(reason) ?? "(none given)");

                return new ValidationResponse();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to set the status of councillor {CouncillorId}.", id);
                return new ValidationResponse("An unexpected error occurred while changing the councillor's status.");
            }
        }

        /// <summary>
        /// Returns a councillor's recorded changes and ward assignments, newest first.
        /// </summary>
        /// <param name="id">The councillor's unique identifier.</param>
        /// <param name="cancellationToken">A token to observe while waiting.</param>
        /// <returns>The history, or an empty list where there is none.</returns>
        /// <remarks>
        /// Requirement 31. The two sources are read together on purpose: a councillor's
        /// history is their changes of standing and party alongside the wards they have held.
        /// </remarks>
        public async Task<IEnumerable<CouncillorHistoryEntryViewModel>> GetHistoryAsync(
            Guid id, CancellationToken cancellationToken = default)
        {
            if (id == Guid.Empty)
            {
                return Enumerable.Empty<CouncillorHistoryEntryViewModel>();
            }

            var changes = await _context.CouncillorChange.GetAllAsync<CouncillorChange>(
                filter: c => c.CouncillorId == id,
                cancellationToken: cancellationToken);

            var assignments = await _context.CouncillorWard.GetAllAsync<CouncillorWard>(
                filter: a => a.CouncillorId == id,
                includes: "Ward",
                cancellationToken: cancellationToken);

            var entries = changes.Select(c => new CouncillorHistoryEntryViewModel
            {
                On = c.EffectiveOn,
                What = c.ChangeType.GetDisplayName(),
                Detail = $"{c.PreviousValue ?? "—"} → {c.NewValue ?? "—"}",
                Reason = c.Reason,
                RecordedBy = c.CreatedBy,
            }).ToList();

            entries.AddRange(assignments.Select(a => new CouncillorHistoryEntryViewModel
            {
                On = a.StartedOn,
                What = a.IsSubstantive ? "Ward assignment" : "Acting assignment",
                Detail = a.EndedOn == null
                    ? $"Ward {a.Ward?.Number} - current"
                    : $"Ward {a.Ward?.Number} - until {a.EndedOn:yyyy-MM-dd}",
                Reason = a.EndReason,
                RecordedBy = a.CreatedBy,
            }));

            return entries.OrderByDescending(e => e.On).ThenBy(e => e.What).ToList();
        }

        #region Private Helpers

        /// <summary>
        /// Indicates whether a standing means the councillor is no longer serving.
        /// </summary>
        /// <remarks>
        /// Suspended is deliberately not here: a suspended councillor still holds the office
        /// and the ward, which is exactly why an acting councillor can serve alongside them.
        /// Acting and Awaiting Approval are not either - neither is an ending.
        /// </remarks>
        private static bool LeavesOffice(eAppointmentStatus status)
            => status is eAppointmentStatus.Resigned
                or eAppointmentStatus.Retired
                or eAppointmentStatus.Deceased
                or eAppointmentStatus.Dismissed
                or eAppointmentStatus.TermExpired;

        /// <summary>
        /// Ends a departing councillor's current ward assignments.
        /// </summary>
        /// <remarks>
        /// Requirement 27: a vacancy is the absence of a current substantive councillor in a
        /// ward, so it cannot be recorded on the councillor - it follows from ending the
        /// assignment. Until this existed, a resigned councillor kept holding their ward and
        /// nobody could be appointed to it.
        /// </remarks>
        private async Task EndWardAssignmentsAsync(
            Councillor councillor, eAppointmentStatus status, DateTime effective, string actor, CancellationToken cancellationToken)
        {
            var current = await _context.CouncillorWard.GetAllAsync<CouncillorWard>(
                filter: a => a.CouncillorId == councillor.Id && a.EndedOn == null && a.IsActive,
                asNoTracking: false,
                cancellationToken: cancellationToken);

            foreach (var assignment in current)
            {
                assignment.EndedOn = effective;
                assignment.EndReason = status.GetDisplayName();
                assignment.ModifiedBy = actor;
                assignment.ModifiedOn = DateTime.UtcNow;
            }
        }

        /// <summary>
        /// Records a change of party where the edit changed it.
        /// </summary>
        /// <remarks>
        /// Requirement 24. Floor-crossing is ordinary, and the councillor record keeps only
        /// today's party, so without this the previous affiliation is simply lost.
        /// </remarks>
        private async Task RecordPartyChangeAsync(
            Councillor councillor, string previousParty, string newParty, string actor, CancellationToken cancellationToken)
        {
            if (string.Equals(previousParty, newParty, StringComparison.OrdinalIgnoreCase))
            {
                return;
            }

            await _context.CouncillorChange.CreateEntityAsync(
                new CouncillorChange
                {
                    Id = Guid.NewGuid(),
                    CouncillorId = councillor.Id,
                    ChangeType = eCouncillorChangeType.PoliticalAffiliation,

                    // An independent is the absence of a party, and the history should say so
                    // rather than show an empty cell.
                    PreviousValue = previousParty ?? "Independent",
                    NewValue = newParty ?? "Independent",
                    EffectiveOn = DateTime.UtcNow.Date,
                    Name = "Political affiliation",
                    CreatedBy = actor,
                    ModifiedBy = actor,
                },
                cancellationToken: cancellationToken);
        }
        /// <summary>
        /// Checks that a municipality is named and exists.
        /// </summary>
        private async Task<ValidationResponse> ValidateMunicipalityAsync(Guid municipalityId, CancellationToken cancellationToken)
        {
            if (municipalityId == Guid.Empty)
            {
                return new ValidationResponse("A municipality must be selected.");
            }

            var exists = await _context.Municipality.DoesEntityExistAsync<Municipality>(
                m => m.Id == municipalityId, cancellationToken);

            return exists
                ? new ValidationResponse()
                : new ValidationResponse("That municipality could not be found.");
        }

        /// <summary>
        /// Moves a councillor's ward assignment where the edit changed it.
        /// </summary>
        /// <param name="councillor">The councillor being corrected.</param>
        /// <param name="model">The posted details.</param>
        /// <param name="actor">The signed-in user, for the audit columns.</param>
        /// <param name="cancellationToken">A token to observe while waiting.</param>
        /// <remarks>
        /// The previous assignment is <b>ended, not overwritten</b>: the councillor who held
        /// a ward last term is still answerable for it, and requirement 30 wants that history
        /// kept. This is the core of requirement 23; the fuller history view is Phase C.
        /// </remarks>
        private async Task<ValidationResponse> ApplyWardChangeAsync(
            Councillor councillor, CouncillorViewModel model, string actor, CancellationToken cancellationToken)
        {
            var current = (await _context.CouncillorWard.GetAllAsync<CouncillorWard>(
                    filter: a => a.CouncillorId == councillor.Id
                                 && a.EndedOn == null
                                 && a.IsSubstantive
                                 && a.IsActive,
                    asNoTracking: false,
                    cancellationToken: cancellationToken))
                .FirstOrDefault();

            var wanted = model.CouncillorType == eCouncillorType.PRCouncillor ? null : model.WardId;

            if (current?.WardId == wanted)
            {
                return new ValidationResponse();
            }

            if (current != null)
            {
                current.EndedOn = DateTime.UtcNow.Date;
                current.EndReason = wanted == null
                    ? "Became a PR councillor"
                    : "Reassigned to another ward";
                current.ModifiedBy = actor;
                current.ModifiedOn = DateTime.UtcNow;
            }

            if (wanted.HasValue)
            {
                await _context.CouncillorWard.CreateEntityAsync(
                    new CouncillorWard
                    {
                        Id = Guid.NewGuid(),
                        CouncillorId = councillor.Id,
                        WardId = wanted.Value,
                        StartedOn = DateTime.UtcNow.Date,
                        IsSubstantive = true,
                        Name = PersonValidation.ToDisplayName(councillor),
                        CreatedBy = actor,
                        ModifiedBy = actor,
                    },
                    cancellationToken: cancellationToken);
            }

            // Saved by the caller, with everything else the edit changed.
            return new ValidationResponse();
        }

        /// <summary>
        /// Checks the ward against the councillor's type, and against who already holds it.
        /// </summary>
        /// <param name="model">The councillor being registered or corrected.</param>
        /// <param name="councillorId">
        /// The councillor's identifier on an update, so their own assignment does not count
        /// as a conflict; null on registration.
        /// </param>
        /// <param name="cancellationToken">A token to observe while waiting.</param>
        /// <remarks>
        /// <para>
        /// Requirement 10: a PR councillor is elected from a party list across the whole
        /// municipality and holds no ward, so naming one is refused rather than quietly
        /// ignored. Requirement 9: a ward councillor must name a ward, and it must be a real
        /// one in the councillor's own municipality - the old <c>ForcedWardFK</c> had no
        /// foreign key and could point anywhere.
        /// </para>
        /// <para>
        /// Requirement 21: at most one current substantive councillor per ward. Checked here
        /// for a readable message, and backed by a filtered unique index for the race.
        /// </para>
        /// </remarks>
        private async Task<ValidationResponse> ValidateWardAsync(
            CouncillorViewModel model, Guid? councillorId, CancellationToken cancellationToken)
        {
            if (model.CouncillorType == eCouncillorType.PRCouncillor)
            {
                return model.WardId.HasValue && model.WardId.Value != Guid.Empty
                    ? new ValidationResponse(
                        "A PR councillor is elected across the whole municipality and does not hold a ward.")
                    : new ValidationResponse();
            }

            if (!model.WardId.HasValue || model.WardId.Value == Guid.Empty)
            {
                return new ValidationResponse("A ward councillor must be assigned a municipal ward.");
            }

            var ward = await _context.Ward.GetEntityAsync<Ward>(
                w => w.Id == model.WardId.Value, cancellationToken: cancellationToken);

            if (ward == null)
            {
                return new ValidationResponse("That municipal ward could not be found.");
            }

            if (ward.MunicipalityId != model.MunicipalityId)
            {
                return new ValidationResponse(
                    $"Ward {ward.Number} is not in the selected municipality.");
            }

            var taken = await _context.CouncillorWard.DoesEntityExistAsync<CouncillorWard>(
                a => a.WardId == model.WardId.Value
                     && a.EndedOn == null
                     && a.IsSubstantive
                     && a.IsActive
                     && (councillorId == null || a.CouncillorId != councillorId),
                cancellationToken);

            return taken
                ? new ValidationResponse(
                    $"Ward {ward.Number} already has a substantive councillor. End that assignment first.")
                : new ValidationResponse();
        }

        /// <summary>
        /// Checks the term dates against each other.
        /// </summary>
        /// <remarks>
        /// Nothing checked these, so a term could end before it began.
        /// </remarks>
        private static ValidationResponse ValidateTerm(CouncillorViewModel model)
        {
            if (model.TermStartDate == default)
            {
                return new ValidationResponse("A term start date is required.");
            }

            if (model.TermEndDate.HasValue && model.TermEndDate.Value.Date < model.TermStartDate.Date)
            {
                return new ValidationResponse("A term cannot end before it starts.");
            }

            return new ValidationResponse();
        }

        /// <summary>
        /// Projects a councillor onto its view model, in one place.
        /// </summary>
        /// <remarks>
        /// The by-id read had its own hand-written copy that omitted <c>ForcedWardFK</c> and
        /// <c>IsActive</c> and exposed the municipality entity.
        /// </remarks>
        private static CouncillorViewModel ToViewModel(Councillor councillor) => new()
        {
            Id = councillor.Id,
            Title = councillor.Title,
            FullName = councillor.FullName,
            LastName = councillor.LastName,
            IdNumber = councillor.IdNumber,
            Gender = councillor.Gender,
            Race = councillor.Race,
            CouncillorType = councillor.CouncillorType,
            PartyAffiliation = councillor.PartyAffiliation,
            ContactNumber = councillor.ContactNumber,
            Email = councillor.Email,
            MunicipalityId = councillor.MunicipalityId,
            MunicipalityName = councillor.Municipality?.Name,
            TermStartDate = councillor.TermStartDate,
            TermEndDate = councillor.TermEndDate,
            ElectionDate = councillor.ElectionDate,

            // Term Expired is derived rather than stored: a term with an end date in the past
            // has run out whether or not anyone recorded it. Only Active is overridden - a
            // councillor already recorded as resigned or deceased should keep that standing,
            // which is the more specific fact.
            AppointmentStatus = councillor.AppointmentStatus == eAppointmentStatus.Active
                                && councillor.TermEndDate.HasValue
                                && councillor.TermEndDate.Value.Date < DateTime.UtcNow.Date
                ? eAppointmentStatus.TermExpired
                : councillor.AppointmentStatus,

            IsActive = councillor.IsActive,

            // The current substantive ward, where there is one. Only filled when the caller
            // included the assignments; a PR councillor has none by definition.
            WardId = councillor.WardAssignments?
                .FirstOrDefault(a => a.EndedOn == null && a.IsSubstantive && a.IsActive)?.WardId,
            WardNumber = councillor.WardAssignments?
                .FirstOrDefault(a => a.EndedOn == null && a.IsSubstantive && a.IsActive)?.Ward?.Number,
        };

        /// <summary>Returns the acting user for the audit columns, or the system actor.</summary>
        private string GetActor()
        {
            var name = _currentUser.Principal?.Identity?.Name;
            return string.IsNullOrWhiteSpace(name) ? SystemActor : name;
        }

        /// <summary>Returns <paramref name="value"/> trimmed, or null when it holds nothing.</summary>
        private static string Trimmed(string value)
            => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

        #endregion
    }
}
