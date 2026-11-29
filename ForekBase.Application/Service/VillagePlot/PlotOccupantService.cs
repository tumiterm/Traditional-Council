// <copyright file="PlotOccupantService.cs" company="Forek ICT Services">
//     Copyright © Forek ICT Services.
// </copyright>
// Created By:      Itumeleng Oliphant - (on DESKTOP-72504AI)
// Created Date:    23/07/2025 02:14 AM
// Purpose:         Defines the PlotOccupantService.

#region Usings
using AutoMapper;
using ForekBase.Application.Common.GuardClauses;
using ForekBase.Application.Common.Interfaces;
using ForekBase.Domain.Entities;
using ForekBase.Domain.Entities.Common;
using ForekBase.Domain.Entities.Enums;
using ForekBase.Domain.Entities.ViewModels;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
#endregion

namespace ForekBase.Application.Service.VillagePlot
{
    /// <summary>
    /// Service responsible for managing plot occupants.
    /// </summary>
    /// <remarks>
    /// Assigning a plot writes four things: the occupant, a history snapshot, a transaction, and
    /// the plot's own status and allocated member. All four go in one <c>SaveChanges</c>.
    /// <para>
    /// They used to go in two. The first save wrote the occupant, history and transaction; the
    /// plot was then updated in a second save whose result nothing checked, so a failure there
    /// left an occupant on a plot still recorded as vacant. A failure in the first save was met
    /// by a hand-written <c>RollbackChangesAsync</c> that walked the entities calling the
    /// repository soft delete — whose only mutation is commented out, so it marked each one
    /// Modified instead and then tried to UPDATE rows that had never been inserted, logging
    /// "Failed to save rollback changes" when that threw. One save needs no rollback.
    /// </para>
    /// </remarks>
    public class PlotOccupantService : IPlotOccupantService
    {
        #region Private Fields

        /// <summary>Actor recorded when no user is signed in.</summary>
        private const string SystemActor = "System";

        /// <summary>What the occupant screens read.</summary>
        private const string OccupantIncludes = "Plot,Plot.Village,CommunityMember";

        private readonly IUnitOfWork _context;
        private readonly ILogger<PlotOccupantService> _logger;
        private readonly IMapper _mapper;
        private readonly ICurrentUserContext _currentUser;
        #endregion

        /// <summary>
        /// Initializes a new instance of the <see cref="PlotOccupantService"/> class.
        /// </summary>
        /// <param name="context">The unit of work.</param>
        /// <param name="logger">The logger instance.</param>
        /// <param name="mapper">The auto mapper instance.</param>
        /// <param name="currentUser">The signed-in user, recorded on the audit columns.</param>
        public PlotOccupantService(
            IUnitOfWork context,
            ILogger<PlotOccupantService> logger,
            IMapper mapper,
            ICurrentUserContext currentUser)
        {
            _context = context ?? throw new ArgumentNullException(nameof(context));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
            _mapper = mapper ?? throw new ArgumentNullException(nameof(mapper));
            _currentUser = currentUser ?? throw new ArgumentNullException(nameof(currentUser));
        }

