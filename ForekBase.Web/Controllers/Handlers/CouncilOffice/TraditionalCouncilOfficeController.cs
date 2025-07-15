// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Created By:      IF Oliphant (on IFOliphantPC)
// Created Date:    13/04/2025 13:32 PM
// Purpose:         Defines the TraditionalCouncilOfficeController Class

#region Usings
using Azure;
using ForekBase.Application.Common.Interfaces;
using ForekBase.Application.Service;
using ForekBase.Domain.Entities.ViewModels.Council;
using ForekBase.Domain.Entities.ViewModels.TradCouncil;
using ForekBase.Web.Controllers.Handlers.VillageHandlers;
using Microsoft.AspNetCore.Mvc;
#endregion

namespace ForekBase.Web.Controllers.Handlers.CouncilOffice
{
    /// <summary>
    /// Controller responsible for managing TraditionalCouncilOffice-related operations such as creating,
    /// updating, retrieving, and viewing TraditionalCouncilOffice information.
    /// </summary>
    public class TraditionalCouncilOfficeController : Controller
    {
        #region Fields

        /// <summary>
        /// Provides access to the unit of work for data operations.
        /// </summary>
        public readonly IUnitOfWork _unitOfWork;

        /// <summary>
        /// Provides access to the current HTTP context.
        /// </summary>
        private readonly IHttpContextAccessor _contextAccessor;

        /// <summary>
        /// Logger for capturing controller-specific log entries.
        /// </summary
        private readonly ILogger<TraditionalCouncilOfficeController> _logger;

        /// <summary>
        /// Service for performing Traditional Council Office-related business logic.
        /// </summary>
        private readonly ITraditionalCouncilOfficeService _officeService;

        #endregion


        /// <summary>
        /// Initializes a new instance of the <see cref="VillageController"/> class.
        /// </summary>
        /// <param name="unitOfWork">The unit of work instance.</param>
        /// <param name="contextAccessor">Provides access to the HTTP context.</param>
        /// <param name="logger">Logger instance for logging information.</param>
        public TraditionalCouncilOfficeController(IUnitOfWork unitOfWork, IHttpContextAccessor contextAccessor, ILogger<TraditionalCouncilOfficeController> logger, ITraditionalCouncilOfficeService officeService)
        {
            _unitOfWork = unitOfWork;
            _contextAccessor = contextAccessor;
            _logger = logger;
            _officeService = officeService;
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RegisterTraditionalOffice(TraditionalCouncilOfficeViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            #region Id's
            model.AddressId = Guid.NewGuid();
            model.ContactId = Guid.NewGuid();
            model.Id = Guid.NewGuid();
            #endregion

            var response = await _officeService.CreateOffice(model);

            if (response.IsError)
            {
                TempData["error"] = response.Message;
                ModelState.AddModelError(string.Empty, response.ErrorDescription ?? "An error occurred while creating the Office.");
                return View(model);
            }

            TempData["success"] = "Office Registration successful!";
            return RedirectToAction("InitialSetup", "Configurations");
        }

        [HttpGet]
        public async Task<IActionResult> GetTraditionalOffices()
        {
            try
            {
                var officeList = await _officeService.GetOffices();

                if (officeList == null || !officeList.Any())
                {
                    _logger.LogWarning("No offices found.");
                    TempData["error"] = "No officeList available.";
                    return View(new List<TraditionalCouncilOfficeViewModel>());
                }

                return View(officeList);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to retrieve traditional office list.");
                TempData["Error"] = "An error occurred while loading traditional offices.";
                return View(new List<TraditionalCouncilOfficeViewModel>());
            }

        }
    }

}
