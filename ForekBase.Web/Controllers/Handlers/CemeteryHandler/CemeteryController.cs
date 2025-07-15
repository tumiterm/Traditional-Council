// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Created By:      IF Oliphant (on IFOliphantPC)
// Created Date:    15/06/2025 18:20 PM
// Purpose:         Defines the CemeteryController 

#region Usings
using ForekBase.Application.Common.GuardClauses;
using ForekBase.Application.Service;
using ForekBase.Application.Service.Burial;
using ForekBase.Application.Service.Community;
using ForekBase.Domain.Entities.Enums;
using ForekBase.Domain.Entities.ViewModels;
using ForekBase.Web.Controllers.Handlers.Vendors;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
#endregion

namespace ForekBase.Web.Controllers.Handlers.CemeteryHandler
{
    /// <summary>
    /// Controller for managing service cemetery operations.
    /// </summary>
    public class CemeteryController : Controller
    {
        #region Fields

        /// <summary>
        /// Logger for capturing controller-specific log entries.
        /// </summary
        private readonly ILogger<CemeteryController> _logger;

        /// <summary>
        /// Service for performing service provider-related business logic.
        /// </summary>
        private readonly ICemeteryService _cemeteryService;

        /// <summary>
        /// Service for performing service village-related business logic.
        /// </summary>
        private readonly IVillageService _villageService;

        /// <summary>
        /// Service for performing service Community-Members related business logic.
        /// </summary>
        private readonly ICommunityMembersService _communityMembersService;

        /// <summary>
        /// Service for performing service service-provider related business logic.
        /// </summary>
        private readonly IServiceProviderService _serviceProvider;


        /// <summary>
        /// Service for performing service burial-site related business logic.
        /// </summary>
        private readonly IBurialSiteService _burialSiteService;

        #endregion

        /// <summary>
        /// Initializes a new instance of the CemeteryController class.
        /// </summary>
        /// <param name="cemeteryService">The service for managing cemetery data.</param>
        /// <param name="logger">The logger for recording controller events and errors.</param>
        /// <param name="villageService">The village service.</param>
        /// <param name="communityMembersService">The community-members service.</param>
        public CemeteryController(ICemeteryService cemeteryService, ILogger<CemeteryController> logger, IVillageService villageService, ICommunityMembersService communityMembersService, IServiceProviderService serviceProvider, IBurialSiteService burialSiteService)
        {
            _cemeteryService = cemeteryService ?? throw new ArgumentNullException(nameof(cemeteryService));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
            _villageService = villageService ?? throw new ArgumentException(nameof(villageService));
            _communityMembersService = communityMembersService ?? throw new ArgumentException(nameof(communityMembersService));
            _serviceProvider = serviceProvider ?? throw new ArgumentException(nameof(serviceProvider));
            _burialSiteService = burialSiteService ?? throw new ArgumentException(nameof(burialSiteService));
        }

        /// <summary>
        /// Handles the HTTP GET request to display the form for adding a new cemetery.
        /// </summary>
        /// <returns>A view with a form to add a new cemetery.</returns>
        public async Task<IActionResult> ConfigureVillageBurials()
        {
            var villages = await _villageService.GetAllVillagesAsync();
            Guard.AgainstNull(villages, nameof(villages));

            var cemeteries = await _cemeteryService.GetAllCemeterysAsync();
            Guard.AgainstNull(cemeteries, nameof(cemeteries));

            var members = await _communityMembersService.GetAllCommunityMembersAsync();
            Guard.AgainstNull(members, nameof(members));

            var serviceProviders = await _serviceProvider.GetAllServiceProvidersAsync();
            Guard.AgainstNull(serviceProviders, nameof(serviceProviders));

            var burialSites = await _burialSiteService.GetAllBurialSitesAsync();
            Guard.AgainstNull(burialSites, nameof(burialSites));

            var getFuneralServiceProviders = serviceProviders.Where(sp => sp.ServiceProviderType == eServiceProviderType.Funerals);

            ViewBag.VillageId = CreateSelectList(villages,v => v.Id.ToString(), v => $"({v.Code}) - {v.Name}");
            ViewBag.CemeteryId = CreateSelectList(cemeteries, c => c.Id.ToString(), c => $"{c.Name}({c.SizeSqMeters} square-meters)");
            ViewBag.CommunityMemberId = CreateSelectList(members, cm => cm.Id.ToString(), cm => $"{cm.Title} {cm.FullName} {cm.LastName} - ({cm.IDNumber})");
            ViewBag.ServiceProvidersId = CreateSelectList(getFuneralServiceProviders, sp => sp.Id.ToString(), sp => $"({sp.RegistrationNumber}) {sp.Name} {sp.ServiceProviderType}");
            ViewBag.BurialSiteId = CreateSelectList(burialSites.OrderByDescending(bs => bs.PlotNumber), bs => bs.Id.ToString(), bs => $"({bs.PlotNumber}) | R{bs.Price} <<{bs.BurialPlotStatus}>>");

            return View();
        }

        /// <summary>
        /// Handles the HTTP POST request to add a new cemetery.
        /// </summary>
        /// <param name="cemeteryViewModel">The view model containing the cemetery details.</param>
        /// <returns>A redirect to the list view on success, or the same view with errors on failure.</returns>
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateCemetery(CemeteryViewModel cemeteryViewModel)
        {
            try
            {
                var response = await _cemeteryService.AddCemeteryAsync(cemeteryViewModel);
                if (response.IsError)
                {
                    _logger.LogError("Failed to add cemetery: {ErrorMessage}", response.Message);
                    TempData["error"] = "Error: Registration failed.";
                    return View(cemeteryViewModel);
                }

                TempData["success"] = "Cemetery Successfully Registered.";
                return RedirectToAction(nameof(cemeteryViewModel));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "An unexpected error occurred while adding a cemetery.");
                TempData["error"] = "An unexpected error occurred. Please try again.";
                return View(cemeteryViewModel);
            }
        }
        private static SelectList CreateSelectList<T>(IEnumerable<T> items, Func<T, string> valueSelector, Func<T, string> textSelector)
        {
            var selectListItems = items.Select(item => new SelectListItem
            {
                Value = valueSelector(item),
                Text = textSelector(item)
            });

            return new SelectList(selectListItems, "Value", "Text");
        }

    }
}
