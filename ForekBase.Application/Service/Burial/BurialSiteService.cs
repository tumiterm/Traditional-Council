// <copyright file="BurialSiteService.cs" company="Forek ICT Services">
//     Copyright © Forek ICT Services.
// </copyright>
// Created By:      Itumeleng Oliphant - (on DESKTOP-72504AI)
// Created Date:    15/Jun/2025 21:11 PM
// Purpose:         Defines the BurialSiteService.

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

namespace ForekBase.Application.Service.Burial
{
    /// <summary>
    /// Service responsible for managing burial plot operations.
    /// </summary>
    public class BurialSiteService : IBurialSiteService
    {
        #region Private Fields

        /// <summary>Actor recorded when no user is signed in.</summary>
        private const string SystemActor = "System";

        /// <summary>
        /// Navigation properties the plot screens read. Kept as a constant because the two
        /// read methods used to carry slightly different hand-written strings, and one of them
        /// had a stray space in it. The repository splits this on commas without trimming, so
        /// a space made the path invalid and EF threw on every call.
        /// </summary>
        private const string PlotIncludes =
            "Cemetery,BurialRecord,BurialRecord.DeathReport,BurialRecord.DeathReport.CommunityMember";

        private readonly IUnitOfWork _context;
        private readonly ILogger<BurialSiteService> _logger;
        private readonly IMapper _mapper;
        private readonly ICurrentUserContext _currentUser;
        #endregion

        /// <summary>
        /// Initializes a new instance of the <see cref="BurialSiteService"/> class.
        /// </summary>
        /// <param name="context">The unit of work.</param>
        /// <param name="logger">The logger instance.</param>
        /// <param name="mapper">The auto mapper instance.</param>
        /// <param name="currentUser">The signed-in user, recorded on the audit columns.</param>
        public BurialSiteService(
            IUnitOfWork context,
            ILogger<BurialSiteService> logger,
            IMapper mapper,
            ICurrentUserContext currentUser)
        {
            _context = context ?? throw new ArgumentNullException(nameof(context));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
            _mapper = mapper ?? throw new ArgumentNullException(nameof(mapper));
            _currentUser = currentUser ?? throw new ArgumentNullException(nameof(currentUser));
        }

        /// <summary>
        /// Asynchronously adds a new burial plot.
        /// </summary>
        /// <param name="burialSiteViewModel">The view model containing the plot details to add.</param>
        /// <returns>
        /// A <see cref="ValidationResponse"/> indicating success or carrying the reason it failed.
        /// </returns>
        /// <remarks>
        /// The plot number used to go unchecked: a blank one reached a non-nullable column and
        /// came back as a raw database error, and nothing confirmed the cemetery existed, so a
        /// stale identifier surfaced as a foreign key violation under the same generic message.
        /// </remarks>
        public async Task<ValidationResponse> AddBurialSiteAsync(BurialSiteViewModel burialSiteViewModel)
        {
            Guard.AgainstNull(burialSiteViewModel, nameof(burialSiteViewModel));

            var cemetery = await _context.Cemetery.GetEntityAsync<Cemetery>(
                c => c.Id == burialSiteViewModel.CemeteryId,
                asNoTracking: false);

            var validation = await ValidateAsync(burialSiteViewModel, cemetery, isUpdate: false);

            if (validation.IsError)
            {
                return validation;
            }

            try
            {
                var plotNumber = burialSiteViewModel.PlotNumber.Trim();

                var burialSite = _mapper.Map<BurialSite>(burialSiteViewModel);

                burialSite.Id = Guid.NewGuid();
                burialSite.PlotNumber = plotNumber;
                burialSite.Name = plotNumber;
                burialSite.IsActive = true;

                // A plot may be created already reserved for a family, but never sold: a sale
                // belongs to a burial, and a plot cannot have been used before it exists.
                burialSite.BurialPlotStatus =
                    burialSiteViewModel.BurialPlotStatus == eBurialPlotStatus.Reserved
                        ? eBurialPlotStatus.Reserved
                        : eBurialPlotStatus.Available;

                var actor = GetActor();
                var timestamp = DateTime.UtcNow;

                burialSite.CreatedBy = actor;
                burialSite.CreatedOn = timestamp;
                burialSite.ModifiedBy = actor;
                burialSite.ModifiedOn = timestamp;

                await _context.BurialSite.CreateEntityAsync(burialSite);

                // The cemetery carries a denormalised plot counter that nothing was keeping in
                // step, so it stayed at whatever was typed on the registration form.
                cemetery.PlotsAllocated += 1;
                cemetery.ModifiedBy = actor;
                cemetery.ModifiedOn = timestamp;

                var saveResult = await _context.SaveChangesAsync();

                if (saveResult.IsError)
                {
                    _logger.LogError(
                        "Failed to save plot {PlotNumber} in cemetery {CemeteryId}.",
                        plotNumber,
                        burialSite.CemeteryId);

                    return new ValidationResponse("The burial plot could not be saved.");
                }

                _logger.LogInformation(
                    "Created plot {PlotNumber} ({BurialSiteId}) in cemetery {CemeteryId}.",
                    plotNumber,
                    burialSite.Id,
                    burialSite.CemeteryId);

                return new ValidationResponse();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "An error occurred while adding the burial plot.");
                return new ValidationResponse("An error occurred while adding the burial plot.");
            }
        }

