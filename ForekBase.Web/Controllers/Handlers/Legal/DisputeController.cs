// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Created By:      IF Oliphant (on IFOliphantPC)
// Created Date:    29/04/2025 17:25 PM
// Purpose:         Defines the DisputeController

#region Usings
using ForekBase.Application.Service.Fam;
using ForekBase.Application.Service;
using ForekBase.Domain.Entities.ViewModels;
using ForekBase.Web.Controllers.Handlers.FamilyHandler;
using Microsoft.AspNetCore.Mvc;
using ForekBase.Application.Service.Legal;
using ForekBase.Application.Service.Community;
using ForekBase.Domain.Entities;
using Microsoft.AspNetCore.Mvc.Rendering;
using ForekBase.Domain.Entities.ViewModels.Legal;
#endregion
 
namespace ForekBase.Web.Controllers.Handlers.Legal
{
    /// <summary>
    /// Handles the operations related to community dispute management, including creating disputes and scheduling hearings.
    /// </summary>
    public class DisputeController : Controller
    {
        #region Private Fields

        private readonly IDisputeService _context;
        private readonly IHearingService _hearingService;
        private readonly IHttpContextAccessor _contextAccessor;
        private readonly ILogger<DisputeController> _logger;
        private readonly ICommunityMembersService _communityMembersService;

        #endregion

        /// <summary>
        /// Initializes a new instance of the <see cref="DisputeController"/> class.
        /// </summary>
        /// <param name="context">The dispute service used to handle dispute operations.</param>
        /// <param name="contextAccessor">Provides access to the current HTTP context.</param>
        /// <param name="logger">Logger instance for logging information and errors.</param>
        /// <param name="communityMembersService">Service for retrieving community member data.</param>
        /// <param name="hearingService">Service for managing hearings related to disputes.</param>
        public DisputeController(IDisputeService context,IHttpContextAccessor contextAccessor,ILogger<DisputeController> logger,ICommunityMembersService communityMembersService,IHearingService hearingService)
        {
            _context = context;
            _contextAccessor = contextAccessor;
            _logger = logger;
            _communityMembersService = communityMembersService;
            _hearingService = hearingService;
        }

        /// <summary>
        /// Displays the view to create a new dispute case.
        /// </summary>
        /// <returns>The CreateDisputeCase view with a list of community members.</returns>
        [HttpGet]
        public async Task<IActionResult> CreateDisputeCase()
        {
            var member = await _communityMembersService.GetAllCommunityMembersAsync();

            var getMembers = member.Select(m => new SelectListItem
            {
                Value = m.Id.ToString(),
                Text = $"{m.FullName} {m.LastName}"
            });

            ViewBag.MemberId = new SelectList(getMembers, "Value", "Text");

            return View();
        }

        /// <summary>
        /// Handles the submission of a new dispute case.
        /// </summary>
        /// <param name="model">The dispute case data submitted by the user.</param>
        /// <returns>Redirects to the dispute case list if successful, otherwise returns the same view with validation messages.</returns>
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateDisputeCase(DisputeViewModel model)
        {
            if (model == null)
            {
                _logger.LogError("{Method} received a null model.", nameof(CreateDisputeCase));
                return BadRequest(new { Error = "Missing or invalid dispute data." });
            }

            if (!ModelState.IsValid)
            {
                var errors = ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage);
                _logger.LogError("Validation failed for dispute registration. Errors: {Errors}", string.Join(", ", errors));
                TempData["error"] = "Error: Validation Error";
                return View(model);
            }

            try
            {
                var response = await _context.LodgeDisputeAsync(model);

                if (response.IsError)
                {
                    TempData["error"] = response.Message;
                    ModelState.AddModelError(string.Empty, response.ErrorDescription ?? "An error occurred while registering the community member.");
                    return View(model);
                }

                TempData["success"] = "Dispute Logged successfully!";
                return RedirectToAction(nameof(GetDisputeCases));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "An error occurred while registering the dispute.");
                TempData["error"] = "An unexpected error occurred. Please try again later.";
                return View(model);
            }
        }

        /// <summary>
        /// Handles the submission of a new hearing for an existing dispute.
        /// </summary>
        /// <param name="model">The hearing details associated with the dispute.</param>
        /// <returns>Redirects to the dispute case list if successful, otherwise returns the same view with validation messages.</returns>
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateDisputeHearing(HearingViewModel model)
        {
            if (model == null)
            {
                _logger.LogError("{Method} received a null model.", nameof(CreateDisputeHearing));
                return BadRequest(new { Error = "Missing or invalid dispute hearing data." });
            }

            if (!ModelState.IsValid)
            {
                var errors = ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage);
                _logger.LogError("Validation failed for dispute hearing registration. Errors: {Errors}", string.Join(", ", errors));
                TempData["error"] = "Error: Validation Error";
                return View(model);
            }

            try
            {
                var response = await _hearingService.AddHearingAsync(model);

                if (response.IsError)
                {
                    TempData["error"] = response.Message;
                    ModelState.AddModelError(string.Empty, response.ErrorDescription ?? "An error occurred while registering the community member.");
                    return View(model);
                }

                TempData["success"] = "Dispute Hearing Logged successfully!";
                return RedirectToAction(nameof(GetDisputeCases));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "An error occurred while registering the dispute hearing.");
                TempData["error"] = "An unexpected error occurred. Please try again later.";
                return View(model);
            }
        }

        /// <summary>
        /// Retrieves and displays a list of all logged dispute cases.
        /// </summary>
        /// <returns>The view showing the list of disputes.</returns>
        [HttpGet]
        public async Task<IActionResult> GetDisputeCases()
        {
            var disputeList = await _context.GetDisputesAsync();
            return View(disputeList);
        }
    }



}
