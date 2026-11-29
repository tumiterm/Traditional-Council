// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Created By:      IF Oliphant (on IFOliphantPC)
// Created Date:    16/06/2025 13:44 PM
// Purpose:         Defines the BurialSiteController

#region Usings
using ForekBase.Application.Service.Burial;
using ForekBase.Domain.Entities.ViewModels;
using Microsoft.AspNetCore.Mvc;
#endregion

namespace ForekBase.Web.Controllers.Handlers.CemeteryHandler
{
    /// <summary>
    /// Controller for managing burial plots.
    /// </summary>
    public class BurialSiteController : Controller
    {
        #region Fields

        /// <summary>
        /// Logger for capturing controller-specific log entries.
        /// </summary>
        private readonly ILogger<BurialSiteController> _logger;

        /// <summary>
        /// Service for performing burial-plot business logic.
        /// </summary>
        private readonly IBurialSiteService _burialSiteService;

        #endregion

        /// <summary>
        /// Initializes a new instance of the <see cref="BurialSiteController"/> class.
        /// </summary>
        /// <param name="burialSiteService">The service for managing burial-plot data.</param>
        /// <param name="logger">The logger for recording controller events and errors.</param>
        public BurialSiteController(
            IBurialSiteService burialSiteService,
            ILogger<BurialSiteController> logger)
        {
            _burialSiteService = burialSiteService ?? throw new ArgumentNullException(nameof(burialSiteService));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        }

        /// <summary>
        /// Handles the HTTP POST request to add a new burial plot.
        /// </summary>
        /// <param name="burialSiteViewModel">The view model containing the plot details.</param>
        /// <returns>A redirect to the burial configuration screen, with the outcome.</returns>
        /// <remarks>
        /// The action never checked <c>ModelState</c>, and its catch returned
        /// <c>View(burialSiteViewModel)</c> — <c>Views/BurialSite/AddBurialSite.cshtml</c>, which
        /// does not exist, so an unexpected failure threw a second time on the way out.
        /// </remarks>
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddBurialSite(BurialSiteViewModel burialSiteViewModel)
        {
            if (burialSiteViewModel == null)
            {
                return BadRequest();
            }

            if (!ModelState.IsValid)
            {
                TempData["error"] = FirstModelStateError() ?? "Please correct the highlighted fields.";
                return RedirectToAction("ConfigureVillageBurials", "Cemetery");
            }

            try
            {
                var response = await _burialSiteService.AddBurialSiteAsync(burialSiteViewModel);

                if (response.IsError)
                {
                    _logger.LogWarning(
                        "Refused burial plot {PlotNumber} in cemetery {CemeteryId}: {Reason}",
                        burialSiteViewModel.PlotNumber,
                        burialSiteViewModel.CemeteryId,
                        response.ErrorDescription);

                    TempData["error"] = response.ErrorDescription;
                }
                else
                {
                    TempData["success"] = $"Plot {burialSiteViewModel.PlotNumber} successfully registered.";
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "An unexpected error occurred while adding a burial plot.");
                TempData["error"] = "An unexpected error occurred. Please try again.";
            }

            return RedirectToAction("ConfigureVillageBurials", "Cemetery");
        }

        /// <summary>
        /// Handles the HTTP GET request to retrieve all burial plots.
        /// </summary>
        /// <returns>A view displaying a list of all burial plots.</returns>
        [HttpGet]
        public async Task<IActionResult> GetAllBurialSites()
        {
            try
            {
                var sites = await _burialSiteService.GetAllBurialSitesAsync();

                return View(sites);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to retrieve the burial plots.");
                TempData["error"] = "An unexpected error occurred while retrieving burial plots.";

                return View(Enumerable.Empty<BurialSiteViewModel>());
            }
        }

        /// <summary>
        /// Handles the HTTP GET request to retrieve a specific burial plot by ID.
        /// </summary>
        /// <param name="id">The unique identifier of the burial plot.</param>
        /// <returns>
        /// The plot list filtered to that one plot, or NotFound when there is no such plot.
        /// </returns>
        /// <remarks>
        /// This returned <c>View(site)</c>, looking for
        /// <c>Views/BurialSite/GetBurialSiteById.cshtml</c>, and its catch returned a bare
        /// <c>View()</c> for the same missing view — so both paths threw. It reuses the plot
        /// list view now, filtered to the one plot.
        /// </remarks>
        [HttpGet]
        public async Task<IActionResult> GetBurialSiteById(Guid id)
        {
            try
            {
                var site = await _burialSiteService.GetBurialSiteByIdAsync(id);

                if (site == null)
                {
                    _logger.LogWarning("Burial plot {Id} not found.", id);
                    return NotFound();
                }

                return View(nameof(GetAllBurialSites), new[] { site });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to retrieve burial plot {Id}.", id);
                TempData["error"] = "An unexpected error occurred while retrieving the burial plot.";

                return RedirectToAction(nameof(GetAllBurialSites));
            }
        }

        /// <summary>
        /// Handles the HTTP POST request to deactivate a burial plot.
        /// </summary>
        /// <param name="id">The unique identifier of the plot to deactivate.</param>
        /// <returns>A redirect back to the plot list.</returns>
        /// <remarks>
        /// <c>DeleteBurialSiteAsync</c> had no action reaching it, so a plot created in error
        /// could never be taken off the list. A plot holding a burial is refused by the service.
        /// </remarks>
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeactivateBurialSite(Guid id)
        {
            try
            {
                var response = await _burialSiteService.DeleteBurialSiteAsync(
                    new BurialSiteViewModel { Id = id });

                if (response.IsError)
                {
                    TempData["error"] = response.ErrorDescription;
                }
                else
                {
                    TempData["success"] = "Burial plot deactivated.";
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "An unexpected error occurred while deactivating burial plot {Id}.", id);
                TempData["error"] = "An unexpected error occurred. Please try again.";
            }

            return RedirectToAction(nameof(GetAllBurialSites));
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
    }
}
