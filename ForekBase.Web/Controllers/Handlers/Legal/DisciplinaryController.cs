// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Created By:      IF Oliphant (on IFOliphantPC)
// Created Date:    29/04/2025 17:25 PM
// Purpose:         Defines the DisciplinaryController

#region Usings
using ForekBase.Application.Service.Community;
using ForekBase.Application.Service.Legal;
using ForekBase.Domain.Entities.ViewModels.Legal;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
#endregion

namespace ForekBase.Web.Controllers.Handlers.Legal
{
    public class DisciplinaryController : Controller
    {
        #region Private Fields
        private readonly IDisciplinaryActionService _context;
        private readonly IHearingService _hearingService;
        private readonly IHttpContextAccessor _contextAccessor;
        private readonly ILogger<DisciplinaryController> _logger;
        private readonly ICommunityMembersService _communityMembersService;
        #endregion
        public DisciplinaryController(IDisciplinaryActionService context, IHearingService hearingService, IHttpContextAccessor contextAccessor, ILogger<DisciplinaryController> logger, ICommunityMembersService communityMembersService)
        {
            _context = context;
            _hearingService = hearingService;
            _contextAccessor = contextAccessor;
            _logger = logger;
            _communityMembersService = communityMembersService;
        }

        [HttpGet]
        public async Task<IActionResult> CreateDisplinaryCase()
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

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateDisplinaryCase(DisciplinaryActionViewModel model)
        {

            if (model == null)
            {
                _logger.LogError("{Method} received a null model.", nameof(CreateDisplinaryCase));
                return BadRequest(new { Error = "Missing or invalid displinary data." });
            }

            if (!ModelState.IsValid)
            {
                var errors = ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage);
                _logger.LogError("Validation failed for displinary registration. Errors: {Errors}", string.Join(", ", errors));
                TempData["error"] = "Error: Validation Error";
                return View(model);
            }

            try
            {
                var response = await _context.LogDisciplinaryActionAsync(model);

                if (response.IsError)
                {
                    TempData["error"] = response.Message;
                    ModelState.AddModelError(string.Empty, response.ErrorDescription ?? "An error occurred while registering the community member."); return View(model);
                }

                TempData["success"] = "Displinary Logged successfully!";
                return RedirectToAction(nameof(GetDisplinaryCases));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "An error occurred while registering the displinary.");
                TempData["error"] = "An unexpected error occurred. Please try again later.";
                return View(model);
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateDisplinaryHearing(HearingViewModel model)
        {
            if (model == null)
            {
                _logger.LogError("{Method} received a null model.", nameof(CreateDisplinaryHearing));
                return BadRequest(new { Error = "Missing or invalid displinary hearing data." });
            }

            if (!ModelState.IsValid)
            {
                var errors = ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage);
                _logger.LogError("Validation failed for displinary hearing registration. Errors: {Errors}", string.Join(", ", errors));
                TempData["error"] = "Error: Validation Error";
                return View(model);
            }

            try
            {
                var response = await _hearingService.AddHearingAsync(model);

                if (response.IsError)
                {
                    TempData["error"] = response.Message;
                    ModelState.AddModelError(string.Empty, response.ErrorDescription ?? "An error occurred while registering the community member."); return View(model);
                }

                TempData["success"] = "Displinary Hearing Logged successfully!";
                return RedirectToAction(nameof(GetDisplinaryCases));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "An error occurred while registering the displinary hearing.");
                TempData["error"] = "An unexpected error occurred. Please try again later.";
                return View(model);
            }
        }

        [HttpGet]
        public async Task<IActionResult> GetDisplinaryCases(Guid hearingId)
        {
            var displinaryList = await _context.GetDisciplinaryAction(hearingId);

            return View(displinaryList);
        }


    }
}
