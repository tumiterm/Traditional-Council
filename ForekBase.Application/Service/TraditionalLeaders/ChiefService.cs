// <copyright file="ChiefService.cs" company="Forek ICT Services">
//     Copyright © Forek ICT Services.
// </copyright>
// Purpose:         Defines the ChiefService.

#region Usings
using ForekBase.Domain.Entities.Enums;
using AutoMapper;
using ForekBase.Application.Common.Interfaces;
using ForekBase.Application.Common.Utility;
using ForekBase.Domain.Entities;
using ForekBase.Domain.Entities.Common;
using ForekBase.Domain.Entities.ViewModels;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
#endregion

namespace ForekBase.Application.Service.TraditionalLeaders
{
    /// <summary>
    /// Provides senior traditional leader (chief) operations.
    /// </summary>
    /// <remarks>
    /// This service existed but was dead: <c>IChiefService</c> was registered in DI and
    /// injected nowhere, because <c>ChiefController</c> went straight to
    /// <c>_unitOfWork.Chief</c> with its own hand-written mapping. So the duplicate ID check
    /// here never ran, and nothing validated a chief's ID number at all.
    /// </remarks>
    public class ChiefService : IChiefService
    {
        #region Fields

        /// <summary>Audit actor used when no user is attached to the request.</summary>
        private const string SystemActor = "System";

        private readonly IUnitOfWork _unitOfWork;
        private readonly ILogger<ChiefService> _logger;
        private readonly IMapper _mapper;
        private readonly ICurrentUserContext _currentUser;

        #endregion

        /// <summary>
        /// Initializes a new instance of the <see cref="ChiefService"/> class.
        /// </summary>
        /// <param name="unitOfWork">The unit of work for data access and persistence.</param>
        /// <param name="logger">The logger used for logging operations.</param>
        /// <param name="mapper">The mapper used to build view models.</param>
        /// <param name="currentUser">Supplies the acting user for audit fields.</param>
        /// <exception cref="ArgumentNullException">Thrown if any argument is null.</exception>
        public ChiefService(
            IUnitOfWork unitOfWork,
            ILogger<ChiefService> logger,
            IMapper mapper,
            ICurrentUserContext currentUser)
        {
            _unitOfWork = unitOfWork ?? throw new ArgumentNullException(nameof(unitOfWork));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
            _mapper = mapper ?? throw new ArgumentNullException(nameof(mapper));
            _currentUser = currentUser ?? throw new ArgumentNullException(nameof(currentUser));
        }