        /// <summary>
        /// Deactivates a burial plot so it is no longer offered for a burial.
        /// </summary>
        /// <param name="burialSiteViewModel">The view model carrying the identifier to deactivate.</param>
        /// <returns>
        /// A <see cref="ValidationResponse"/> indicating success or carrying the reason it failed.
        /// </returns>
        /// <remarks>
        /// <para>
        /// This used to call the repository soft delete, whose only mutation is commented out,
        /// so it reported success and changed nothing.
        /// </para>
        /// <para>
        /// A plot holding a burial is never removed or deactivated. The burial record points at
        /// it with no cascade, so a real delete failed on the foreign key and surfaced as a
        /// generic error; and a plot with someone buried in it is a record, not a listing.
        /// </para>
        /// </remarks>
        public async Task<ValidationResponse> DeleteBurialSiteAsync(BurialSiteViewModel burialSiteViewModel)
        {
            Guard.AgainstNull(burialSiteViewModel, nameof(burialSiteViewModel));

            if (burialSiteViewModel.Id == Guid.Empty)
            {
                return new ValidationResponse("A burial plot identifier is required.");
            }

            try
            {
                var burialSite = await _context.BurialSite.GetEntityAsync<BurialSite>(
                    bs => bs.Id == burialSiteViewModel.Id,
                    asNoTracking: false);

                if (burialSite == null)
                {
                    return new ValidationResponse("That burial plot could not be found.");
                }

                var isOccupied = await _context.BurialRecord
                    .DoesEntityExistAsync<BurialRecord>(br => br.BurialSiteId == burialSite.Id);

                if (isOccupied)
                {
                    return new ValidationResponse(
                        $"Plot {burialSite.PlotNumber} holds a burial and cannot be removed.");
                }

                if (!burialSite.IsActive)
                {
                    return new ValidationResponse("That burial plot is already deactivated.");
                }

                var actor = GetActor();
                var timestamp = DateTime.UtcNow;

                burialSite.IsActive = false;
                burialSite.ModifiedBy = actor;
                burialSite.ModifiedOn = timestamp;

                await _context.BurialSite.UpdateEntityAsync(burialSite);

                var cemetery = await _context.Cemetery.GetEntityAsync<Cemetery>(
                    c => c.Id == burialSite.CemeteryId,
                    asNoTracking: false);

                if (cemetery != null && cemetery.PlotsAllocated > 0)
                {
                    cemetery.PlotsAllocated -= 1;
                    cemetery.ModifiedBy = actor;
                    cemetery.ModifiedOn = timestamp;
                }

                var saveResult = await _context.SaveChangesAsync();

                if (saveResult.IsError)
                {
                    return new ValidationResponse("The burial plot could not be deactivated.");
                }

                _logger.LogInformation("Deactivated burial plot {BurialSiteId}.", burialSite.Id);

                return new ValidationResponse();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "An error occurred while deactivating the burial plot.");
                return new ValidationResponse("An error occurred while deactivating the burial plot.");
            }
        }

        /// <summary>
        /// Asynchronously retrieves the active burial plots with their cemetery and occupant.
        /// </summary>
        /// <returns>
        /// An <see cref="IEnumerable{BurialSiteViewModel}"/> of plots, ordered by cemetery then
        /// plot number, or an empty collection if there are none.
        /// </returns>
        public async Task<IEnumerable<BurialSiteViewModel>> GetAllBurialSitesAsync()
        {
            try
            {
                var burialSites = await _context.BurialSite.GetAllAsync<BurialSite>(
                    filter: bs => bs.IsActive,
                    includes: PlotIncludes,
                    sort: q => q.OrderBy(bs => bs.Cemetery.Name).ThenBy(bs => bs.PlotNumber));

                if (burialSites == null || burialSites.Count == 0)
                {
                    _logger.LogInformation("No active burial plots found.");
                    return Enumerable.Empty<BurialSiteViewModel>();
                }

                return _mapper.Map<IEnumerable<BurialSiteViewModel>>(burialSites);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "An error occurred while retrieving burial plots.");
                throw;
            }
        }

        /// <summary>
        /// Asynchronously retrieves the plots in one cemetery that can still take a burial.
        /// </summary>
        /// <param name="cemeteryId">
        /// The cemetery to look in, or null for every active cemetery.
        /// </param>
        /// <returns>The available plots, ordered by cemetery then plot number.</returns>
        /// <remarks>
        /// The burial configuration screen used to offer every plot in the council, sold ones
        /// included, so a clerk could pick a plot that already held a burial and only find out
        /// when the unique index rejected it.
        /// </remarks>
        public async Task<IEnumerable<BurialSiteViewModel>> GetAvailableBurialSitesAsync(Guid? cemeteryId = null)
        {
            try
            {
                var burialSites = await _context.BurialSite.GetAllAsync<BurialSite>(
                    filter: bs => bs.IsActive
                        && bs.BurialPlotStatus != eBurialPlotStatus.Sold
                        && bs.BurialRecord == null
                        && (cemeteryId == null || bs.CemeteryId == cemeteryId.Value),
                    includes: "Cemetery",
                    sort: q => q.OrderBy(bs => bs.Cemetery.Name).ThenBy(bs => bs.PlotNumber));

                if (burialSites == null || burialSites.Count == 0)
                {
                    return Enumerable.Empty<BurialSiteViewModel>();
                }

                return _mapper.Map<IEnumerable<BurialSiteViewModel>>(burialSites);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "An error occurred while retrieving available burial plots.");
                throw;
            }
        }

        /// <summary>
        /// Asynchronously retrieves a burial plot by its unique identifier.
        /// </summary>
        /// <param name="id">The unique identifier of the plot to retrieve.</param>
        /// <returns>
        /// A <see cref="BurialSiteViewModel"/> representing the plot, or null when there is no
        /// such plot.
        /// </returns>
        /// <remarks>
        /// The include string here carried a stray space before one path. The repository splits
        /// on commas without trimming, so EF was handed an invalid include and threw on every
        /// call — which took the burial certificate download down with it, since that is the
        /// only caller. Both read methods share one constant now.
        /// </remarks>
        public async Task<BurialSiteViewModel> GetBurialSiteByIdAsync(Guid id)
        {
            if (id == Guid.Empty)
            {
                return null;
            }

            try
            {
                var burialSite = await _context.BurialSite.GetEntityAsync<BurialSite>(
                    bs => bs.Id == id,
                    includes: PlotIncludes);

                if (burialSite == null)
                {
                    _logger.LogInformation("Burial plot {BurialSiteId} was not found.", id);
                    return null;
                }

                return _mapper.Map<BurialSiteViewModel>(burialSite);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "An error occurred while retrieving burial plot {BurialSiteId}.", id);
                throw;
            }
        }

        /// <summary>
        /// Marks the specified burial plot as sold and records who did it.
        /// </summary>
        /// <param name="burialSiteId">The unique identifier of the plot. Cannot be empty.</param>
        /// <param name="user">
        /// The user performing the operation. When null, empty or whitespace the signed-in user
        /// is used, falling back to the system actor.
        /// </param>
        /// <returns>
        /// A <see cref="ValidationResponse"/> indicating success or carrying the reason it failed.
        /// </returns>
        /// <remarks>
        /// This used to return void and throw through its guards, so a caller could not tell a
        /// plot that was already sold from one that was not there. It is only for selling a plot
        /// on its own: the plot a burial uses is marked inside the death report's own save, so
        /// the burial and the plot status either both land or neither does.
        /// </remarks>
        public async Task<ValidationResponse> MarkPlotSoldAsync(Guid burialSiteId, string user)
        {
            if (burialSiteId == Guid.Empty)
            {
                return new ValidationResponse("A burial plot identifier is required.");
            }

            try
            {
                var site = await _context.BurialSite.GetEntityAsync<BurialSite>(
                    bs => bs.Id == burialSiteId,
                    asNoTracking: false);

                if (site == null)
                {
                    return new ValidationResponse("That burial plot could not be found.");
                }

                if (site.BurialPlotStatus == eBurialPlotStatus.Sold)
                {
                    return new ValidationResponse($"Plot {site.PlotNumber} is already sold.");
                }

                site.BurialPlotStatus = eBurialPlotStatus.Sold;
                site.ModifiedBy = string.IsNullOrWhiteSpace(user) ? GetActor() : user;
                site.ModifiedOn = DateTime.UtcNow;

                await _context.BurialSite.UpdateEntityAsync(site);

                var saveResult = await _context.SaveChangesAsync();

                return saveResult.IsError
                    ? new ValidationResponse("The burial plot status could not be updated.")
                    : new ValidationResponse();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "An error occurred while marking burial plot {BurialSiteId} sold.", burialSiteId);
                return new ValidationResponse("An error occurred while updating the burial plot.");
            }
        }

        /// <summary>
        /// Asynchronously updates an existing burial plot.
        /// </summary>
        /// <param name="burialSiteViewModel">The view model containing the updated plot details.</param>
        /// <returns>
        /// A <see cref="ValidationResponse"/> indicating success or carrying the reason it failed.
        /// </returns>
        /// <remarks>
        /// The update path used to skip the duplicate check, so renaming a plot onto a number
        /// already used in the same cemetery reached the unique index and came back as a generic
        /// error. A plot that holds a burial can no longer be moved to another cemetery either.
        /// </remarks>
        public async Task<ValidationResponse> UpdateBurialSiteAsync(BurialSiteViewModel burialSiteViewModel)
        {
            Guard.AgainstNull(burialSiteViewModel, nameof(burialSiteViewModel));

            if (burialSiteViewModel.Id == Guid.Empty)
            {
                return new ValidationResponse("A burial plot identifier is required.");
            }

            try
            {
                var existing = await _context.BurialSite.GetEntityAsync<BurialSite>(
                    bs => bs.Id == burialSiteViewModel.Id,
                    asNoTracking: false);

                if (existing == null)
                {
                    return new ValidationResponse("That burial plot could not be found.");
                }

                var cemetery = await _context.Cemetery.GetEntityAsync<Cemetery>(
                    c => c.Id == burialSiteViewModel.CemeteryId);

                var validation = await ValidateAsync(burialSiteViewModel, cemetery, isUpdate: true);

                if (validation.IsError)
                {
                    return validation;
                }

                if (existing.CemeteryId != burialSiteViewModel.CemeteryId)
                {
                    var isOccupied = await _context.BurialRecord
                        .DoesEntityExistAsync<BurialRecord>(br => br.BurialSiteId == existing.Id);

                    if (isOccupied)
                    {
                        return new ValidationResponse(
                            $"Plot {existing.PlotNumber} holds a burial and cannot be moved to another cemetery.");
                    }
                }

                // The mapper ignores the identifier, the status, the label, the audit columns and
                // both navigations, so only the fields a user may set are written.
                _mapper.Map(burialSiteViewModel, existing);

                existing.PlotNumber = burialSiteViewModel.PlotNumber.Trim();
                existing.Name = existing.PlotNumber;
                existing.ModifiedBy = GetActor();
                existing.ModifiedOn = DateTime.UtcNow;

                await _context.BurialSite.UpdateEntityAsync(existing);

                var saveResult = await _context.SaveChangesAsync();

                if (saveResult.IsError)
                {
                    return new ValidationResponse("The burial plot could not be updated.");
                }

                _logger.LogInformation("Updated burial plot {BurialSiteId}.", existing.Id);

                return new ValidationResponse();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "An error occurred while updating the burial plot.");
                return new ValidationResponse("An error occurred while updating the burial plot.");
            }
        }


        /// <summary>
        /// Counts the active burial plots, for the metric tiles on the configuration screen.
        /// </summary>
        /// <returns>The number of active plots.</returns>
        /// <remarks>
        /// Counted at the database. The screen's three metric tiles read ViewBag values that
        /// nothing set, so each one showed "--"; loading every plot to count them would have
        /// been a worse answer.
        /// </remarks>
        public async Task<int> GetBurialSiteCountAsync()
        {
            try
            {
                return await _context.BurialSite.CountAsync<BurialSite>(bs => bs.IsActive);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "An error occurred while counting burial plots.");
                return 0;
            }
        }
        #region Helpers

        /// <summary>
        /// Checks everything a burial plot has to satisfy before it is written.
        /// </summary>
        /// <param name="model">The posted plot.</param>
        /// <param name="cemetery">The cemetery it belongs to, already loaded, or null.</param>
        /// <param name="isUpdate">
        /// True when the row already exists, so the plot number check excludes it and the
        /// capacity check is skipped.
        /// </param>
        /// <returns>A successful response, or the first reason the plot was rejected.</returns>
        private async Task<ValidationResponse> ValidateAsync(
            BurialSiteViewModel model,
            Cemetery cemetery,
            bool isUpdate)
        {
            if (string.IsNullOrWhiteSpace(model.PlotNumber))
            {
                return new ValidationResponse("A plot number is required.");
            }

            var plotNumber = model.PlotNumber.Trim();

            if (plotNumber.Length > 40)
            {
                return new ValidationResponse("A plot number cannot be longer than 40 characters.");
            }

            if (model.CemeteryId == Guid.Empty)
            {
                return new ValidationResponse("A cemetery is required.");
            }

            if (cemetery == null)
            {
                return new ValidationResponse("That cemetery could not be found.");
            }

            if (!cemetery.IsActive)
            {
                return new ValidationResponse(
                    $"{cemetery.Name} is deactivated and cannot take new plots.");
            }

            var plotNumberTaken = isUpdate
                ? await _context.BurialSite.DoesEntityExistAsync<BurialSite>(
                    bs => bs.CemeteryId == model.CemeteryId
                        && bs.PlotNumber == plotNumber
                        && bs.Id != model.Id)
                : await _context.BurialSite.DoesEntityExistAsync<BurialSite>(
                    bs => bs.CemeteryId == model.CemeteryId && bs.PlotNumber == plotNumber);

            if (plotNumberTaken)
            {
                return new ValidationResponse(
                    $"{cemetery.Name} already has a plot {plotNumber}.");
            }

            if (model.Price.HasValue && model.Price.Value < 0)
            {
                return new ValidationResponse("A plot price cannot be negative.");
            }

            if (!Enum.IsDefined(typeof(eBurialSection), model.Section))
            {
                return new ValidationResponse("Select a valid section.");
            }

            // The cemetery records a capacity that nothing was checking, so plots could be
            // created indefinitely past it.
            if (!isUpdate && cemetery.TotalCapacity > 0)
            {
                var plotsCreated = await _context.BurialSite
                    .CountAsync<BurialSite>(bs => bs.CemeteryId == cemetery.Id && bs.IsActive);

                if (plotsCreated >= cemetery.TotalCapacity)
                {
                    return new ValidationResponse(
                        $"{cemetery.Name} is full: all {cemetery.TotalCapacity} plots have been created.");
                }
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
