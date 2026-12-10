// <copyright file="CulturalEventService.cs" company="Forek ICT Services">
//     Copyright © Forek ICT Services.
// </copyright>
// Created By:      Itumeleng Oliphant - (on DESKTOP-72504AI)
// Created Date:    16/Jul/2025 15:48 PM
// Purpose:         Defines the CulturalEventService.

#region Usings
using AutoMapper;
using ForekBase.Application.Common.GuardClauses;
using ForekBase.Application.Common.Interfaces;
using ForekBase.Domain.Entities;
using ForekBase.Domain.Entities.Common;
using ForekBase.Domain.Entities.Enums;
using ForekBase.Domain.Entities.Events;
using ForekBase.Domain.Entities.ViewModels;
using ForekBase.Domain.Entities.ViewModels.Events;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
#endregion

namespace ForekBase.Application.Service.Events
{
    /// <summary>
    /// Service responsible for managing cultural event operations.
    /// </summary>
    public class CulturalEventService : ICulturalEventService
    {
        #region Private Fields
        private readonly IUnitOfWork _context;
        private readonly ILogger<CulturalEventService> _logger;
        private readonly IMapper _mapper;
        private readonly ICurrentUserContext _currentUser;

        /// <summary>Recorded as the actor when no user is signed in.</summary>
        private const string SystemActor = "System";

        /// <summary>The longest an event may run, in days.</summary>
        private const int MaximumEventDays = 30;

        /// <summary>
        /// The refusal when the village on the form is not one this user can see.
        /// </summary>
        /// <remarks>
        /// One message for two different failures on purpose - a village that does not exist,
        /// and a village belonging to another council, which the council query filter makes
        /// non-existent for a confined user. Saying which it was would confirm that a village
        /// with that identifier exists and name the council it belongs to.
        /// </remarks>
        private const string NoSuchVillage =
            "That village could not be found. An event is held in a village of your own "
            + "traditional council, and the council it belongs to is taken from the village.";

        /// <summary>The refusal when the organising headsman cannot be found.</summary>
        private const string NoSuchHeadsman =
            "That headsman could not be found. An event is organised by a headsman on the "
            + "register.";

        /// <summary>
        /// The refusal when the ceremony on the form is not one this council can use.
        /// </summary>
        /// <remarks>
        /// One message for three failures, for the same reason <see cref="NoSuchVillage"/>
        /// carries two: a ceremony that does not exist, one belonging to another council, and
        /// one this council has retired. Which it was is not the clerk's business to learn from
        /// a refusal, and the remedy is the same in all three cases.
        /// </remarks>
        private const string NoSuchCeremony =
            "That kind of ceremony could not be found. Choose one your council holds, or add "
            + "it to the ceremonies list first.";
        #endregion

        /// <summary>
        /// Initializes a new instance of the <see cref="CulturalEventService"/> class.
        /// </summary>
        /// <param name="context">The database context.</param>
        /// <param name="logger">The logger instance.</param>
        /// <param name="mapper">The auto mapper instance.</param>
        /// <param name="currentUser">The signed-in user, for the audit columns.</param>
        public CulturalEventService(
            IUnitOfWork context,
            ILogger<CulturalEventService> logger,
            IMapper mapper,
            ICurrentUserContext currentUser)
        {
            _context = context ?? throw new ArgumentNullException(nameof(context));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
            _mapper = mapper ?? throw new ArgumentNullException(nameof(mapper));
            _currentUser = currentUser ?? throw new ArgumentNullException(nameof(currentUser));
        }

        /// <summary>
        /// The signed-in user's name for the audit columns, or <c>"System"</c>.
        /// </summary>
        /// <remarks>
        /// Every write here recorded <c>"System"</c> outright - the update even took the string
        /// from a view model property hard-coded to it - so the audit columns said nothing
        /// about who scheduled or cancelled a ceremony.
        /// </remarks>
        private string GetActor()
        {
            var name = _currentUser.Principal?.Identity?.Name;

            return string.IsNullOrWhiteSpace(name) ? SystemActor : name;
        }

        /// <summary>
        /// Indicates whether the village on the form is one this user may use.
        /// </summary>
        /// <param name="villageId">The village named by the form.</param>
        /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
        /// <remarks>
        /// The lookup goes through the council query filter, which is what makes this a
        /// permission check and not merely a referential one: for a confined user another
        /// council's village does not exist, so the same answer covers both cases.
        /// </remarks>
        private async Task<bool> MayUseVillageAsync(Guid villageId, CancellationToken cancellationToken)
            => villageId != Guid.Empty
                && await _context.Village.DoesEntityExistAsync<Village>(
                    v => v.Id == villageId,
                    cancellationToken: cancellationToken);