        /// <summary>
        /// Registers a new senior traditional leader.
        /// </summary>
        /// <param name="chiefViewModel">The chief's details.</param>
        /// <returns>A <see cref="ValidationResponse"/> describing the outcome.</returns>
        public async Task<ValidationResponse> AddChiefAsync(ChiefViewModel chiefViewModel)
        {
            if (chiefViewModel == null)
            {
                return new ValidationResponse("No traditional leader details were supplied.");
            }

            // Shared with every other person record, so a chief is now held to the same
            // standard as a community member. Nothing validated this before.
            PersonValidation.Normalize(chiefViewModel);
            var validation = PersonValidation.Validate(chiefViewModel);

            if (validation.IsError)
            {
                _logger.LogInformation(
                    "Rejected traditional leader registration for {IDNumber}: {Reason}",
                    chiefViewModel.IDNumber, validation.ErrorDescription);
                return validation;
            }

            if (chiefViewModel.InstalledDate == default)
            {
                return new ValidationResponse("An installation date is required.");
            }

            if (chiefViewModel.InstalledDate.Date > DateTime.UtcNow.Date)
            {
                return new ValidationResponse("The installation date cannot be in the future.");
            }

            try
            {
                var idNumber = chiefViewModel.IDNumber;

                // Only a serving leader blocks the number, which is what the filtered unique
                // index enforces. A leader who has left office must not stand in the way of
                // a later record for the same person.
                var exists = await _unitOfWork.Chief
                    .DoesEntityExistAsync<Chief>(c => c.IDNumber == idNumber && c.IsActive);

                if (exists)
                {
                    var message = $"A traditional leader with ID number '{idNumber}' already exists.";
                    _logger.LogInformation(message);
                    return new ValidationResponse(message);
                }

                var actor = GetActor();
                var timestamp = DateTime.UtcNow;

                var chief = new Chief
                {
                    Id = Guid.NewGuid(),
                    Title = chiefViewModel.Title,
                    FullName = chiefViewModel.FullName,
                    LastName = chiefViewModel.LastName,
                    IDNumber = idNumber,
                    Gender = chiefViewModel.Gender,
                    Tribe = chiefViewModel.Tribe,
                    InstalledDate = chiefViewModel.InstalledDate,
                    IsGovernmentRecognized = chiefViewModel.IsGovernmentRecognized,
                    RecognitionDate = chiefViewModel.RecognitionDate,
                    ClanName = chiefViewModel.ClanName?.Trim(),
                    Lineage = chiefViewModel.Lineage?.Trim(),
                    AppointmentStatus = chiefViewModel.AppointmentStatus,
                    Biography = chiefViewModel.Biography?.Trim(),

                    // Requirements 62, 63 and 64. These four columns existed on the entity
                    // but nothing wrote them, so a leader's contact details and the
                    // proclamation that recognised them could never be captured at all.
                    ContactNumber = Trimmed(chiefViewModel.ContactNumber),
                    Email = Trimmed(chiefViewModel.Email),
                    RecognitionReference = Trimmed(chiefViewModel.RecognitionReference),
                    RecognisedBy = Trimmed(chiefViewModel.RecognisedBy),

                    // IEntity.Name is the record label every other entity uses for display.
                    // Chief previously stored the given name here, which is why it had no
                    // FullName of its own.
                    Name = PersonValidation.ToDisplayName(chiefViewModel),
                    CreatedBy = actor,
                    CreatedOn = timestamp,
                    ModifiedBy = actor,
                    ModifiedOn = timestamp,
                    IsActive = true,
                };

                // Was created through _unitOfWork.Project -- the project repository -- which
                // only worked because the generic methods resolve the set from their own type
                // parameter.
                await _unitOfWork.Chief.CreateEntityAsync(chief);
                await _unitOfWork.SaveChangesAsync();

                chiefViewModel.Id = chief.Id;

                _logger.LogInformation("Registered traditional leader {ChiefId} ({IDNumber}).", chief.Id, idNumber);

                return new ValidationResponse { Message = "Traditional leader registered successfully." };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to register a traditional leader.");
                return new ValidationResponse("An unexpected error occurred while registering the traditional leader.");
            }
        }

        /// <summary>
        /// Deactivates a senior traditional leader.
        /// </summary>
        /// <param name="chiefViewModel">Identifies the chief to deactivate.</param>
        /// <returns>A <see cref="ValidationResponse"/> describing the outcome.</returns>
        /// <remarks>
        /// A soft delete, because a chief owns headmen and is referenced by a traditional
        /// council; removing the row would break those or orphan them. The previous
        /// implementation called the repository's soft delete, whose only mutation is
        /// commented out, so it reported success and changed nothing.
        /// </remarks>
        public async Task<ValidationResponse> DeleteChiefAsync(ChiefViewModel chiefViewModel)
        {
            if (chiefViewModel == null || chiefViewModel.Id == Guid.Empty)
            {
                return new ValidationResponse("A traditional leader must be identified.");
            }

            try
            {
                var chief = await _unitOfWork.Chief.GetEntityAsync<Chief>(
                    c => c.Id == chiefViewModel.Id, asNoTracking: false);

                if (chief == null)
                {
                    return new ValidationResponse("Traditional leader not found.");
                }

                if (!chief.IsActive)
                {
                    return new ValidationResponse { Message = "That traditional leader is already inactive." };
                }

                chief.IsActive = false;
                chief.ModifiedBy = GetActor();
                chief.ModifiedOn = DateTime.UtcNow;

                await _unitOfWork.SaveChangesAsync();

                _logger.LogInformation("Deactivated traditional leader {ChiefId}.", chief.Id);

                return new ValidationResponse { Message = "Traditional leader deactivated." };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to deactivate traditional leader {ChiefId}.", chiefViewModel.Id);
                return new ValidationResponse("An error occurred while deactivating the traditional leader.");
            }
        }

