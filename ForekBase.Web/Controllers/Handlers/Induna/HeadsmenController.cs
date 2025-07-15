// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Created By:      IF Oliphant (on IFOliphantPC)
// Created Date:    30/05/2025 11:26 AM
// Purpose:         Defines the HeadsmenController


using Azure;
using ForekBase.Application.Common.Interfaces;
using ForekBase.Application.Service;
using ForekBase.Application.Service.TraditionalLeaders;
using ForekBase.Domain.Entities.ViewModels.TraditionalLeaders;
using ForekBase.Web.Controllers.Handlers.VillageHandlers;
using Microsoft.AspNetCore.Mvc;

namespace ForekBase.Web.Controllers.Handlers.Induna
{
    /// <summary>
    /// Controller responsible for managing headsmen-related operations such as creating,
    /// updating, retrieving, and viewing headsmen information.
    /// </summary>
    public class HeadsmenController : Controller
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
        private readonly ILogger<HeadsmenController> _logger;

        /// <summary>
        /// Service for performing headsmen-related business logic.
        /// </summary>
        private readonly IHeadsmenService _headsmenService;
        private readonly IWebHostEnvironment _hostEnvironment;

        #endregion

        /// <summary>
        /// Initializes a new instance of the <see cref="HeadsmenController"/> class.
        /// </summary>
        /// <param name="unitOfWork">The unit of work instance.</param>
        /// <param name="contextAccessor">Provides access to the HTTP context.</param>
        /// <param name="logger">Logger instance for logging information.</param>
        /// <param name="headsmenService">Headsmen service instance for business logic.</param>
        /// <param name="hostEnvironment">The web host environment for accessing server paths and files.</param>
        public HeadsmenController(IUnitOfWork unitOfWork, IHttpContextAccessor contextAccessor, ILogger<HeadsmenController> logger, IHeadsmenService headsmenService, IWebHostEnvironment hostEnvironment)
        {
            _unitOfWork = unitOfWork;
            _contextAccessor = contextAccessor;
            _logger = logger;
            _headsmenService = headsmenService;
            _hostEnvironment = hostEnvironment;
        }

        public async Task<IActionResult> AddHeadsmen(HeadsmenViewModel headsmenViewModel)
        {
            if(headsmenViewModel == null)
            {
                throw new ArgumentException(nameof(headsmenViewModel));
            }

            var validationResponse = await _headsmenService.AddHeadsmenAsync(headsmenViewModel);

            if (validationResponse.IsError)
            {
                TempData["error"] = validationResponse.Message;
                ModelState.AddModelError(string.Empty, validationResponse.ErrorDescription ?? "An error occurred while creating the headsmen.");
                return View(validationResponse);
            }

            TempData["success"] = "Headsmen added successfully";

            return RedirectToAction("InitialSetup", "Configurations");
        }
    }
}
