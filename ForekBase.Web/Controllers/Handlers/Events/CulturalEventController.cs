// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Created By:      IF Oliphant (on IFOliphantPC)
// Created Date:    16/07/2025 16:18 PM
// Purpose:         Defines the CulturalEventController 

#region Usings
using ForekBase.Application.Service.Burial;
using ForekBase.Application.Service.Community;
using ForekBase.Application.Service;
using Microsoft.AspNetCore.Mvc;
using ForekBase.Application.Service.Events;
using ForekBase.Application.Service.TraditionalLeaders;
using ForekBase.Domain.Entities.ViewModels.Events;
using ForekBase.Domain.Entities.ViewModels;
using Microsoft.AspNetCore.Mvc.Rendering;
using ForekBase.Web.ViewModels;
using System.Threading;
using ForekBase.Application.Service.Municipal;
using ForekBase.Application.Service.TradCouncil;
#endregion

namespace ForekBase.Web.Controllers.Handlers.Events
{
    /// <summary>
    /// Controller for managing service cultural-events operations.
    /// </summary>
    public class CulturalEventController : Controller
    {
        #region Fields

        private readonly ICulturalEventService _culturalEventService;
        private readonly ILogger<CulturalEventController> _logger;
        private readonly IHeadsmenService _headsmenService;
        private readonly IWardService _wardService;
        private readonly IMunicipalityService _municipalityService;
        private readonly IVillageService _villageService;
        private readonly ITraditionalCouncilService _traditionalCouncilService;

        #endregion

        /// <summary>
        /// Initializes a new instance of the CemeteryController class.
        /// </summary>
        /// <param name="logger">The logger for recording controller events and errors.</param>
        /// <param name="headsmenService">The headsmen operations service.</param>
        /// <param name="wardService">The ward operations service.</param>
        /// <param name="villageService">The village operations service.</param>
        /// <param name="municipalityService">The municipality operations service.</param>
        /// <param name="traditionalCouncilService">The traditional Council Service operations service.</param>
        public CulturalEventController(ICulturalEventService culturalEventService, IHeadsmenService headsmenService,  ILogger<CulturalEventController> logger, IWardService wardService, IMunicipalityService municipalityService, IVillageService villageService, ITraditionalCouncilService traditionalCouncilService)
        {
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
            _culturalEventService = culturalEventService ?? throw new ArgumentException(nameof(culturalEventService));
            _headsmenService = headsmenService ?? throw new ArgumentException(nameof(headsmenService));
            _wardService = wardService ?? throw new ArgumentException(nameof(wardService));
            _municipalityService = municipalityService ?? throw new ArgumentException(nameof(municipalityService));
            _villageService = villageService ?? throw new ArgumentException(nameof(villageService));
            _traditionalCouncilService = traditionalCouncilService ?? throw new ArgumentException(nameof(traditionalCouncilService));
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
                    Headsmen = await GetSelectListAsync(_headsmenService.GetHeadsmanForSelectAsync(cancellationToken)),
                    Wards = await GetSelectListAsync(_wardService.GetWardsForSelectAsync(cancellationToken)),
                    Municipalities = await GetSelectListAsync(_municipalityService.GetMunicipalitiesForSelectAsync(cancellationToken)),
                    Village = await GetSelectListAsync(_villageService.GetVillagesForSelectAsync(cancellationToken)),
                    TraditionalCouncil = await GetSelectListAsync(_traditionalCouncilService.GetTraditionalCouncilsForSelectAsync(cancellationToken)),  
                };

                return View(model);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "An error occurred while preparing Manage view data.");
                return View("Error");
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddCulturalEvent(CulturalEventViewModel culturalEventViewModel)
        {
            return View(culturalEventViewModel);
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
