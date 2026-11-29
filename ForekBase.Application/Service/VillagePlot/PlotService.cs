// <copyright file="PlotService.cs" company="Forek ICT Services">
//     Copyright © Forek ICT Services.
// </copyright>
// Created By:      Itumeleng Oliphant - (on DESKTOP-72504AI)
// Created Date:    23/06/2025 12:04 PM
// Purpose:         Defines the PlotService.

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
using System.Threading;
using System.Threading.Tasks;
#endregion

namespace ForekBase.Application.Service.VillagePlot
{
    /// <summary>
    /// Service responsible for managing plot operations.
    /// </summary>
    public class PlotService : IPlotService
    {
        #region Private Fields

        /// <summary>Actor recorded when no user is signed in.</summary>
        private const string SystemActor = "System";

        /// <summary>
        /// What the plot list and detail screens read. The three child collections are
        /// deliberately absent: including all of them on a list query multiplies the rows out
        /// and nothing on the list shows them.
        /// </summary>
        private const string PlotIncludes = "Village,Ward,CommunityMember,Occupants";

        private readonly IUnitOfWork _context;
        private readonly ILogger<PlotService> _logger;
        private readonly IMapper _mapper;
        private readonly ICurrentUserContext _currentUser;
        #endregion

        /// <summary>
        /// Initializes a new instance of the <see cref="PlotService"/> class.
        /// </summary>
        /// <param name="context">The unit of work.</param>
        /// <param name="logger">The logger instance.</param>
        /// <param name="mapper">The auto mapper instance.</param>
        /// <param name="currentUser">The signed-in user, recorded on the audit columns.</param>
        public PlotService(
            IUnitOfWork context,
            ILogger<PlotService> logger,
            IMapper mapper,
            ICurrentUserContext currentUser)
        {
            _context = context ?? throw new ArgumentNullException(nameof(context));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
            _mapper = mapper ?? throw new ArgumentNullException(nameof(mapper));
            _currentUser = currentUser ?? throw new ArgumentNullException(nameof(currentUser));
        }

        /// <summary>
        /// Adds a new plot.
        /// </summary>
        /// <param name="plotViewModel">The posted plot.</param>
        /// <returns>
        /// A <see cref="ValidationResponse"/> indicating success or carrying the reason it failed.
        /// </returns>
        /// <remarks>
        /// <para>
        /// The plot number the user typed is kept. It used to be overwritten unconditionally
        /// with <c>$"P-{yyMMdd}-{Random.Next(1000, 9999)}"</c> — and the duplicate check ran
        /// against the number the user supplied, which was then discarded, so the check
        /// validated a value that never reached the database. A fresh <c>Random</c> per call
        /// also seeds from the clock, so two plots created in the same tick got the same number.
        /// </para>
        /// <para>
        /// Where no number is given, one is derived from the village code and the next free
        /// sequence, and either way it has to be free within the village — which is what the new
        /// unique index covers.
        /// </para>
        /// </remarks>
        public async Task<ValidationResponse> AddPlotAsync(PlotViewModel plotViewModel)
        {
            Guard.AgainstNull(plotViewModel, nameof(plotViewModel));

            try
            {
                var village = await _context.Village.GetEntityAsync<Village>(
                    v => v.Id == plotViewModel.VillageId);

                var validation = await ValidateAsync(plotViewModel, village, isUpdate: false);

                if (validation.IsError)
                {
                    return validation;
                }

                var plotNumber = string.IsNullOrWhiteSpace(plotViewModel.PlotNumber)
                    ? await DerivePlotNumberAsync(village)
                    : plotViewModel.PlotNumber.Trim();

                if (await PlotNumberTakenAsync(plotViewModel.VillageId, plotNumber, excluding: null))
                {
                    return new ValidationResponse(
                        $"{village.Name} already has a plot {plotNumber}.");
                }

                var plot = _mapper.Map<Plot>(plotViewModel);

                plot.Id = Guid.NewGuid();
                plot.PlotNumber = plotNumber;
                plot.Name = plotNumber;
                plot.Description = plotViewModel.Description?.Trim();
                plot.IsActive = true;

                // A new plot is vacant and allocated to nobody. The view model carries both a
                // status and a member identifier, and mapping them straight through let a plot
                // be created already allocated while its status still said Vacant.
                plot.Status = ePlotStatus.Vacant;
                plot.CommunityMemberId = null;

                var actor = GetActor();
                var timestamp = DateTime.UtcNow;

                plot.CreatedBy = actor;
                plot.CreatedOn = timestamp;
                plot.ModifiedBy = actor;
                plot.ModifiedOn = timestamp;

                await _context.Plot.CreateEntityAsync(plot);

                var saveResult = await _context.SaveChangesAsync();

                if (saveResult.IsError)
                {
                    _logger.LogError(
                        "Failed to save plot {PlotNumber} in village {VillageId}.",
                        plotNumber,
                        plotViewModel.VillageId);

                    return new ValidationResponse("The plot could not be saved.");
                }

                _logger.LogInformation(
                    "Registered plot {PlotNumber} ({PlotId}) in village {VillageId}.",
                    plotNumber,
                    plot.Id,
                    plot.VillageId);

                return new ValidationResponse();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "An error occurred while adding the plot.");
                return new ValidationResponse("An error occurred while adding the plot.");
            }
        }

