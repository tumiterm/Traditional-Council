// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Created By:      IF Oliphant (on IFOliphantPC)
// Created Date:    16/06/2025 13:44 PM
// Purpose:         Defines the BurialSiteController 

#region Usings
using ForekBase.Application.Common.GuardClauses;
using ForekBase.Application.Service.Burial;
using ForekBase.Domain.Entities.ViewModels;
using Microsoft.AspNetCore.Mvc;
#endregion

namespace ForekBase.Web.Controllers.Handlers.CemeteryHandler
{
    /// <summary>
    /// Controller for managing burial-site operations.
    /// </summary>
    public class BurialSiteController : Controller
    {
        #region Fields

        /// <summary>
        /// Logger for capturing controller-specific log entries.
        /// </summary
        private readonly ILogger<BurialSiteController> _logger;

        /// <summary>
        /// Service for performing service burial-site business logic.
        /// </summary>
        private readonly IBurialSiteService _burialSiteService;

        #endregion

        /// <summary>
        /// Initializes a new instance of the burial-site class.
        /// </summary>
        /// <param name="burialSiteService">The service for managing service burial-site data.</param>
        /// <param name="logger">The logger for recording controller events and errors.</param>
        public BurialSiteController(IBurialSiteService burialSiteService, ILogger<BurialSiteController> logger)
        {
            _burialSiteService = burialSiteService ?? throw new ArgumentNullException(nameof(burialSiteService));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        }

        /// <summary>
        /// Handles the HTTP POST request to add a new burial-site.
        /// </summary>
        /// <param name="burialSiteViewModel">The view model containing the burial-site.</param>
        /// <returns>A redirect to the list view on success, or the same view with errors on failure.</returns>
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddBurialSite(BurialSiteViewModel burialSiteViewModel)
        {
            Guard.AgainstNull(burialSiteViewModel, nameof(burialSiteViewModel));

            try
            {
                var response = await _burialSiteService.AddBurialSiteAsync(burialSiteViewModel);
                if (response.IsError)
                {
                    _logger.LogError("Failed to add burial-site: {ErrorMessage}", response.Message);
                    TempData["error"] = response.ErrorDescription;
                    return RedirectToAction("ConfigureVillageBurials", "Cemetery");
                }

                TempData["success"] = "Burial-site Successfully Registered.";
                return RedirectToAction("ConfigureVillageBurials","Cemetery");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "An unexpected error occurred while adding a burial-site.");
                TempData["error"] = "An unexpected error occurred. Please try again.";
                return View(burialSiteViewModel);
            }
        }

        /// <summary>
        /// Handles the HTTP GET request to retrieve all burial-sites.
        /// </summary>
        /// <returns>A view displaying a list of all burial-sites.</returns>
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
                _logger.LogError(ex, "Failed to retrieve all service burial-sites.");
                TempData["error"] = "An unexpected error occurred while retrieving burial-sites.";
                return View(Enumerable.Empty<BurialSiteViewModel>());
            }
        }

        /// <summary>
        /// Handles the HTTP GET request to retrieve a specific burial-site by ID.
        /// </summary>
        /// <param name="id">The unique identifier of the burial-site.</param>
        /// <returns>A view with the service provider details, or NotFound if the pburial-site does not exist.</returns>
        [HttpGet]
        public async Task<IActionResult> GetBurialSiteById(Guid id)
        {
            try
            {
                var site = await _burialSiteService.GetBurialSiteByIdAsync(id);

                Guard.AgainstNull(site, nameof(site));

                return View(site);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to retrieve burial-site with ID {Id}.", id);
                TempData["error"] = "An unexpected error occurred while retrieving the burial-site.";
                return View();
            }
        }
       
    }
}
