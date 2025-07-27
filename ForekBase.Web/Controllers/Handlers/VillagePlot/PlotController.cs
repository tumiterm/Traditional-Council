// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Created By:      IF Oliphant (on IFOliphantPC)
// Created Date:    23/07/2025 19:32 PM
// Purpose:         Defines the PlotController. 


#region Usings
using ForekBase.Application.Service.Municipal;
using ForekBase.Application.Service;
using ForekBase.Web.ViewModels;
using Microsoft.AspNetCore.Mvc;
using ForekBase.Web.Controllers.Handlers.Events;
using ForekBase.Domain.Entities.ViewModels;
using Microsoft.AspNetCore.Mvc.Rendering;
using ForekBase.Domain.Entities.ViewModels.Events;
using ForekBase.Application.Service.VillagePlot;
using ForekBase.Application.Service.Community;
using ForekBase.Domain.Entities;
using AutoMapper;
#endregion

namespace ForekBase.Web.Controllers.Handlers.VillagePlot
{
    /// <summary>
    /// Controller for managing village plot operations.
    /// </summary>
    public class PlotController : Controller
    {
        #region Usings
        private readonly IWardService _wardService;
        private readonly IMunicipalityService _municipalityService;
        private readonly IVillageService _villageService;
        private readonly IPlotService _plotService;
        private readonly ILogger<CulturalEventController> _logger;
        private readonly IPlotOccupantService _plotOccupantService;
        private readonly ICommunityMembersService _communityMembersService;
        private readonly IMapper _mapper;
        #endregion

        /// <summary>
        /// Initializes a new instance of the PlotController.
        /// </summary>
        /// <param name="logger">The logger for recording controller events and errors.</param>
        /// <param name="wardService">The ward operations service.</param>
        /// <param name="villageService">The village operations service.</param>
        /// <param name="municipalityService">The municipality operations service.</param>
        public PlotController(IWardService wardService, IMunicipalityService municipalityService, IVillageService villageService, ILogger<CulturalEventController> logger, IPlotService plotService, IPlotOccupantService plotOccupantService, ICommunityMembersService communityMembersService,IMapper mapper)
        {
            _wardService = wardService ?? throw new ArgumentException(nameof(wardService));
            _municipalityService = municipalityService ?? throw new ArgumentException(nameof(municipalityService));
            _villageService = villageService ?? throw new ArgumentException(nameof(villageService));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
            _plotService = plotService ?? throw new ArgumentNullException(nameof(plotService));
            _plotOccupantService = plotOccupantService ?? throw new ArgumentNullException(nameof(plotOccupantService));
            _communityMembersService = communityMembersService ?? throw new ArgumentNullException(nameof(communityMembersService));
            _mapper = mapper ?? throw new ArgumentNullException(nameof(mapper));
        }

        /// <summary>
        /// Loads dropdown data for the Manage view.
        /// </summary>
        public async Task<IActionResult> Manage(CancellationToken cancellationToken)
        {
            try
            {
                var model = new ManageSelectViewModel
                {
                    Wards = await GetSelectListAsync(_wardService.GetWardsForSelectAsync(cancellationToken)),
                    Municipalities = await GetSelectListAsync(_municipalityService.GetMunicipalitiesForSelectAsync(cancellationToken)),
                    Village = await GetSelectListAsync(_villageService.GetVillagesForSelectAsync(cancellationToken)),
                    Plot = await GetSelectListAsync(_plotService.GetPlotsForSelectAsync(cancellationToken)),
                    CommunityMembers = await GetSelectListAsync(_communityMembersService.GetCommunityMembersForSelectAsync(cancellationToken)),
                };

                return View(model);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "An error occurred while preparing Manage view data.");
                return View("Error");
            }
        }

        /// <summary>
        /// Handles the HTTP POST request to add a new plot.
        /// </summary>
        /// <param name="model">The view model containing the plot details.</param>
        /// <returns>A redirect to the list view on success, or the same view with errors on failure.</returns>
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddPlotPerWard(PlotViewModel model)
        {
            try
            {
                var response = await _plotService.AddPlotAsync(model);

                if (response.IsError)
                {
                    _logger.LogError("Failed to add plot: {ErrorMessage}", response.ErrorDescription);
                    TempData["error"] = response.ErrorDescription;
                    return RedirectToAction(nameof(Manage));
                }

                TempData["success"] = "Plot succesfully added";
                return RedirectToAction(nameof(Manage));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "An unexpected error occurred while processing plot.");
                TempData["error"] = "An unexpected error occurred. Please try again.";
                return RedirectToAction(nameof(Manage));
            }
        }

        /// <summary>
        /// Handles the HTTP POST request to add a new plot occupant.
        /// </summary>
        /// <param name="model">The view model containing the plot occupant details.</param>
        /// <returns>A redirect to the list view on success, or the same view with errors on failure.</returns>
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AssignPlotToMember(PlotOccupantAuditTrailViewModel model)
        {
            try
            {
                var response = await _plotOccupantService.AddPlotOccupantAsync(model.PlotOccupantViewModel);

                if (response.IsError)
                {
                    _logger.LogError("Failed to add plot occupant: {ErrorMessage}", response.ErrorDescription);
                    TempData["error"] = response.ErrorDescription;
                    return RedirectToAction(nameof(Manage));
                }

                TempData["success"] = "Plot Occupant succesfully added";
                return RedirectToAction(nameof(Manage));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "An unexpected error occurred while processing plot occupant.");
                TempData["error"] = "An unexpected error occurred. Please try again.";
                return RedirectToAction(nameof(Manage));
            }
        }

        /// <summary>
        /// Handles the HTTP GET request to retrieve all the plots.
        /// </summary>
        /// <returns>A view displaying a list of all plots.</returns>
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
                return View(Enumerable.Empty<PlotOccupantAuditTrailViewModel>());
            }
        }

        /// <summary>
        /// Converts a list of SelectDto into a list of SelectListItems for HTML dropdown rendering.
        /// </summary>
        private async Task<IEnumerable<SelectListItem>> GetSelectListAsync(Task<IEnumerable<SelectViewModel>> selectDtoTask)
        {
            var items = await selectDtoTask;

            return items.Select(x => new SelectListItem
            {
                Value = x.Id.ToString(),
                Text = x.DisplayText
            });
        }
    }
}