        /// <summary>
        /// Deactivates a plot so it is no longer offered or listed.
        /// </summary>
        /// <param name="plotViewModel">The view model carrying the identifier to deactivate.</param>
        /// <returns>
        /// A <see cref="ValidationResponse"/> indicating success or carrying the reason it failed.
        /// </returns>
        /// <remarks>
        /// <para>
        /// This used to call the repository soft delete, whose only mutation is commented out,
        /// so it reported success and changed nothing.
        /// </para>
        /// <para>
        /// A plot with occupants is never removed. It is the parent of its occupants,
        /// transactions, documents and history — the record of who has held the land — and a
        /// plot someone lives on is a record, not a listing.
        /// </para>
        /// </remarks>
        public async Task<ValidationResponse> DeletePlotAsync(PlotViewModel plotViewModel)
        {
            Guard.AgainstNull(plotViewModel, nameof(plotViewModel));

            if (plotViewModel.Id == Guid.Empty)
            {
                return new ValidationResponse("A plot identifier is required.");
            }

            try
            {
                var plot = await _context.Plot.GetEntityAsync<Plot>(
                    p => p.Id == plotViewModel.Id,
                    asNoTracking: false);

                if (plot == null)
                {
                    return new ValidationResponse("That plot could not be found.");
                }

                if (!plot.IsActive)
                {
                    return new ValidationResponse("That plot is already deactivated.");
                }

                var occupants = await _context.PlotOccupants.CountAsync<PlotOccupant>(
                    o => o.PlotId == plot.Id && o.IsActive);

                if (occupants > 0)
                {
                    return new ValidationResponse(
                        $"Plot {plot.PlotNumber} has {occupants} recorded "
                        + $"{(occupants == 1 ? "occupant" : "occupants")} and cannot be removed.");
                }

                var actor = GetActor();
                var timestamp = DateTime.UtcNow;

                plot.IsActive = false;
                plot.Status = ePlotStatus.Archived;
                plot.ModifiedBy = actor;
                plot.ModifiedOn = timestamp;

                await _context.Plot.UpdateEntityAsync(plot);

                var saveResult = await _context.SaveChangesAsync();

                if (saveResult.IsError)
                {
                    return new ValidationResponse("The plot could not be deactivated.");
                }

                _logger.LogInformation("Deactivated plot {PlotId}.", plot.Id);

                return new ValidationResponse();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "An error occurred while deactivating the plot.");
                return new ValidationResponse("An error occurred while deactivating the plot.");
            }
        }

        /// <summary>
        /// Retrieves the active plots with their village, ward, allocated member and occupant
        /// count.
        /// </summary>
        /// <returns>Plots ordered by village then plot number.</returns>
        /// <remarks>
        /// The three child collections — transactions, documents and history — used to be
        /// included here as well. Three collection includes on one query multiply the rows out
        /// before EF stitches them back together, and nothing on the list reads them.
        /// </remarks>
        public async Task<IEnumerable<PlotViewModel>> GetAllPlotsAsync()
        {
            try
            {
                var plots = await _context.Plot.GetAllAsync<Plot>(
                    filter: p => p.IsActive,
                    includes: PlotIncludes,
                    sort: q => q.OrderBy(p => p.Village.Name).ThenBy(p => p.PlotNumber));

                if (plots == null || plots.Count == 0)
                {
                    _logger.LogInformation("No active plots found.");
                    return Enumerable.Empty<PlotViewModel>();
                }

                return _mapper.Map<IEnumerable<PlotViewModel>>(plots);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "An error occurred while retrieving plots.");
                throw;
            }
        }

        /// <summary>
        /// Retrieves a plot by its unique identifier.
        /// </summary>
        /// <param name="Id">The plot identifier.</param>
        /// <returns>
        /// A <see cref="PlotViewModel"/>, or null when there is no such plot.
        /// </returns>
        /// <remarks>
        /// Returns null rather than throwing when nothing matches: a missing row is an ordinary
        /// answer for a caller that was handed an identifier.
        /// </remarks>
        public async Task<PlotViewModel> GetPlotByIdAsync(Guid Id)
        {
            if (Id == Guid.Empty)
            {
                return null;
            }

            try
            {
                var plot = await _context.Plot.GetEntityAsync<Plot>(
                    p => p.Id == Id,
                    includes: PlotIncludes + ",Transactions,Documents,History");

                if (plot == null)
                {
                    _logger.LogInformation("Plot {PlotId} was not found.", Id);
                    return null;
                }

                return _mapper.Map<PlotViewModel>(plot);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "An error occurred while retrieving plot {PlotId}.", Id);
                throw;
            }
        }

        /// <summary>
        /// Updates an existing plot.
        /// </summary>
        /// <param name="plotViewModel">The view model containing the updated plot details.</param>
        /// <returns>
        /// A <see cref="ValidationResponse"/> indicating success or carrying the reason it failed.
        /// </returns>
        /// <remarks>
        /// The guard here read <c>Guard.AgainstNull(plotViewModel, nameof(existingPlot))</c> —
        /// it checked the view model, which the line above had already established was not
        /// null, while naming the entity. So a plot that did not exist went straight into
        /// <c>_mapper.Map(viewModel, null)</c> and came back as a generic error. Neither the
        /// plot number nor the status is writable through here: the number is unique and the
        /// status follows allocation.
        /// </remarks>
        public async Task<ValidationResponse> UpdatePlotAsync(PlotViewModel plotViewModel)
        {
            Guard.AgainstNull(plotViewModel, nameof(plotViewModel));

            if (plotViewModel.Id == Guid.Empty)
            {
                return new ValidationResponse("A plot identifier is required.");
            }

            try
            {
                var plot = await _context.Plot.GetEntityAsync<Plot>(
                    p => p.Id == plotViewModel.Id,
                    asNoTracking: false);

                if (plot == null)
                {
                    return new ValidationResponse("That plot could not be found.");
                }

                var village = await _context.Village.GetEntityAsync<Village>(
                    v => v.Id == plotViewModel.VillageId);

                var validation = await ValidateAsync(plotViewModel, village, isUpdate: true);

                if (validation.IsError)
                {
                    return validation;
                }

                // The mapper ignores the identifier, the plot number, the status, the allocated
                // member, every navigation and the audit columns.
                _mapper.Map(plotViewModel, plot);

                plot.Description = plotViewModel.Description?.Trim();
                plot.ModifiedBy = GetActor();
                plot.ModifiedOn = DateTime.UtcNow;

                await _context.Plot.UpdateEntityAsync(plot);

                var saveResult = await _context.SaveChangesAsync();

                if (saveResult.IsError)
                {
                    return new ValidationResponse("The plot could not be updated.");
                }

                _logger.LogInformation("Updated plot {PlotId}.", plot.Id);

                return new ValidationResponse();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "An error occurred while updating the plot.");
                return new ValidationResponse("An error occurred while updating the plot.");
            }
        }

        /// <summary>
        /// Retrieves the vacant plots, formatted for a selection control.
        /// </summary>
        /// <param name="cancellationToken">A token to observe while querying.</param>
        /// <returns>Vacant plots ordered by village then plot number.</returns>
        /// <remarks>
        /// <para>
        /// The display text used to be composed inside the projection, calling
        /// <c>Status.GetDisplayName()</c> — an extension method over <see cref="Enum"/> that
        /// reads a display attribute by reflection. EF cannot translate that to SQL, so it
        /// falls back to evaluating the projection on the client, which means the plot and its
        /// ward are materialised in full to build one string per row. It worked; it just did
        /// far more work than the dropdown needed.
        /// </para>
        /// <para>
        /// Only the five columns the dropdown uses are read now, and the text is built in
        /// memory afterwards. The ward number is nullable because the ward is: reading
        /// <c>p.Ward.Number</c> through a null ward gave null rather than throwing, so a plot
        /// with no ward captured read "&lt;&lt;Ward &gt;&gt;". The filter also now excludes
        /// deactivated plots, which the old one did not.
        /// </para>
        /// </remarks>
        public async Task<IEnumerable<SelectViewModel>> GetPlotsForSelectAsync(
            CancellationToken cancellationToken = default)
        {
            try
            {
                var plots = await _context.Plot.GetAllByAsync<Plot, PlotSelectProjection>(
                    filter: p => p.IsActive && p.Status == ePlotStatus.Vacant,
                    selector: p => new PlotSelectProjection
                    {
                        Id = p.Id,
                        PlotNumber = p.PlotNumber,
                        Status = p.Status,
                        VillageName = p.Village.Name,
                        WardNumber = p.Ward != null ? (int?)p.Ward.Number : null,
                    },
                    sort: q => q.OrderBy(p => p.Village.Name).ThenBy(p => p.PlotNumber),
                    cancellationToken: cancellationToken);

                if (plots == null || plots.Count == 0)
                {
                    return Enumerable.Empty<SelectViewModel>();
                }

                return plots
                    .Select(p => new SelectViewModel
                    {
                        Id = p.Id,
                        DisplayText = p.WardNumber.HasValue
                            ? $"{p.PlotNumber} - {p.VillageName}, ward {p.WardNumber} ({p.Status})"
                            : $"{p.PlotNumber} - {p.VillageName} ({p.Status})",
                    })
                    .ToList();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to retrieve plots for selection.");
                return Enumerable.Empty<SelectViewModel>();
            }
        }

        #region Helpers

        /// <summary>
        /// Checks everything a plot has to satisfy before it is written.
        /// </summary>
        /// <param name="model">The posted plot.</param>
        /// <param name="village">The village it belongs to, already loaded, or null.</param>
        /// <param name="isUpdate">True when the row already exists.</param>
        /// <returns>A successful response, or the first reason the plot was rejected.</returns>
        private async Task<ValidationResponse> ValidateAsync(
            PlotViewModel model,
            Village village,
            bool isUpdate)
        {
            if (model.VillageId == Guid.Empty)
            {
                return new ValidationResponse("A village is required.");
            }

            if (village == null)
            {
                return new ValidationResponse("That village could not be found.");
            }

            if (!village.IsActive)
            {
                return new ValidationResponse(
                    $"{village.Name} is deactivated and cannot take new plots.");
            }

            // Size used to be checked as `model.Size <= 0`, which is false for null — so a plot
            // with no size at all passed, and nothing capped it.
            if (model.Size.HasValue && model.Size.Value <= 0)
            {
                return new ValidationResponse("A plot size must be greater than zero.");
            }

            if (model.Size.HasValue && model.Size.Value > 10000000)
            {
                return new ValidationResponse(
                    "That plot size looks wrong: it is larger than 1 000 hectares.");
            }

            if (!Enum.IsDefined(typeof(ePlotType), model.Type))
            {
                return new ValidationResponse("Select a valid plot type.");
            }

            if (model.WardId.HasValue && model.WardId.Value != Guid.Empty)
            {
                var wardExists = await _context.Ward
                    .DoesEntityExistAsync<Ward>(w => w.Id == model.WardId.Value);

                if (!wardExists)
                {
                    return new ValidationResponse("That ward could not be found.");
                }
            }

            if (isUpdate && !string.IsNullOrWhiteSpace(model.PlotNumber))
            {
                var taken = await PlotNumberTakenAsync(
                    model.VillageId,
                    model.PlotNumber.Trim(),
                    excluding: model.Id);

                if (taken)
                {
                    return new ValidationResponse(
                        $"{village.Name} already has a plot {model.PlotNumber.Trim()}.");
                }
            }

            return new ValidationResponse();
        }

        /// <summary>
        /// Whether a plot number is already in use in a village.
        /// </summary>
        private Task<bool> PlotNumberTakenAsync(Guid villageId, string plotNumber, Guid? excluding)
        {
            return excluding.HasValue
                ? _context.Plot.DoesEntityExistAsync<Plot>(
                    p => p.VillageId == villageId
                        && p.PlotNumber == plotNumber
                        && p.Id != excluding.Value)
                : _context.Plot.DoesEntityExistAsync<Plot>(
                    p => p.VillageId == villageId && p.PlotNumber == plotNumber);
        }

        /// <summary>
        /// Derives a plot number for a village: its code, or the first three letters of its
        /// name, and the next sequence.
        /// </summary>
        /// <remarks>
        /// Readable and stable, unlike the random number this replaces — a clerk can tell which
        /// village a plot belongs to from the number, and two plots created in the same second
        /// no longer collide. The sequence counts existing plots, so it does not reuse a number
        /// after a plot is deactivated; the caller checks it is free either way.
        /// </remarks>
        private async Task<string> DerivePlotNumberAsync(Village village)
        {
            var prefix = !string.IsNullOrWhiteSpace(village.Code)
                ? village.Code.Trim().ToUpperInvariant()
                : new string((village.Name ?? "PLT")
                    .Where(char.IsLetter)
                    .Take(3)
                    .ToArray())
                    .ToUpperInvariant();

            if (string.IsNullOrWhiteSpace(prefix))
            {
                prefix = "PLT";
            }

            var existing = await _context.Plot.CountAsync<Plot>(p => p.VillageId == village.Id);

            // Walks forward until a free number is found, so a gap left by an earlier failure
            // or a hand-entered number does not block registration.
            for (var sequence = existing + 1; sequence <= existing + 1000; sequence++)
            {
                var candidate = $"{prefix}-{sequence:D4}";

                if (!await PlotNumberTakenAsync(village.Id, candidate, excluding: null))
                {
                    return candidate;
                }
            }

            // Falls back to something unique rather than failing outright.
            return $"{prefix}-{Guid.NewGuid():N}".Substring(0, 40);
        }

        /// <summary>
        /// Gets the signed-in user for the audit columns, or the system actor.
        /// </summary>
        private string GetActor()
        {
            var name = _currentUser.Principal?.Identity?.Name;
            return string.IsNullOrWhiteSpace(name) ? SystemActor : name;
        }

        /// <summary>
        /// The columns the selection dropdown needs, so the whole plot is not materialised.
        /// </summary>
        private sealed class PlotSelectProjection
        {
            public Guid Id { get; set; }

            public string PlotNumber { get; set; }

            public ePlotStatus Status { get; set; }

            public string VillageName { get; set; }

            public int? WardNumber { get; set; }
        }

        #endregion
    }
}
