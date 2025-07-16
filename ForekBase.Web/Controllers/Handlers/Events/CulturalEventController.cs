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

        #endregion

        /// <summary>
        /// Initializes a new instance of the CemeteryController class.
        /// </summary>
        /// <param name="logger">The logger for recording controller events and errors.</param>
        /// <param name="communityMembersService">The community-members service.</param>
        public CulturalEventController(ICulturalEventService culturalEventService, IHeadsmenService headsmenService,  ILogger<CulturalEventController> logger)
        {
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
            _culturalEventService = culturalEventService;
            _headsmenService = headsmenService;
        }

        public async Task<IActionResult> Manage()
        {
            return View();
        }
    }
}
