// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Created By:      IF Oliphant (on IFOliphantPC)
// Created Date:    23/07/2025 19:32 PM
// Purpose:         Defines the PlotController.

#region Usings
using ForekBase.Application.Service;
using ForekBase.Application.Service.Community;
using ForekBase.Application.Service.Municipal;
using ForekBase.Application.Service.VillagePlot;
using ForekBase.Domain.Entities.ViewModels;
using ForekBase.Web.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
#endregion

namespace ForekBase.Web.Controllers.Handlers.VillagePlot
{
    /// <summary>
    /// Controller for managing village plot operations.
    /// </summary>
    /// <remarks>
    /// There were two classes called <c>PlotController</c>: this one and a thirteen-line stub in
    /// a <c>PlotHandler</c> folder whose single action rendered a static
    /// <c>PlotRegistration</c> view. MVC names a controller by its class, so both answered to
    /// <c>/Plot</c> — two controllers on one route, with a second registration screen nothing
    /// linked to. The stub and its view are gone.
    /// </remarks>
    public class PlotController : Controller
    {
        #region Fields

        private readonly IWardService _wardService;
        private readonly IMunicipalityService _municipalityService;
        private readonly IVillageService _villageService;
        private readonly IPlotService _plotService;

        /// <summary>
        /// Logger for capturing controller-specific log entries. It was typed
        /// <c>ILogger&lt;CulturalEventController&gt;</c>, so every line this controller logged
        /// was filed under the cultural events category.
        /// </summary>
        private readonly ILogger<PlotController> _logger;

        private readonly IPlotOccupantService _plotOccupantService;
        private readonly ICommunityMembersService _communityMembersService;

        #endregion

        /// <summary>
        /// Initializes a new instance of the <see cref="PlotController"/> class.
        /// </summary>
        /// <param name="wardService">The ward operations service.</param>
        /// <param name="municipalityService">The municipality operations service.</param>
        /// <param name="villageService">The village operations service.</param>
        /// <param name="logger">The logger for recording controller events and errors.</param>
        /// <param name="plotService">The plot operations service.</param>
        /// <param name="plotOccupantService">The plot occupant operations service.</param>
        /// <param name="communityMembersService">The community members service.</param>
        public PlotController(
            IWardService wardService,
            IMunicipalityService municipalityService,
            IVillageService villageService,
            ILogger<PlotController> logger,
            IPlotService plotService,
            IPlotOccupantService plotOccupantService,
            ICommunityMembersService communityMembersService)
        {
            // These three threw ArgumentException, which says nothing about what was wrong.
            _wardService = wardService ?? throw new ArgumentNullException(nameof(wardService));
            _municipalityService = municipalityService ?? throw new ArgumentNullException(nameof(municipalityService));
            _villageService = villageService ?? throw new ArgumentNullException(nameof(villageService));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
            _plotService = plotService ?? throw new ArgumentNullException(nameof(plotService));
            _plotOccupantService = plotOccupantService ?? throw new ArgumentNullException(nameof(plotOccupantService));
            _communityMembersService = communityMembersService ?? throw new ArgumentNullException(nameof(communityMembersService));
        }

        /// <summary>
        /// Shows the plot management screen with its dropdowns populated.
        /// </summary>
        /// <param name="cancellationToken">A token to observe while querying.</param>
        /// <returns>The management view.</returns>
        /// <remarks>
        /// The failure path returned <c>View("Error")</c>, which renders the shared error view
        /// with a plot model it cannot read. It redirects to the plot list instead, with the
        /// reason in TempData.
        /// </remarks>
        [HttpGet]
        public async Task<IActionResult> Manage(CancellationToken cancellationToken)
        {
            try
            {
                return View(await BuildManageModelAsync(cancellationToken));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "An error occurred while preparing the plot management screen.");
                TempData["error"] = "An unexpected error occurred while opening plot management.";

                return RedirectToAction(nameof(GetAllPlots));
            }
        }

