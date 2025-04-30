// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Created By:      IF Oliphant (on IFOliphantPC)
// Created Date:    21/04/2025 18:30 PM
// Purpose:         Defines the CommunityMemberController Class

#region Usings
using ForekBase.Application.Common.Interfaces;
using ForekBase.Application.Service.Community;
using ForekBase.Domain.Entities.ViewModels.Community;
using Microsoft.AspNetCore.Mvc;
using System.Reflection;
#endregion

namespace ForekBase.Web.Controllers.Handlers.Community
{
    /// <summary>
    /// Controller responsible for handling community members-related operations,
    /// including creating community members, searching, and retrieving community members by village.
    /// </summary>
    public class CommunityMemberController : Controller
    {
        #region Private Fields
        private readonly ICommunityMembersService _context;
        private readonly IHttpContextAccessor _contextAccessor;
        private readonly ILogger<CommunityMemberController> _logger;
        #endregion

        /// <summary>
        /// Initializes a new instance of the <see cref="FamilyController"/> class.
        /// </summary>
        /// <param name="context">Service for managing community members-related operations.</param>
        /// <param name="contextAccessor">Provides access to the current HTTP context.</param>
        /// <param name="logger">Logger instance for logging family controller events.</param>
        public CommunityMemberController(ICommunityMembersService context, IHttpContextAccessor contextAccessor, ILogger<CommunityMemberController> logger)
        {
            _context = context;
            _contextAccessor = contextAccessor;
            _logger = logger;
        }
        public IActionResult Index()
        {
            return View();
        }

        [HttpGet]
        public async Task<IActionResult> RegisterCommunityMember(Guid familyId)
        {
            if(familyId == Guid.Empty)
            {
                return View();
            }

            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RegisterCommunityMember(CommunityMemberViewModel model)
        {
            if (model == null)
            {
                _logger.LogError("{Method} received a null model.", nameof(RegisterCommunityMember));
                return BadRequest(new { Error = "Missing or invalid community member data." });
            }

            if (!ModelState.IsValid)
            {
                var errors = ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage);
                _logger.LogError("Validation failed for community member registration. Errors: {Errors}", string.Join(", ", errors));
                TempData["error"] = "Error: Validation Error";
                return View(model);
            }

            try
            {
                var response = await _context.AddCommunityMemberAsync(model);

                if (response.IsError)
                {
                    TempData["error"] = response.Message;
                    ModelState.AddModelError(string.Empty, response.ErrorDescription ?? "An error occurred while registering the community member."); return View(model);
                }

                TempData["success"] = "Member registered successfully!";
                return RedirectToAction(nameof(GetCommunityMembers));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "An error occurred while registering the community member.");
                TempData["error"] = "An unexpected error occurred. Please try again later.";
                return View(model);
            }

        }
        public async Task<IActionResult> GetCommunityMembers()
        {
            var commityMembers = await _context.GetAllCommunityMembersAsync();

            return View(commityMembers);
        }
    }
}