        /// <summary>
        /// Records a person as occupying a plot.
        /// </summary>
        /// <param name="plotOccupantViewModel">The posted occupant.</param>
        /// <returns>
        /// A <see cref="ValidationResponse"/> indicating success or carrying the reason it failed.
        /// </returns>
        public async Task<ValidationResponse> AddPlotOccupantAsync(
            PlotOccupantViewModel plotOccupantViewModel)
        {
            Guard.AgainstNull(plotOccupantViewModel, nameof(plotOccupantViewModel));

            try
            {
                if (plotOccupantViewModel.PlotId == Guid.Empty)
                {
                    return new ValidationResponse("A plot is required.");
                }

                if (plotOccupantViewModel.CommunityMemberId == Guid.Empty)
                {
                    return new ValidationResponse("A community member is required.");
                }

                if (!Enum.IsDefined(typeof(ePlotOccupantRole), plotOccupantViewModel.Role))
                {
                    return new ValidationResponse("Select a valid occupant role.");
                }

                if (plotOccupantViewModel.Role == ePlotOccupantRole.Inherited)
                {
                    // Left refused, as it was. Inheritance means moving a plot from a deceased
                    // member to an heir, which is a transfer with its own rules - not an
                    // occupant row - and the council has not specified them.
                    return new ValidationResponse(
                        "Recording an inherited plot is not supported yet. Assign the heir as the owner instead.");
                }

                var dateCheck = ValidateDates(plotOccupantViewModel);

                if (dateCheck.IsError)
                {
                    return dateCheck;
                }

                var plot = await _context.Plot.GetEntityAsync<Plot>(
                    p => p.Id == plotOccupantViewModel.PlotId,
                    asNoTracking: false);

                if (plot == null)
                {
                    return new ValidationResponse("That plot could not be found.");
                }

                if (!plot.IsActive)
                {
                    return new ValidationResponse(
                        $"Plot {plot.PlotNumber} is deactivated and cannot take occupants.");
                }

                // A reserved plot is being held for somebody. Allocating it to anyone else
                // would quietly defeat the reservation, so it is refused by name.
                if (plot.Status == ePlotStatus.Reserved
                    && plot.ReservedForCommunityMemberId.HasValue
                    && plot.ReservedForCommunityMemberId.Value != plotOccupantViewModel.CommunityMemberId)
                {
                    return new ValidationResponse(
                        $"Plot {plot.PlotNumber} is reserved for someone else. Release the reservation first.");
                }

                var member = await _context.CommunityMembers.GetEntityAsync<CommunityMember>(
                    cm => cm.Id == plotOccupantViewModel.CommunityMemberId);

                if (member == null)
                {
                    return new ValidationResponse("That community member could not be found.");
                }

                if (!member.IsActive)
                {
                    return new ValidationResponse("That community member's record is not active.");
                }

                if (member.IsDeceased)
                {
                    return new ValidationResponse(
                        "That community member is recorded as deceased, so a plot cannot be assigned to them.");
                }

                var alreadyOn = await _context.PlotOccupants.DoesEntityExistAsync<PlotOccupant>(
                    po => po.PlotId == plotOccupantViewModel.PlotId
                        && po.CommunityMemberId == plotOccupantViewModel.CommunityMemberId);

                if (alreadyOn)
                {
                    _logger.LogWarning(
                        "Refused a duplicate occupant for member {CommunityMemberId} on plot {PlotId}.",
                        plotOccupantViewModel.CommunityMemberId,
                        plotOccupantViewModel.PlotId);

                    return new ValidationResponse(
                        $"That member is already recorded as an occupant of plot {plot.PlotNumber}.");
                }

                // Whether this occupant becomes the plot's primary. An Owner is primary by
                // definition; anyone else is primary only if asked for and the plot has none.
                // Nothing checked this before, so a plot could carry several primary occupants
                // and the plot's own allocated member was whichever was written last.
                var wantsPrimary = plotOccupantViewModel.IsPrimaryOccupant
                    || plotOccupantViewModel.Role == ePlotOccupantRole.Owner;

                var existingPrimary = await _context.PlotOccupants.GetEntityAsync<PlotOccupant>(
                    po => po.PlotId == plot.Id && po.IsPrimaryOccupant && po.IsActive,
                    includes: "CommunityMember");

                if (wantsPrimary && existingPrimary != null)
                {
                    var holder = existingPrimary.CommunityMember == null
                        ? "another member"
                        : $"{existingPrimary.CommunityMember.FullName} {existingPrimary.CommunityMember.LastName}".Trim();

                    return new ValidationResponse(
                        $"Plot {plot.PlotNumber} is already held by {holder}. "
                        + "End that occupancy before assigning a new owner, or add this person in a different role.");
                }

                var actor = GetActor();
                var timestamp = DateTime.UtcNow;

                var occupant = _mapper.Map<PlotOccupant>(plotOccupantViewModel);

                occupant.Id = Guid.NewGuid();
                occupant.PlotId = plot.Id;
                occupant.CommunityMemberId = member.Id;
                occupant.IsPrimaryOccupant = wantsPrimary;
                occupant.StartDate = plotOccupantViewModel.StartDate.Date;
                occupant.EndDate = plotOccupantViewModel.EndDate?.Date;
                occupant.Notes = plotOccupantViewModel.Notes?.Trim();
                occupant.Name = $"{plot.PlotNumber}:{member.IDNumber}";
                occupant.IsActive = true;
                occupant.CreatedBy = actor;
                occupant.CreatedOn = timestamp;
                occupant.ModifiedBy = actor;
                occupant.ModifiedOn = timestamp;

                await _context.PlotOccupants.CreateEntityAsync(occupant);

                // History and the transaction are built here, field by field, rather than
                // mapped from view models through a helper that fetched the plot a second time.
                await _context.PlotHistory.CreateEntityAsync(new PlotHistory
                {
                    Id = Guid.NewGuid(),
                    PlotId = plot.Id,
                    OwnerId = wantsPrimary ? member.Id : plot.CommunityMemberId,
                    WardId = plot.WardId ?? Guid.Empty,
                    VillageId = plot.VillageId,
                    Size = plot.Size,
                    Type = plot.Type,
                    Status = wantsPrimary ? ePlotStatus.Assigned : plot.Status,
                    Timestamp = timestamp,
                    ChangeReason = wantsPrimary
                        ? $"Allocated to {member.FullName} {member.LastName}".Trim()
                        : $"{plotOccupantViewModel.Role} added: {member.FullName} {member.LastName}".Trim(),
                    Name = plot.PlotNumber,
                    IsActive = true,
                    CreatedBy = actor,
                    CreatedOn = timestamp,
                    ModifiedBy = actor,
                    ModifiedOn = timestamp,
                });

                await _context.PlotTransaction.CreateEntityAsync(new PlotTransaction
                {
                    Id = Guid.NewGuid(),
                    PlotId = plot.Id,
                    Type = ePlotTransactionType.Assignment,
                    TransactionDate = timestamp,
                    FromOwnerId = wantsPrimary ? plot.CommunityMemberId : null,
                    ToOwnerId = wantsPrimary ? member.Id : null,
                    Notes = plotOccupantViewModel.Notes?.Trim(),
                    Name = plot.PlotNumber,
                    IsActive = true,
                    CreatedBy = actor,
                    CreatedOn = timestamp,
                    ModifiedBy = actor,
                    ModifiedOn = timestamp,
                });

                // The plot is tracked, so this rides along on the same save rather than going
                // through a second round trip of the whole view model.
                if (wantsPrimary)
                {
                    plot.Status = ePlotStatus.Assigned;
                    plot.CommunityMemberId = member.Id;

                    // Allocation consumes the reservation.
                    plot.ReservedForCommunityMemberId = null;
                    plot.ReservedUntil = null;
                    plot.ModifiedBy = actor;
                    plot.ModifiedOn = timestamp;
                }

                var saveResult = await _context.SaveChangesAsync();

                if (saveResult.IsError)
                {
                    _logger.LogError(
                        "Failed to save occupant for member {CommunityMemberId} on plot {PlotId}: {Error}",
                        plotOccupantViewModel.CommunityMemberId,
                        plotOccupantViewModel.PlotId,
                        saveResult.ErrorDescription);

                    return new ValidationResponse("The plot occupant could not be saved.");
                }

                _logger.LogInformation(
                    "Recorded {Role} {CommunityMemberId} on plot {PlotId}; primary={Primary}.",
                    plotOccupantViewModel.Role,
                    member.Id,
                    plot.Id,
                    wantsPrimary);

                return new ValidationResponse();
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "An error occurred while recording an occupant for member {CommunityMemberId}.",
                    plotOccupantViewModel.CommunityMemberId);

                return new ValidationResponse("An error occurred while recording the plot occupant.");
            }
        }