        /// <summary>
        /// Handles the HTTP POST request to add a new plot.
        /// </summary>
        /// <param name="model">The view model containing the plot details.</param>
        /// <param name="cancellationToken">A token to observe while querying.</param>
        /// <returns>
        /// The plot list on success, or the management screen carrying the reason it was refused.
        /// </returns>
        /// <remarks>
        /// <c>ModelState</c> was never checked, so the annotations on the view model were only
        /// ever enforced in the browser and a direct post bypassed them.
        /// </remarks>
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddPlotPerWard(PlotViewModel model, CancellationToken cancellationToken)
        {
            if (model == null)
            {
                return BadRequest();
            }

            if (!ModelState.IsValid)
            {
                TempData["error"] = FirstModelStateError() ?? "Please correct the highlighted fields.";
                return RedirectToAction(nameof(Manage));
            }

            try
            {
                var response = await _plotService.AddPlotAsync(model);

                if (response.IsError)
                {
                    _logger.LogWarning(
                        "Refused plot {PlotNumber} in village {VillageId}: {Reason}",
                        model.PlotNumber,
                        model.VillageId,
                        response.ErrorDescription);

                    TempData["error"] = response.ErrorDescription;
                    return RedirectToAction(nameof(Manage));
                }

                TempData["success"] = "Plot successfully added.";
                return RedirectToAction(nameof(GetAllPlots));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "An unexpected error occurred while adding a plot.");
                TempData["error"] = "An unexpected error occurred. Please try again.";

                return RedirectToAction(nameof(Manage));
            }
        }

        /// <summary>
        /// Handles the HTTP POST request to record a member as occupying a plot.
        /// </summary>
        /// <param name="model">The view model containing the occupant details.</param>
        /// <returns>
        /// The plot list on success, or the management screen carrying the reason it was refused.
        /// </returns>
        /// <remarks>
        /// This used to take a <c>PlotOccupantAuditTrailViewModel</c> — a wrapper holding four
        /// nested view models, of which only one was read — and dereference
        /// <c>model.PlotOccupantViewModel</c> without checking it, so a post that omitted the
        /// prefix threw a <see cref="NullReferenceException"/>. It also meant a crafted post
        /// could reach the plot, history and transaction models through the same wrapper. It
        /// takes the occupant alone now, and the wrapper is gone.
        /// </remarks>
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AssignPlotToMember(PlotOccupantViewModel model)
        {
            if (model == null)
            {
                return BadRequest();
            }

            if (!ModelState.IsValid)
            {
                TempData["error"] = FirstModelStateError() ?? "Please correct the highlighted fields.";
                return RedirectToAction(nameof(Manage));
            }

            try
            {
                var response = await _plotOccupantService.AddPlotOccupantAsync(model);

                if (response.IsError)
                {
                    _logger.LogWarning(
                        "Refused occupant {CommunityMemberId} on plot {PlotId}: {Reason}",
                        model.CommunityMemberId,
                        model.PlotId,
                        response.ErrorDescription);

                    TempData["error"] = response.ErrorDescription;
                    return RedirectToAction(nameof(Manage));
                }

                TempData["success"] = "Plot occupant successfully added.";
                return RedirectToAction(nameof(GetAllOccupants));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "An unexpected error occurred while recording a plot occupant.");
                TempData["error"] = "An unexpected error occurred. Please try again.";

                return RedirectToAction(nameof(Manage));
            }
        }

        /// <summary>
        /// Handles the HTTP GET request to retrieve all the plots.
        /// </summary>
        /// <returns>A view displaying a list of all plots.</returns>
        /// <remarks>
        /// The failure path returned <c>View(Enumerable.Empty&lt;PlotOccupantAuditTrailViewModel&gt;())</c>
        /// while the view is typed to <c>IEnumerable&lt;PlotViewModel&gt;</c>, so an error on
        /// this action threw a second time on the way out, on the model type.
        /// </remarks>
        [HttpGet]
        public async Task<IActionResult> GetAllPlots()
        {
            try
            {
                var plots = await _plotService.GetAllPlotsAsync();

                return View(plots);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to retrieve all plots.");
                TempData["error"] = "An unexpected error occurred while retrieving plots.";

                return View(Enumerable.Empty<PlotViewModel>());
            }
        }

        /// <summary>
        /// Handles the HTTP GET request to retrieve the plot occupants.
        /// </summary>
        /// <returns>A view listing who occupies which plot.</returns>
        /// <remarks>
        /// Nothing reached <c>GetAllPlotOccupantsAsync</c>: an occupant could be recorded and
        /// never seen again.
        /// </remarks>
        [HttpGet]
        public async Task<IActionResult> GetAllOccupants()
        {
            try
            {
                var occupants = await _plotOccupantService.GetAllPlotOccupantsAsync();

                return View(occupants);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to retrieve the plot occupants.");
                TempData["error"] = "An unexpected error occurred while retrieving plot occupants.";

                return View(Enumerable.Empty<PlotOccupantViewModel>());
            }
        }

        /// <summary>
        /// Handles the HTTP POST request to end an occupancy.
        /// </summary>
        /// <param name="id">The occupant record identifier.</param>
        /// <returns>A redirect back to the occupant list.</returns>
        /// <remarks>
        /// Ending a primary occupancy releases the plot, so it is a POST with a token rather
        /// than a link. <c>DeletePlotOccupantAsync</c> had no action reaching it.
        /// </remarks>
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EndOccupancy(Guid id)
        {
            try
            {
                var response = await _plotOccupantService.DeletePlotOccupantAsync(
                    new PlotOccupantViewModel { Id = id });

                if (response.IsError)
                {
                    TempData["error"] = response.ErrorDescription;
                }
                else
                {
                    TempData["success"] = "Occupancy ended.";
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "An unexpected error occurred while ending occupancy {Id}.", id);
                TempData["error"] = "An unexpected error occurred. Please try again.";
            }

            return RedirectToAction(nameof(GetAllOccupants));
        }

        /// <summary>
        /// Handles the HTTP POST request to deactivate a plot.
        /// </summary>
        /// <param name="id">The plot identifier.</param>
        /// <returns>A redirect back to the plot list.</returns>
        /// <remarks>
        /// <c>DeletePlotAsync</c> had no action reaching it either, so a plot captured in error
        /// could never be taken off the list. A plot with occupants is refused by the service.
        /// </remarks>
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeactivatePlot(Guid id)
        {
            try
            {
                var response = await _plotService.DeletePlotAsync(new PlotViewModel { Id = id });

                if (response.IsError)
                {
                    TempData["error"] = response.ErrorDescription;
                }
                else
                {
                    TempData["success"] = "Plot deactivated.";
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "An unexpected error occurred while deactivating plot {Id}.", id);
                TempData["error"] = "An unexpected error occurred. Please try again.";
            }

            return RedirectToAction(nameof(GetAllPlots));
        }


        /// <summary>
        /// Shows the edit form for a plot.
        /// </summary>
        /// <param name="id">The plot identifier.</param>
        /// <param name="cancellationToken">A token to observe while querying.</param>
        /// <returns>The edit view, or NotFound when there is no such plot.</returns>
        /// <remarks>
        /// <c>UpdatePlotAsync</c> worked and had no screen reaching it, so a plot could be
        /// captured and never corrected.
        /// </remarks>
        [HttpGet]
        public async Task<IActionResult> Edit(Guid id, CancellationToken cancellationToken)
        {
            try
            {
                var plot = await _plotService.GetPlotByIdAsync(id);

                if (plot == null)
                {
                    _logger.LogWarning("Plot {Id} not found.", id);
                    return NotFound();
                }

                await PopulateEditListsAsync(cancellationToken);

                return View(plot);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to open plot {Id} for editing.", id);
                TempData["error"] = "An unexpected error occurred while opening the plot.";

                return RedirectToAction(nameof(GetAllPlots));
            }
        }

        /// <summary>
        /// Handles the HTTP POST request to update a plot.
        /// </summary>
        /// <param name="model">The updated plot.</param>
        /// <param name="cancellationToken">A token to observe while querying.</param>
        /// <returns>The plot list on success, or the edit form carrying the reason.</returns>
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(PlotViewModel model, CancellationToken cancellationToken)
        {
            if (model == null)
            {
                return BadRequest();
            }

            if (!ModelState.IsValid)
            {
                TempData["error"] = FirstModelStateError() ?? "Please correct the highlighted fields.";

                await PopulateEditListsAsync(cancellationToken);
                return View(model);
            }

            try
            {
                var response = await _plotService.UpdatePlotAsync(model);

                if (response.IsError)
                {
                    _logger.LogWarning("Refused an update to plot {Id}: {Reason}", model.Id, response.ErrorDescription);
                    TempData["error"] = response.ErrorDescription;

                    await PopulateEditListsAsync(cancellationToken);
                    return View(model);
                }

                TempData["success"] = "Plot successfully updated.";
                return RedirectToAction(nameof(GetAllPlots));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "An unexpected error occurred while updating plot {Id}.", model.Id);
                TempData["error"] = "An unexpected error occurred. Please try again.";

                await PopulateEditListsAsync(cancellationToken);
                return View(model);
            }
        }

        /// <summary>
        /// Handles the HTTP POST request to reserve a plot for a prospective applicant.
        /// </summary>
        /// <param name="id">The plot to reserve.</param>
        /// <param name="communityMemberId">The member the plot is held for.</param>
        /// <param name="reservedUntil">When the reservation lapses.</param>
        /// <returns>A redirect back to the plot list.</returns>
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ReservePlot(Guid id, Guid communityMemberId, DateTime reservedUntil)
        {
            try
            {
                var response = await _plotService.ReservePlotAsync(id, communityMemberId, reservedUntil);

                if (response.IsError)
                {
                    TempData["error"] = response.ErrorDescription;
                }
                else
                {
                    TempData["success"] = "Plot reserved.";
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "An unexpected error occurred while reserving plot {Id}.", id);
                TempData["error"] = "An unexpected error occurred. Please try again.";
            }

            return RedirectToAction(nameof(GetAllPlots));
        }

        /// <summary>
        /// Handles the HTTP POST request to release a reserved plot.
        /// </summary>
        /// <param name="id">The plot to release.</param>
        /// <returns>A redirect back to the plot list.</returns>
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ReleaseReservation(Guid id)
        {
            try
            {
                var response = await _plotService.ReleaseReservationAsync(id);

                if (response.IsError)
                {
                    TempData["error"] = response.ErrorDescription;
                }
                else
                {
                    TempData["success"] = "Reservation released. The plot is available again.";
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "An unexpected error occurred while releasing plot {Id}.", id);
                TempData["error"] = "An unexpected error occurred. Please try again.";
            }

            return RedirectToAction(nameof(GetAllPlots));
        }
        #region Helpers

        /// <summary>
        /// Builds the management screen's dropdown model.
        /// </summary>
        private async Task<ManageSelectViewModel> BuildManageModelAsync(CancellationToken cancellationToken)
        {
            return new ManageSelectViewModel
            {
                Wards = await GetSelectListAsync(_wardService.GetWardsForSelectAsync(cancellationToken)),
                Municipalities = await GetSelectListAsync(_municipalityService.GetMunicipalitiesForSelectAsync(cancellationToken)),
                Village = await GetSelectListAsync(_villageService.GetVillagesForSelectAsync(cancellationToken)),
                Plot = await GetSelectListAsync(_plotService.GetPlotsForSelectAsync(cancellationToken)),
                CommunityMembers = await GetSelectListAsync(_communityMembersService.GetCommunityMembersForSelectAsync(cancellationToken)),
            };
        }


        /// <summary>
        /// Fills the dropdowns the plot edit form needs.
        /// </summary>
        private async Task PopulateEditListsAsync(CancellationToken cancellationToken)
        {
            ViewBag.Villages = await GetSelectListAsync(_villageService.GetVillagesForSelectAsync(cancellationToken));
            ViewBag.Wards = await GetSelectListAsync(_wardService.GetWardsForSelectAsync(cancellationToken));
        }
        /// <summary>
        /// Converts a sequence of selection models into select list items.
        /// </summary>
        private static async Task<IEnumerable<SelectListItem>> GetSelectListAsync(
            Task<IEnumerable<SelectViewModel>> selectDtoTask)
        {
            var items = await selectDtoTask;

            return (items ?? Enumerable.Empty<SelectViewModel>())
                .Select(x => new SelectListItem
                {
                    Value = x.Id.ToString(),
                    Text = x.DisplayText,
                })
                .ToList();
        }

        /// <summary>
        /// Gets the first model-state error message, so the reason survives the redirect.
        /// </summary>
        private string FirstModelStateError()
        {
            return ModelState.Values
                .SelectMany(v => v.Errors)
                .Select(e => e.ErrorMessage)
                .FirstOrDefault(m => !string.IsNullOrWhiteSpace(m));
        }

        #endregion
    }
}