        /// <summary>
        /// Retrieves every senior traditional leader.
        /// </summary>
        /// <returns>The chiefs, or an empty collection.</returns>
        public async Task<IEnumerable<ChiefViewModel>> GetAllChiefsAsync(
            string search = null,
            eAppointmentStatus? appointmentStatus = null,
            eTitle? title = null,
            bool includeFormer = false,
            CancellationToken cancellationToken = default)
        {
            try
            {
                // "TraditionalCouncil" was included here, but Chief has no such navigation --
                // the relationship is declared on TraditionalCouncil, pointing at Chief. EF
                // throws on an unknown include, so this threw every time it was called. It was
                // never noticed because nothing injected this service.
                var term = Trimmed(search);

                // Requirements 84, 85 and 86. Applied in the database rather than over a
                // materialised list, and "jurisdiction" is matched through the council this
                // leader heads - a chief has no jurisdiction of their own, it is the
                // council's villages.
                var chiefs = await _unitOfWork.Chief.GetAllAsync<Chief>(
                    filter: c => (includeFormer || c.IsActive)
                        && (appointmentStatus == null || c.AppointmentStatus == appointmentStatus)
                        && (title == null || c.Title == title)
                        && (term == null
                            || c.FullName.Contains(term)
                            || c.LastName.Contains(term)
                            || c.IDNumber.Contains(term)
                            || c.ClanName.Contains(term)),
                    sort: q => q.OrderBy(c => c.LastName).ThenBy(c => c.FullName),
                    includes: "Headmen",
                    cancellationToken: cancellationToken);

                return chiefs == null || chiefs.Count == 0
                    ? Enumerable.Empty<ChiefViewModel>()
                    : _mapper.Map<List<ChiefViewModel>>(chiefs);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to retrieve traditional leaders.");
                return Enumerable.Empty<ChiefViewModel>();
            }
        }

        /// <summary>
        /// Retrieves a senior traditional leader by identifier.
        /// </summary>
        /// <param name="id">The chief's identifier.</param>
        /// <returns>The chief, or <see langword="null"/> if no such chief exists.</returns>
        /// <remarks>
        /// Returns null rather than throwing a guard-clause exception, which used to surface
        /// an unknown id as a 500.
        /// </remarks>
        public async Task<ChiefViewModel> GetChiefByIdAsync(Guid id)
        {
            if (id == Guid.Empty)
            {
                return null;
            }

            try
            {
                var chief = await _unitOfWork.Chief.GetEntityAsync<Chief>(
                    c => c.Id == id, includes: "Headmen");

                return chief == null ? null : _mapper.Map<ChiefViewModel>(chief);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to retrieve traditional leader {ChiefId}.", id);
                return null;
            }
        }

