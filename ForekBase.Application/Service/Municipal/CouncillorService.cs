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
                    AppointmentStatus = councillorViewModel.AppointmentStatus,
                    CreatedBy = actor,
                    ModifiedBy = actor,
                    IsActive = true,
                };

                var result = await _context.Councillor.CreateEntityAsync(councillor, cancellationToken: cancellationToken);

                if (result == null)
                {
                    return new ValidationResponse("Something went wrong while creating the councillor");
                }

                // A ward councillor named a ward on the form, so the assignment is created in
                // the same save. The ward rule is checked above, before anything is written.
                if (councillorViewModel.CouncillorType == eCouncillorType.WardCouncillor
                    && councillorViewModel.WardId.HasValue)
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
                var actor = GetActor();
                councillor.ModifiedBy = actor;
                councillor.ModifiedOn = DateTime.UtcNow;

                await _context.Councillor.UpdateEntityAsync(councillor, cancellationToken: cancellationToken);

                var wardChange = await ApplyWardChangeAsync(councillor, councillorViewModel, actor, cancellationToken);

                if (wardChange.IsError)
                {
                    return wardChange;
                }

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

        #region Private Helpers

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

            await _context.SaveChangesAsync(cancellationToken);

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
            AppointmentStatus = councillor.AppointmentStatus,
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