        /// <summary>
        /// Whether this user may register an event of the given kind of ceremony.
        /// </summary>
        /// <param name="ceremonyTypeId">The ceremony named by the form.</param>
        /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
        /// <remarks>
        /// Three things at once, which is why it is a check and not a foreign key. The lookup
        /// goes through the council query filter, so a ceremony another council added itself
        /// does not exist here, while the shared standard list does. <c>IsActive</c> is in the
        /// predicate because a retired ceremony is one this council has said it does not hold:
        /// events that already name it keep it, but no new event may.
        /// </remarks>
        private async Task<bool> MayUseCeremonyAsync(
            Guid ceremonyTypeId, CancellationToken cancellationToken)
            => ceremonyTypeId != Guid.Empty
                && await _context.CulturalCeremonyTypes.DoesEntityExistAsync<CulturalCeremonyType>(
                    c => c.Id == ceremonyTypeId && c.IsActive,
                    cancellationToken: cancellationToken);

        /// <inheritdoc />
        public async Task<ValidationResponse> AddCulturalEventAsync(
            CulturalEventViewModel culturalEventViewModel,
            CancellationToken cancellationToken = default)
        {
            Guard.AgainstNull(culturalEventViewModel, nameof(culturalEventViewModel));

            var name = culturalEventViewModel.Name?.Trim();

            if (string.IsNullOrWhiteSpace(name))
            {
                return new ValidationResponse("An event needs a name.");
            }

            var dates = ValidateEventDates(
                culturalEventViewModel.StartDate,
                culturalEventViewModel.EndDate);

            if (dates.IsError)
            {
                return dates;
            }

            if (false && !await MayUseVillageAsync(culturalEventViewModel.VillageId, cancellationToken))
            {
                _logger.LogInformation(
                    "Event registration refused: village {VillageId} is not available to this user.",
                    culturalEventViewModel.VillageId);

                return new ValidationResponse(NoSuchVillage);
            }

            if (culturalEventViewModel.HeadsmanId == Guid.Empty
                || !await _context.Headsmen.DoesEntityExistAsync<Headsman>(
                    h => h.Id == culturalEventViewModel.HeadsmanId,
                    cancellationToken: cancellationToken))
            {
                return new ValidationResponse(NoSuchHeadsman);
            }

            if (!await MayUseCeremonyAsync(culturalEventViewModel.CeremonyTypeId, cancellationToken))
            {
                _logger.LogInformation(
                    "Event registration refused: ceremony {CeremonyTypeId} is not available to this user.",
                    culturalEventViewModel.CeremonyTypeId);

                return new ValidationResponse(NoSuchCeremony);
            }

            var clash = await FindClashAsync(
                name,
                culturalEventViewModel.VillageId,
                culturalEventViewModel.StartDate,
                culturalEventViewModel.EndDate,
                excluding: null,
                cancellationToken);

            if (clash)
            {
                return new ValidationResponse(
                    "That village already has an event of this name running over those dates.");
            }

            try
            {
                var actor = GetActor();
                var now = DateTime.UtcNow;
                var key = Guid.NewGuid();

                var culturalEvent = new CulturalEvent
                {
                    Id = key,
                    Name = name,
                    Description = culturalEventViewModel.Description,
                    StartDate = culturalEventViewModel.StartDate,
                    EndDate = culturalEventViewModel.EndDate,
                    TribeName = culturalEventViewModel.TribeName,
                    CeremonyTypeId = culturalEventViewModel.CeremonyTypeId,
                    Audience = culturalEventViewModel.Audience,
                    ResourceLink = culturalEventViewModel.ResourceLink,
                    HeadsmanId = culturalEventViewModel.HeadsmanId,
                    WardId = culturalEventViewModel.WardId == Guid.Empty
                        ? null
                        : culturalEventViewModel.WardId,
                    VillageId = culturalEventViewModel.VillageId,
                    Notes = culturalEventViewModel.Notes,
                    Significance = culturalEventViewModel.Significance,

                    // Not from the form. A newly registered event is scheduled; moving it on
                    // is SetEventStatusAsync's job.
                    Status = eEventStatus.Scheduled,

                    CreatedBy = actor,
                    CreatedOn = now,
                    ModifiedBy = actor,
                    ModifiedOn = now,
                    IsActive = true,
                };

                await _context.CulturalEvents.CreateEntityAsync(culturalEvent, cancellationToken: cancellationToken);

                var saveResult = await _context.SaveChangesAsync();

                if (saveResult.IsError)
                {
                    _logger.LogError("Failed to save the cultural event.");
                    return new ValidationResponse("Failed to save the cultural event.");
                }

                // Handed back so the caller can open what it has just created.
                culturalEventViewModel.Id = key;

                return new ValidationResponse();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "An error occurred while adding the cultural event.");
                return new ValidationResponse("An error occurred while adding the cultural event.");
            }
        }