        /// <summary>
        /// Updates an existing senior traditional leader.
        /// </summary>
        /// <param name="chiefViewModel">The updated details.</param>
        /// <returns>A <see cref="ValidationResponse"/> describing the outcome.</returns>
        public async Task<ValidationResponse> UpdateChiefAsync(ChiefViewModel chiefViewModel)
        {
            if (chiefViewModel == null || chiefViewModel.Id == Guid.Empty)
            {
                return new ValidationResponse("A traditional leader must be identified.");
            }

            PersonValidation.Normalize(chiefViewModel);
            var validation = PersonValidation.Validate(chiefViewModel);

            if (validation.IsError)
            {
                return validation;
            }

            try
            {
                var chief = await _unitOfWork.Chief.GetEntityAsync<Chief>(
                    c => c.Id == chiefViewModel.Id, asNoTracking: false);

                if (chief == null)
                {
                    return new ValidationResponse("Traditional leader not found.");
                }

                // Another chief must not already hold this ID number.
                var idNumber = chiefViewModel.IDNumber;
                var duplicate = await _unitOfWork.Chief.DoesEntityExistAsync<Chief>(
                    c => c.IDNumber == idNumber && c.Id != chief.Id && c.IsActive);

                if (duplicate)
                {
                    return new ValidationResponse($"Another traditional leader already has ID number '{idNumber}'.");
                }

                var actor = GetActor();
                var previousTitle = chief.Title;

                chief.Title = chiefViewModel.Title;
                chief.FullName = chiefViewModel.FullName;
                chief.LastName = chiefViewModel.LastName;
                chief.IDNumber = idNumber;
                chief.Gender = chiefViewModel.Gender;
                chief.Tribe = chiefViewModel.Tribe;
                chief.InstalledDate = chiefViewModel.InstalledDate;
                chief.IsGovernmentRecognized = chiefViewModel.IsGovernmentRecognized;
                chief.RecognitionDate = chiefViewModel.RecognitionDate;
                chief.ClanName = chiefViewModel.ClanName?.Trim();
                chief.Lineage = chiefViewModel.Lineage?.Trim();
                chief.Biography = chiefViewModel.Biography?.Trim();
                chief.ContactNumber = Trimmed(chiefViewModel.ContactNumber);
                chief.Email = Trimmed(chiefViewModel.Email);
                chief.RecognitionReference = Trimmed(chiefViewModel.RecognitionReference);
                chief.RecognisedBy = Trimmed(chiefViewModel.RecognisedBy);
                chief.Name = PersonValidation.ToDisplayName(chiefViewModel);
                chief.ModifiedBy = actor;
                chief.ModifiedOn = DateTime.UtcNow;

                // AppointmentStatus is deliberately NOT taken from the edit form. It used to
                // be, which meant the ordinary edit screen could retire or dismiss a
                // traditional leader with no reason, no date and nothing in the history -
                // and without clearing IsActive, so the retired leader kept their ID number
                // locked and went on appearing as if serving. Standing changes go through
                // SetStatusAsync, which demands a reason and records the change.
                if (previousTitle != chief.Title)
                {
                    // Requirement 66. A change of title is part of a traditional leader's
                    // record, not a silent overwrite of it.
                    await _unitOfWork.ChiefChange.CreateEntityAsync(
                        new ChiefChange
                        {
                            Id = Guid.NewGuid(),
                            ChiefId = chief.Id,
                            ChangeType = eChiefChangeType.Title,
                            PreviousValue = previousTitle.GetDisplayName(),
                            NewValue = chief.Title.GetDisplayName(),
                            EffectiveOn = DateTime.UtcNow.Date,
                            Name = $"{previousTitle.GetDisplayName()} to {chief.Title.GetDisplayName()}",
                            CreatedBy = actor,
                            ModifiedBy = actor,
                        });
                }

                // The entity is tracked, so one SaveChanges persists it. This previously went
                // through _unitOfWork.ServiceProvider -- the service-provider repository --
                // which committed on its own, and then saved a second time.
                await _unitOfWork.SaveChangesAsync();

                _logger.LogInformation("Updated traditional leader {ChiefId}.", chief.Id);

                return new ValidationResponse { Message = "Traditional leader updated." };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to update traditional leader {ChiefId}.", chiefViewModel.Id);
                return new ValidationResponse("An error occurred while updating the traditional leader.");
            }
        }

        #region Private Methods

        /// <summary>Returns the acting user for audit fields.</summary>
        /// <remarks>Audit fields were previously hardcoded to "Admin".</remarks>

        /// <summary>
        /// Changes a traditional leader's standing, recording why and when.
        /// </summary>
        /// <param name="id">The leader's identifier.</param>
        /// <param name="status">The standing to move them to.</param>
        /// <param name="reason">
        /// Why. Required for anything that ends a term of office - a traditional leadership
        /// removal is more likely than most to be questioned later, and one with nothing on
        /// record cannot be answered for.
        /// </param>
        /// <param name="effectiveOn">When it took effect. Defaults to today.</param>
        /// <param name="cancellationToken">A token to observe while waiting.</param>
        /// <returns>A <see cref="ValidationResponse"/> describing the outcome.</returns>
        /// <remarks>
        /// Requirements 67, 68, 69 and 70. Where the new standing ends the term, the leader
        /// drops out of the listings and their council's leadership position becomes vacant,
        /// which is what requirement 70 asks for - a vacancy is the absence of a serving
        /// leader, not something recorded on a person.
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
                return new ValidationResponse("A traditional leader must be identified.");
            }