        /// <summary>
        /// Ends an occupancy.
        /// </summary>
        /// <param name="plotOccupantViewModel">The view model carrying the identifier to end.</param>
        /// <returns>
        /// A <see cref="ValidationResponse"/> indicating success or carrying the reason it failed.
        /// </returns>
        /// <remarks>
        /// <para>
        /// This used to call the repository soft delete, whose only mutation is commented out,
        /// so it reported success and changed nothing.
        /// </para>
        /// <para>
        /// Ending a primary occupancy frees the plot: it goes back to vacant with nobody
        /// allocated, and the change is recorded in history. Without that the plot stayed
        /// Assigned to a member who no longer occupied it, and no new owner could be recorded
        /// because the primary slot was still taken.
        /// </para>
        /// </remarks>
        public async Task<ValidationResponse> DeletePlotOccupantAsync(
            PlotOccupantViewModel plotOccupantViewModel)
        {
            Guard.AgainstNull(plotOccupantViewModel, nameof(plotOccupantViewModel));

            if (plotOccupantViewModel.Id == Guid.Empty)
            {
                return new ValidationResponse("A plot occupant identifier is required.");
            }

            try
            {
                var occupant = await _context.PlotOccupants.GetEntityAsync<PlotOccupant>(
                    po => po.Id == plotOccupantViewModel.Id,
                    asNoTracking: false);

                if (occupant == null)
                {
                    return new ValidationResponse("That plot occupant could not be found.");
                }

                if (!occupant.IsActive)
                {
                    return new ValidationResponse("That occupancy has already been ended.");
                }

                var actor = GetActor();
                var timestamp = DateTime.UtcNow;

                occupant.IsActive = false;
                occupant.EndDate ??= timestamp.Date;
                occupant.ModifiedBy = actor;
                occupant.ModifiedOn = timestamp;

                await _context.PlotOccupants.UpdateEntityAsync(occupant);

                var plot = await _context.Plot.GetEntityAsync<Plot>(
                    p => p.Id == occupant.PlotId,
                    asNoTracking: false);

                if (plot != null && occupant.IsPrimaryOccupant)
                {
                    plot.Status = ePlotStatus.Vacant;
                    plot.CommunityMemberId = null;
                    plot.ModifiedBy = actor;
                    plot.ModifiedOn = timestamp;

                    await _context.PlotHistory.CreateEntityAsync(new PlotHistory
                    {
                        Id = Guid.NewGuid(),
                        PlotId = plot.Id,
                        OwnerId = occupant.CommunityMemberId,
                        WardId = plot.WardId ?? Guid.Empty,
                        VillageId = plot.VillageId,
                        Size = plot.Size,
                        Type = plot.Type,
                        Status = ePlotStatus.Vacant,
                        Timestamp = timestamp,
                        ChangeReason = "Occupancy ended; plot released",
                        Name = plot.PlotNumber,
                        IsActive = true,
                        CreatedBy = actor,
                        CreatedOn = timestamp,
                        ModifiedBy = actor,
                        ModifiedOn = timestamp,
                    });
                }

                var saveResult = await _context.SaveChangesAsync();

                if (saveResult.IsError)
                {
                    return new ValidationResponse("The occupancy could not be ended.");
                }

                _logger.LogInformation(
                    "Ended occupancy {OccupantId} on plot {PlotId}; primary={Primary}.",
                    occupant.Id,
                    occupant.PlotId,
                    occupant.IsPrimaryOccupant);

                return new ValidationResponse();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "An error occurred while ending the occupancy.");
                return new ValidationResponse("An error occurred while ending the occupancy.");
            }
        }

        /// <summary>
        /// Retrieves the active occupants with their plot, village and member details.
        /// </summary>
        /// <returns>Occupants ordered by plot, primary occupant first.</returns>
        public async Task<IEnumerable<PlotOccupantViewModel>> GetAllPlotOccupantsAsync()
        {
            try
            {
                var occupants = await _context.PlotOccupants.GetAllAsync<PlotOccupant>(
                    filter: po => po.IsActive,
                    includes: OccupantIncludes,
                    sort: q => q.OrderBy(po => po.Plot.PlotNumber)
                        .ThenByDescending(po => po.IsPrimaryOccupant));

                if (occupants == null || occupants.Count == 0)
                {
                    _logger.LogInformation("No active plot occupants found.");
                    return Enumerable.Empty<PlotOccupantViewModel>();
                }

                return _mapper.Map<IEnumerable<PlotOccupantViewModel>>(occupants);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "An error occurred while retrieving plot occupants.");
                throw;
            }
        }

        /// <summary>
        /// Retrieves an occupant by identifier.
        /// </summary>
        /// <param name="Id">The occupant identifier.</param>
        /// <returns>The occupant, or null when there is no such record.</returns>
        public async Task<PlotOccupantViewModel> GetPlotOccupantByIdAsync(Guid Id)
        {
            if (Id == Guid.Empty)
            {
                return null;
            }

            try
            {
                var occupant = await _context.PlotOccupants.GetEntityAsync<PlotOccupant>(
                    po => po.Id == Id,
                    includes: OccupantIncludes);

                return occupant == null ? null : _mapper.Map<PlotOccupantViewModel>(occupant);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "An error occurred while retrieving plot occupant {OccupantId}.", Id);
                throw;
            }
        }

        /// <summary>
        /// Updates an occupancy's role, dates and notes.
        /// </summary>
        /// <param name="plotOccupantViewModel">The updated occupant.</param>
        /// <returns>
        /// A <see cref="ValidationResponse"/> indicating success or carrying the reason it failed.
        /// </returns>
        /// <remarks>
        /// Neither the plot nor the member is changeable: an occupancy is about one person on
        /// one plot, and moving it would be a transfer. Whether the occupancy is primary is not
        /// changed here either, because that decides the plot's own allocation — it is set when
        /// the occupancy is created and released when it ends.
        /// </remarks>
        public async Task<ValidationResponse> UpdatePlotOccupantAsync(
            PlotOccupantViewModel plotOccupantViewModel)
        {
            Guard.AgainstNull(plotOccupantViewModel, nameof(plotOccupantViewModel));

            if (plotOccupantViewModel.Id == Guid.Empty)
            {
                return new ValidationResponse("A plot occupant identifier is required.");
            }

            if (!Enum.IsDefined(typeof(ePlotOccupantRole), plotOccupantViewModel.Role))
            {
                return new ValidationResponse("Select a valid occupant role.");
            }

            var dateCheck = ValidateDates(plotOccupantViewModel);

            if (dateCheck.IsError)
            {
                return dateCheck;
            }

            try
            {
                var occupant = await _context.PlotOccupants.GetEntityAsync<PlotOccupant>(
                    po => po.Id == plotOccupantViewModel.Id,
                    asNoTracking: false);

                if (occupant == null)
                {
                    return new ValidationResponse("That plot occupant could not be found.");
                }

                occupant.Role = plotOccupantViewModel.Role;
                occupant.StartDate = plotOccupantViewModel.StartDate.Date;
                occupant.EndDate = plotOccupantViewModel.EndDate?.Date;
                occupant.Notes = plotOccupantViewModel.Notes?.Trim();
                occupant.ModifiedBy = GetActor();
                occupant.ModifiedOn = DateTime.UtcNow;

                await _context.PlotOccupants.UpdateEntityAsync(occupant);

                var saveResult = await _context.SaveChangesAsync();

                if (saveResult.IsError)
                {
                    return new ValidationResponse("The plot occupant could not be updated.");
                }

                _logger.LogInformation("Updated plot occupant {OccupantId}.", occupant.Id);

                return new ValidationResponse();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "An error occurred while updating the plot occupant.");
                return new ValidationResponse("An error occurred while updating the plot occupant.");
            }
        }

        #region Helpers

        /// <summary>
        /// Checks the occupancy dates. Nothing checked them before, so an occupancy could start
        /// in the far future or end before it began.
        /// </summary>
        private static ValidationResponse ValidateDates(PlotOccupantViewModel model)
        {
            if (model.StartDate == default)
            {
                return new ValidationResponse("An occupancy start date is required.");
            }

            if (model.StartDate.Date > DateTime.UtcNow.Date.AddYears(1))
            {
                return new ValidationResponse(
                    "An occupancy cannot start more than a year from now.");
            }

            if (model.EndDate.HasValue && model.EndDate.Value.Date < model.StartDate.Date)
            {
                return new ValidationResponse("An occupancy cannot end before it starts.");
            }

            return new ValidationResponse();
        }

        /// <summary>
        /// Gets the signed-in user for the audit columns, or the system actor.
        /// </summary>
        private string GetActor()
        {
            var name = _currentUser.Principal?.Identity?.Name;
            return string.IsNullOrWhiteSpace(name) ? SystemActor : name;
        }

        #endregion
    }
}