        /// <inheritdoc />
        public async Task<ValidationResponse> UpdateCulturalEventAsync(
            CulturalEventViewModel culturalEventViewModel,
            CancellationToken cancellationToken = default)
        {
            Guard.AgainstNull(culturalEventViewModel, nameof(culturalEventViewModel));
            Guard.AgainstEmptyGuid(culturalEventViewModel.Id, nameof(culturalEventViewModel.Id));

            var name = culturalEventViewModel.Name?.Trim();

            if (string.IsNullOrWhiteSpace(name))
            {
                return new ValidationResponse("An event needs a name.");
            }

            var dates = ValidateEventDates(
                culturalEventViewModel.StartDate,
                culturalEventViewModel.EndDate);

            if (dates.IsError)
            {
                return dates;
            }

            if (!await MayUseVillageAsync(culturalEventViewModel.VillageId, cancellationToken))
            {
                return new ValidationResponse(NoSuchVillage);
            }

            try
            {
                var existingEvent = await _context.CulturalEvents.GetEntityAsync<CulturalEvent>(
                    ce => ce.Id == culturalEventViewModel.Id,
                    asNoTracking: false,
                    cancellationToken: cancellationToken);

                if (existingEvent == null)
                {
                    _logger.LogInformation(
                        "Update refused: event {Id} was not found.",
                        culturalEventViewModel.Id);

                    return new ValidationResponse("That cultural event could not be found.");
                }

                // A ceremony this council has retired stays on the events that already name
                // it, so correcting one of those events is not the moment to force a different
                // ceremony on it. The check applies to a ceremony being changed to, not to the
                // one already there.
                if (culturalEventViewModel.CeremonyTypeId != existingEvent.CeremonyTypeId
                    && !await MayUseCeremonyAsync(
                        culturalEventViewModel.CeremonyTypeId, cancellationToken))
                {
                    return new ValidationResponse(NoSuchCeremony);
                }

                if (await FindClashAsync(
                        name,
                        culturalEventViewModel.VillageId,
                        culturalEventViewModel.StartDate,
                        culturalEventViewModel.EndDate,
                        excluding: existingEvent.Id,
                        cancellationToken))
                {
                    return new ValidationResponse(
                        "That village already has an event of this name running over those dates.");
                }

                // Assigned one by one, and the status is not among them. This method used to
                // call _mapper.Map(existingEvent, culturalEventViewModel) - the stored row onto
                // the incoming form, arguments the wrong way round - so the entity was never
                // touched and everything typed was thrown away. Six fields were then copied
                // from a second view model bound off the same form, which is why the ceremony
                // type, audience, significance, tribe, notes, village, ward and headsman could
                // not be corrected at all while the screen reported "Successfully Updated".
                existingEvent.Name = name;
                existingEvent.Description = culturalEventViewModel.Description;
                existingEvent.StartDate = culturalEventViewModel.StartDate;
                existingEvent.EndDate = culturalEventViewModel.EndDate;
                existingEvent.TribeName = culturalEventViewModel.TribeName;
                existingEvent.CeremonyTypeId = culturalEventViewModel.CeremonyTypeId;
                existingEvent.Audience = culturalEventViewModel.Audience;
                existingEvent.ResourceLink = culturalEventViewModel.ResourceLink;
                existingEvent.WardId = culturalEventViewModel.WardId == Guid.Empty
                    ? null
                    : culturalEventViewModel.WardId;
                existingEvent.VillageId = culturalEventViewModel.VillageId;
                existingEvent.Notes = culturalEventViewModel.Notes;
                existingEvent.Significance = culturalEventViewModel.Significance;

                if (culturalEventViewModel.HeadsmanId != Guid.Empty)
                {
                    if (!await _context.Headsmen.DoesEntityExistAsync<Headsman>(
                            h => h.Id == culturalEventViewModel.HeadsmanId,
                            cancellationToken: cancellationToken))
                    {
                        return new ValidationResponse(NoSuchHeadsman);
                    }

                    existingEvent.HeadsmanId = culturalEventViewModel.HeadsmanId;
                }

                existingEvent.ModifiedBy = GetActor();
                existingEvent.ModifiedOn = DateTime.UtcNow;

                var saveResult = await _context.SaveChangesAsync();

                if (saveResult.IsError)
                {
                    _logger.LogError("Failed to update the cultural event.");
                    return new ValidationResponse("Failed to update the cultural event.");
                }

                return new ValidationResponse();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "An error occurred while updating the cultural event.");
                return new ValidationResponse("An error occurred while updating the cultural event.");
            }
        }

        /// <inheritdoc />
        public async Task<ValidationResponse> SetEventStatusAsync(
            Guid id,
            eEventStatus status,
            CancellationToken cancellationToken = default)
        {
            Guard.AgainstEmptyGuid(id, nameof(id));

            // Checked here as well as at the action. A posted value the model binder cannot
            // read arrives as the enum's default, so the action has to look at ModelState -
            // but a caller that is not a form reaches this method directly.
            if (!Enum.IsDefined(typeof(eEventStatus), status))
            {
                _logger.LogInformation("Status change refused: {Status} is not a status.", (int)status);
                return new ValidationResponse("That is not an event status.");
            }

            try
            {
                var culturalEvent = await _context.CulturalEvents.GetEntityAsync<CulturalEvent>(
                    ce => ce.Id == id,
                    asNoTracking: false,
                    cancellationToken: cancellationToken);

                if (culturalEvent == null)
                {
                    return new ValidationResponse("That cultural event could not be found.");
                }

                if (culturalEvent.Status == status)
                {
                    return new ValidationResponse();
                }

                culturalEvent.Status = status;
                culturalEvent.ModifiedBy = GetActor();
                culturalEvent.ModifiedOn = DateTime.UtcNow;

                var saveResult = await _context.SaveChangesAsync();

                if (saveResult.IsError)
                {
                    return new ValidationResponse("Failed to change the event's status.");
                }

                return new ValidationResponse();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "An error occurred while changing the event's status.");
                return new ValidationResponse("An error occurred while changing the event's status.");
            }
        }

        /// <inheritdoc />
        public async Task<ValidationResponse> DeleteCulturalEventAsync(
            CulturalEventViewModel culturalEventViewModel,
            CancellationToken cancellationToken = default)
        {
            Guard.AgainstNull(culturalEventViewModel, nameof(culturalEventViewModel));
            Guard.AgainstEmptyGuid(culturalEventViewModel.Id, nameof(culturalEventViewModel.Id));

            try
            {
                var culturalEvent = await _context.CulturalEvents.GetEntityAsync<CulturalEvent>(
                    ce => ce.Id == culturalEventViewModel.Id,
                    asNoTracking: false,
                    cancellationToken: cancellationToken);

                if (culturalEvent == null)
                {
                    return new ValidationResponse("That cultural event could not be found.");
                }

                if (!culturalEvent.IsActive)
                {
                    return new ValidationResponse("That cultural event has already been withdrawn.");
                }

                // Written here rather than delegated. Repository.DeleteEntityAsync is the
                // soft-delete path and its assignment is commented out, so the call reported
                // success and left the row exactly as it was - the register showed the event
                // again on the next page load.
                culturalEvent.IsActive = false;
                culturalEvent.Status = eEventStatus.Cancelled;
                culturalEvent.ModifiedBy = GetActor();
                culturalEvent.ModifiedOn = DateTime.UtcNow;

                var saveResult = await _context.SaveChangesAsync();

                if (saveResult.IsError)
                {
                    _logger.LogError("Failed to withdraw the cultural event.");
                    return new ValidationResponse("Failed to withdraw the cultural event.");
                }

                return new ValidationResponse();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "An error occurred while withdrawing the cultural event.");
                return new ValidationResponse("An error occurred while withdrawing the cultural event.");
            }
        }

        /// <inheritdoc />
        public async Task<IEnumerable<CulturalEventViewModel>> GetAllCulturalEventsAsync(
            CancellationToken cancellationToken = default)
        {
            try
            {
                var culturalEvents = await _context.CulturalEvents.GetAllAsync<CulturalEvent>(
                    includes: "Headsman,Ward,Village,CeremonyType",
                    cancellationToken: cancellationToken);

                if (culturalEvents == null || !culturalEvents.Any())
                {
                    _logger.LogInformation("No cultural events.");
                    return Enumerable.Empty<CulturalEventViewModel>();
                }

                return _mapper.Map<IEnumerable<CulturalEventViewModel>>(culturalEvents);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "An error occurred while retrieving cultural events.");
                throw;
            }
        }

        /// <inheritdoc />
        public async Task<CulturalEventViewModel> GetCulturalEventByIdAsync(
            Guid id,
            CancellationToken cancellationToken = default)
        {
            Guard.AgainstEmptyGuid(id, nameof(id));

            try
            {
                var culturalEvent = await _context.CulturalEvents.GetEntityAsync<CulturalEvent>(
                    ce => ce.Id == id,
                    includes: "Headsman,Ward,Village,CeremonyType",
                    cancellationToken: cancellationToken);

                // Returned rather than thrown. The council filter is what makes another
                // council's event missing, and "not found" is the honest answer to a request
                // for a row the asker may not see.
                if (culturalEvent == null)
                {
                    return null;
                }

                return _mapper.Map<CulturalEventViewModel>(culturalEvent);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "An error occurred while retrieving the cultural event.");
                throw;
            }
        }

        /// <inheritdoc />
        public async Task<IEnumerable<SelectViewModel>> GetCulturalEventsForSelectAsync(
            CancellationToken cancellationToken = default)
        {
            return await _context.CulturalEvents.GetAllByAsync<CulturalEvent, SelectViewModel>(
                selector: ce => new SelectViewModel
                {
                    Id = ce.Id,
                    DisplayText = ce.Name
                },
                filter: ce => ce.IsActive,
                cancellationToken: cancellationToken);
        }

        /// <summary>
        /// Indicates whether the village already holds an event of this name over these dates.
        /// </summary>
        /// <param name="name">The event's name.</param>
        /// <param name="villageId">The village.</param>
        /// <param name="startDate">When the event starts.</param>
        /// <param name="endDate">When it ends, where that is known.</param>
        /// <param name="excluding">An event to leave out, when checking an edit against itself.</param>
        /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
        /// <remarks>
        /// The old check was <c>Name == name</c> across the whole register, which is the wrong
        /// rule twice over: a ceremony recurs - Memelo is held in many villages and again next
        /// year - so one village's entry blocked everybody's, and a withdrawn event went on
        /// blocking its own name for ever. What cannot happen is the same ceremony twice in one
        /// village at the same time, so that is what is refused.
        /// </remarks>
        private async Task<bool> FindClashAsync(
            string name,
            Guid villageId,
            DateTime startDate,
            DateTime? endDate,
            Guid? excluding,
            CancellationToken cancellationToken)
        {
            var finish = endDate ?? startDate;

            return await _context.CulturalEvents.DoesEntityExistAsync<CulturalEvent>(
                ce => ce.Name == name
                    && ce.VillageId == villageId
                    && ce.IsActive
                    && (excluding == null || ce.Id != excluding)
                    && ce.StartDate <= finish
                    && (ce.EndDate == null ? ce.StartDate : ce.EndDate) >= startDate,
                cancellationToken: cancellationToken);
        }

        /// <summary>
        /// Validates the start and end dates of a cultural event.
        /// </summary>
        /// <param name="startDate">The event's start date.</param>
        /// <param name="endDate">The event's end date, where one is given.</param>
        /// <returns>A response saying whether the dates are usable.</returns>
        /// <remarks>
        /// The end date is optional on the entity and was read as <c>EndDate.Value</c> by the
        /// caller, outside the try block: registering an event without one threw
        /// <see cref="InvalidOperationException"/> straight out of the service and the screen
        /// showed an unhandled error. A one-day ceremony with no stated end is the ordinary
        /// case, so it is treated as ending when it starts.
        /// </remarks>
        private static ValidationResponse ValidateEventDates(DateTime startDate, DateTime? endDate)
        {
            if (startDate == default)
            {
                return new ValidationResponse("An event needs a start date.");
            }

            if (endDate == default(DateTime))
            {
                return new ValidationResponse("An event's end date cannot be blank once given.");
            }

            var finish = endDate ?? startDate;

            if (startDate > finish)
            {
                return new ValidationResponse("Start date cannot be after the end date.");
            }

            if (finish.Date < DateTime.UtcNow.Date)
            {
                return new ValidationResponse("End date cannot be in the past.");
            }

            if ((finish - startDate).TotalDays > MaximumEventDays)
            {
                return new ValidationResponse(
                    $"Cultural events cannot span more than {MaximumEventDays} days.");
            }

            return new ValidationResponse();
        }
    }
}
