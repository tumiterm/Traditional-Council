// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Created By:      IF Oliphant (on IFOliphantPC)
// Created Date:    20/04/2025 21:23 PM
// Purpose:         Defines the TraditionalCouncilController

#region Usings
using ForekBase.Application.Service.Fam;
using ForekBase.Application.Service;
using ForekBase.Web.Controllers.Handlers.FamilyHandler;
using Microsoft.AspNetCore.Mvc;
using ForekBase.Domain.Entities.ViewModels.TradCouncil;
using ForekBase.Application.Service.TradCouncil;
#endregion

namespace ForekBase.Web.Controllers.Handlers.Council
{
    /// <summary>
    /// Controller responsible for handling family-related operations,
    /// including creating TraditionalCouncil, searching, and retrieving TraditionalCouncils.
    /// </summary>
    public class TraditionalCouncilController : Controller
    {
        #region Private Fields
        private readonly ITraditionalCouncilService _councilService;
        private readonly IHttpContextAccessor _contextAccessor;
        private readonly ILogger<TraditionalCouncilController> _logger;
        #endregion

        /// <summary>
        /// Initializes a new instance of the <see cref="TraditionalCouncilController"/> class.
        /// </summary>
        /// <param name="contextAccessor">Provides access to the current HTTP context.</param>
        /// <param name="logger">Logger instance for logging trad council controller events.</param>
        /// <param name="councilService">Service for retrieving and managing trad council-related data.</param>
        public TraditionalCouncilController(ITraditionalCouncilService councilService, IHttpContextAccessor contextAccessor, ILogger<TraditionalCouncilController> logger)
        {
            _councilService = councilService;
            _contextAccessor = contextAccessor;
            _logger = logger;
        }

        /// <summary>
        /// Creates a new Traditional Council record.
        /// </summary>
        /// <param name="traditionalCouncilViewModel">The Traditional Council view model containing the details.</param>
        /// <returns>
        /// An <see cref="IActionResult"/> that represents the result of the create operation.
        /// Redirects to the list of Traditional Council  if successful; otherwise, returns the view with error messages.
        /// </returns> 
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RegisterTraditionalCouncil(TraditionalCouncilViewModel traditionalCouncilViewModel) 
        {
            if (traditionalCouncilViewModel == null)
            {
                _logger.LogError("RegisterTraditionalCouncil method received a null model.");

                return BadRequest(new { Error = "Invalid Traditional Council data." });
            }

            if (!ModelState.IsValid)
            {
                _logger.LogError("Validation failed for Register Traditional Council.");

                TempData["error"] = "Error: Validation Error";

                return View(traditionalCouncilViewModel);
            }

            var response = await _councilService.AddTraditionalCouncilAsync(traditionalCouncilViewModel);

            if (response.IsSuccess)
            {
                TempData["error"] = response.Message;
                ModelState.AddModelError(string.Empty, response.ErrorDescription ?? "An error occurred while creating the family.");
                return View(traditionalCouncilViewModel);
            }

            TempData["success"] = "Traditional Council registered successfully!";

            return View();
        }
        public IActionResult Index()
        {
            return View();
        }
    }
}