            if (EndsTenure(status) && string.IsNullOrWhiteSpace(reason))
            {
                return new ValidationResponse(
                    $"A reason is required to record a traditional leader as {status.GetDisplayName().ToLowerInvariant()}.");
            }

            try
            {
                var chief = await _unitOfWork.Chief.GetEntityAsync<Chief>(
                    c => c.Id == id, asNoTracking: false, cancellationToken: cancellationToken);

                if (chief == null)
                {
                    return new ValidationResponse("Traditional leader not found.");
                }

                if (chief.AppointmentStatus == status)
                {
                    return new ValidationResponse(
                        $"{PersonValidation.ToDisplayName(chief)} is already recorded as {status.GetDisplayName().ToLowerInvariant()}.");
                }

                var actor = GetActor();
                var effective = (effectiveOn ?? DateTime.UtcNow).Date;
                var previous = chief.AppointmentStatus;

                chief.AppointmentStatus = status;
                chief.ModifiedBy = actor;
                chief.ModifiedOn = DateTime.UtcNow;

                // IsActive follows the standing, which also frees the ID number for a later
                // record of the same person - the duplicate index is filtered on it.
                chief.IsActive = !EndsTenure(status);

                await _unitOfWork.ChiefChange.CreateEntityAsync(
                    new ChiefChange
                    {
                        Id = Guid.NewGuid(),
                        ChiefId = chief.Id,
                        ChangeType = eChiefChangeType.Status,
                        PreviousValue = previous.GetDisplayName(),
                        NewValue = status.GetDisplayName(),
                        Reason = Trimmed(reason),
                        EffectiveOn = effective,
                        Name = $"{previous.GetDisplayName()} to {status.GetDisplayName()}",
                        CreatedBy = actor,
                        ModifiedBy = actor,
                    },
                    cancellationToken: cancellationToken);

                await _unitOfWork.SaveChangesAsync(cancellationToken);

                _logger.LogInformation(
                    "Traditional leader {Name} moved from {Previous} to {Status} by {Actor}. Reason: {Reason}",
                    PersonValidation.ToDisplayName(chief),
                    previous,
                    status,
                    actor,
                    Trimmed(reason) ?? "(none given)");

                return new ValidationResponse();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to set the status of traditional leader {ChiefId}.", id);
                return new ValidationResponse("An unexpected error occurred while changing the leader's status.");
            }
        }

        /// <summary>
        /// Puts a successor forward for a traditional leadership position.
        /// </summary>
        /// <param name="model">The succession details.</param>
        /// <param name="cancellationToken">A token to observe while waiting.</param>
        /// <returns>A <see cref="ValidationResponse"/> describing the outcome.</returns>
        /// <remarks>
        /// Requirements 71, 72 and 73. A successor is <b>Proposed</b> until the recognising
        /// authority says otherwise. Recording them as recognised from the start is what
        /// turns a contested succession into a fact in the register, so the service will not
        /// do it: recognition is a separate, deliberate step.
        /// </remarks>
        public async Task<ValidationResponse> ProposeSuccessorAsync(
            ChiefSuccessionViewModel model, CancellationToken cancellationToken = default)
        {
            if (model == null)
            {
                return new ValidationResponse("Input data is null");
            }

            if (model.TraditionalCouncilId == Guid.Empty)
            {
                return new ValidationResponse("A traditional council must be selected.");
            }

            if (string.IsNullOrWhiteSpace(model.SuccessorName))
            {
                return new ValidationResponse("A successor's name is required.");
            }

            try
            {
                var councilExists = await _unitOfWork.TraditionalCouncil
                    .DoesEntityExistAsync<Domain.Entities.TraditionalCouncil>(
                        c => c.Id == model.TraditionalCouncilId, cancellationToken);

                if (!councilExists)
                {
                    return new ValidationResponse("That traditional council could not be found.");
                }

                // One proposal at a time per position. Two competing names are a dispute,
                // and the register should say so rather than silently hold both as pending.
                var pending = await _unitOfWork.ChiefSuccession.DoesEntityExistAsync<ChiefSuccession>(
                    s => s.TraditionalCouncilId == model.TraditionalCouncilId
                         && s.Status == eSuccessionStatus.Proposed
                         && s.IsActive,
                    cancellationToken);

                if (pending)
                {
                    return new ValidationResponse(
                        "A successor is already proposed for this position. Recognise, decline or mark that one disputed first.");
                }

                var actor = GetActor();

                await _unitOfWork.ChiefSuccession.CreateEntityAsync(
                    new ChiefSuccession
                    {
                        Id = Guid.NewGuid(),
                        TraditionalCouncilId = model.TraditionalCouncilId,
                        OutgoingChiefId = model.OutgoingChiefId,
                        SuccessorName = model.SuccessorName.Trim(),
                        BasisOfClaim = Trimmed(model.BasisOfClaim),
                        Notes = Trimmed(model.Notes),
                        Status = eSuccessionStatus.Proposed,
                        ProposedOn = (model.ProposedOn ?? DateTime.UtcNow).Date,
                        Name = model.SuccessorName.Trim(),
                        CreatedBy = actor,
                        ModifiedBy = actor,
                    },
                    cancellationToken: cancellationToken);

                await _unitOfWork.SaveChangesAsync(cancellationToken);

                return new ValidationResponse();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to propose a successor for council {CouncilId}.", model.TraditionalCouncilId);
                return new ValidationResponse("An unexpected error occurred while recording the successor.");
            }
        }

        /// <summary>
        /// Settles a proposed succession: recognised, declined or disputed.
        /// </summary>
        /// <param name="id">The succession record's identifier.</param>
        /// <param name="status">What was decided.</param>
        /// <param name="recognisedBy">The authority that decided. Required on recognition.</param>
        /// <param name="successorChiefId">
        /// The successor's own chief record, where they now have one. Optional.
        /// </param>
        /// <param name="decidedOn">When it was decided. Defaults to today.</param>
        /// <param name="cancellationToken">A token to observe while waiting.</param>
        /// <returns>A <see cref="ValidationResponse"/> describing the outcome.</returns>
        public async Task<ValidationResponse> SettleSuccessionAsync(
            Guid id,
            eSuccessionStatus status,
            string recognisedBy,
            Guid? successorChiefId = null,
            DateTime? decidedOn = null,
            CancellationToken cancellationToken = default)
        {
            if (id == Guid.Empty)
            {
                return new ValidationResponse("A succession record must be identified.");
            }

            if (status == eSuccessionStatus.Proposed)
            {
                return new ValidationResponse("A succession is already proposed; choose recognised, declined or disputed.");
            }

            if (status == eSuccessionStatus.Recognised && string.IsNullOrWhiteSpace(recognisedBy))
            {
                return new ValidationResponse("The recognising authority is required.");
            }

            try
            {
                var succession = await _unitOfWork.ChiefSuccession.GetEntityAsync<ChiefSuccession>(
                    s => s.Id == id, asNoTracking: false, cancellationToken: cancellationToken);

                if (succession == null)
                {
                    return new ValidationResponse("That succession record could not be found.");
                }

                if (succession.Status != eSuccessionStatus.Proposed)
                {
                    return new ValidationResponse(
                        $"That succession is already recorded as {succession.Status.ToString().ToLowerInvariant()}.");
                }

                var actor = GetActor();

                succession.Status = status;
                succession.RecognisedBy = Trimmed(recognisedBy);
                succession.SuccessorChiefId = successorChiefId;
                succession.RecognisedOn = status == eSuccessionStatus.Recognised
                    ? (decidedOn ?? DateTime.UtcNow).Date
                    : null;
                succession.ModifiedBy = actor;
                succession.ModifiedOn = DateTime.UtcNow;

                await _unitOfWork.SaveChangesAsync(cancellationToken);

                _logger.LogInformation(
                    "Succession {SuccessionId} for council {CouncilId} recorded as {Status} by {Actor}.",
                    succession.Id,
                    succession.TraditionalCouncilId,
                    status,
                    actor);

                return new ValidationResponse();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to settle succession {SuccessionId}.", id);
                return new ValidationResponse("An unexpected error occurred while recording the decision.");
            }
        }

        /// <summary>
        /// Returns a leadership position's successions, newest first.
        /// </summary>
        /// <param name="traditionalCouncilId">The council, or null for every position.</param>
        /// <param name="cancellationToken">A token to observe while waiting.</param>
        public async Task<IEnumerable<ChiefSuccessionViewModel>> GetSuccessionsAsync(
            Guid? traditionalCouncilId = null, CancellationToken cancellationToken = default)
        {
            var successions = await _unitOfWork.ChiefSuccession.GetAllAsync<ChiefSuccession>(
                filter: s => s.IsActive
                             && (traditionalCouncilId == null || s.TraditionalCouncilId == traditionalCouncilId),
                includes: "TraditionalCouncil,OutgoingChief,SuccessorChief",
                cancellationToken: cancellationToken);

            if (successions == null || successions.Count == 0)
            {
                return Enumerable.Empty<ChiefSuccessionViewModel>();
            }

            return successions
                .OrderByDescending(s => s.ProposedOn)
                .Select(s => new ChiefSuccessionViewModel
                {
                    Id = s.Id,
                    TraditionalCouncilId = s.TraditionalCouncilId,
                    TraditionalCouncilName = s.TraditionalCouncil?.Name,
                    OutgoingChiefId = s.OutgoingChiefId,
                    OutgoingChiefName = s.OutgoingChief == null ? null : PersonValidation.ToDisplayName(s.OutgoingChief),
                    SuccessorChiefId = s.SuccessorChiefId,
                    SuccessorName = s.SuccessorName,
                    BasisOfClaim = s.BasisOfClaim,
                    Status = s.Status,
                    ProposedOn = s.ProposedOn,
                    RecognisedOn = s.RecognisedOn,
                    RecognisedBy = s.RecognisedBy,
                    Notes = s.Notes,
                })
                .ToList();
        }

        /// <summary>
        /// Returns a traditional leader's recorded changes, newest first.
        /// </summary>
        /// <param name="id">The leader's identifier.</param>
        /// <param name="cancellationToken">A token to observe while waiting.</param>
        /// <remarks>Requirements 74 and 75.</remarks>
        public async Task<IEnumerable<ChiefHistoryEntryViewModel>> GetHistoryAsync(
            Guid id, CancellationToken cancellationToken = default)
        {
            if (id == Guid.Empty)
            {
                return Enumerable.Empty<ChiefHistoryEntryViewModel>();
            }

            var changes = await _unitOfWork.ChiefChange.GetAllAsync<ChiefChange>(
                filter: c => c.ChiefId == id,
                cancellationToken: cancellationToken);

            return changes
                .OrderByDescending(c => c.EffectiveOn)
                .Select(c => new ChiefHistoryEntryViewModel
                {
                    On = c.EffectiveOn,
                    What = c.ChangeType.GetDisplayName(),
                    Detail = $"{c.PreviousValue ?? "-"} to {c.NewValue ?? "-"}",
                    Reason = c.Reason,
                    RecordedBy = c.CreatedBy,
                })
                .ToList();
        }

        /// <summary>
        /// Indicates whether a standing ends a traditional leader's term of office.
        /// </summary>
        /// <remarks>
        /// Suspended is deliberately absent: a suspended leader still holds the position,
        /// which is precisely why a regent or acting leader can be appointed alongside them.
        /// Pending Recognition is not an ending either - it is a leader already serving while
        /// the province has yet to issue recognition.
        /// </remarks>
        private static bool EndsTenure(eAppointmentStatus status)
            => status is eAppointmentStatus.Resigned
                or eAppointmentStatus.Retired
                or eAppointmentStatus.Deceased
                or eAppointmentStatus.Dismissed;

        /// <summary>Returns <paramref name="value"/> trimmed, or null when it holds nothing.</summary>
        private static string Trimmed(string value)
            => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
        private string GetActor()
        {
            var name = _currentUser.Principal?.Identity?.Name;
            return string.IsNullOrWhiteSpace(name) ? SystemActor : name;
        }

        #endregion
    }
}
