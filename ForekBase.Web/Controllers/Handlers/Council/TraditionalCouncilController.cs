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
using Microsoft.AspNetCore.Mvc.Rendering;
using AutoMapper;
using ForekBase.Domain.Entities;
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
        private readonly IMapper _mapper;
        #endregion

        /// <summary>
        /// Initializes a new instance of the <see cref="TraditionalCouncilController"/> class.
        /// </summary>
        /// <param name="contextAccessor">Provides access to the current HTTP context.</param>
        /// <param name="logger">Logger instance for logging trad council controller events.</param>
        /// <param name="councilService">Service for retrieving and managing trad council-related data.</param>
        public TraditionalCouncilController(ITraditionalCouncilService councilService, IHttpContextAccessor contextAccessor, ILogger<TraditionalCouncilController> logger, IMapper mapper)
        {
            _councilService = councilService;
            _contextAccessor = contextAccessor;
            _logger = logger;
            _mapper = mapper;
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

            if (!response.IsSuccess)
            {
                TempData["error"] = response.Message;
                ModelState.AddModelError(string.Empty, response.ErrorDescription ?? "An error occurred while creating the family.");
                return View(traditionalCouncilViewModel);
            }

            TempData["success"] = "Traditional Council registered successfully!";

            return RedirectToAction(nameof(TraditionalCouncilList));
        }

        /// <summary>
        /// Displays a list of Traditional Councils. If no data is found, a warning message is logged and a fallback message is displayed to the user.
        /// </summary>
        /// <returns>Returns a view displaying the list of traditional councils.</returns>
        [HttpGet]
        public async Task<IActionResult> TraditionalCouncilList()
        {
            try
            {
                var councilList = await _councilService.GetTraditionalCouncilsAsync();

                if (councilList == null || !councilList.Any())
                {
                    _logger.LogWarning("No TraditionalCouncils found.");
                    TempData["error"] = "No TraditionalCouncils available.";
                    return View(new List<TraditionalCouncilViewModel>());
                }

                return View(councilList);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to retrieve traditional council list.");
                TempData["Error"] = "An error occurred while loading traditional councils.";
                return View(new List<TraditionalCouncilViewModel>());
            }
        }

        [HttpGet]
        public async Task<IActionResult> TraditionalCouncilDetail(Guid id)
        {
            var council = await _councilService.GetTraditionalCouncilAsync(id);

            return View(council);
        }
    }
}
