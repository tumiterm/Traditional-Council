// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Created By:      IF Oliphant (on IFOliphantPC)
// Created Date:    25/05/2025 17:20 PM
// Purpose:         Defines the CouncilMembersController

#region Usings
using ForekBase.Application.Common.Utility;
using ForekBase.Application.Service.Community;
using ForekBase.Application.Service.CouncilMembers;
using ForekBase.Application.Service.TradCouncil;
using ForekBase.Domain.Entities.Enums;
using ForekBase.Domain.Entities.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
#endregion

namespace ForekBase.Web.Controllers.Handlers.CouncilMembers
{
    /// <summary>
    /// Manages traditional council memberships.
    /// </summary>
    /// <remarks>
    /// This controller had exactly one action - the POST that registered a member - and no
    /// GET form, list, details or edit, so a registered member could not be looked at, let
    /// alone corrected. It also never checked <c>ModelState</c> and turned the service's one
    /// validation failure into an unhandled <c>InvalidOperationException</c>, which reached
    /// the user as a 500 page.
    /// </remarks>
    public class CouncilMembersController : Controller
    {
        #region Private Fields

        private readonly ITraditionalCouncilMembersService _councilMembersService;
        private readonly ITraditionalCouncilService _councilService;
        private readonly ICommunityMembersService _communityMembersService;
        private readonly ILogger<CouncilMembersController> _logger;

        #endregion

        /// <summary>
        /// Initializes a new instance of the <see cref="CouncilMembersController"/> class.
        /// </summary>
        /// <param name="councilMembersService">Service for council membership operations.</param>
        /// <param name="councilService">Service for traditional council operations.</param>
        /// <param name="communityMembersService">Service for community member operations.</param>
        /// <param name="logger">Logger instance for controller events.</param>
        public CouncilMembersController(
            ITraditionalCouncilMembersService councilMembersService,
            ITraditionalCouncilService councilService,
            ICommunityMembersService communityMembersService,
            ILogger<CouncilMembersController> logger)
        {
            _councilMembersService = councilMembersService ?? throw new ArgumentNullException(nameof(councilMembersService));
            _councilService = councilService ?? throw new ArgumentNullException(nameof(councilService));
            _communityMembersService = communityMembersService ?? throw new ArgumentNullException(nameof(communityMembersService));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        }

        /// <summary>
        /// Lists council memberships, searched and filtered.
        /// </summary>
        /// <param name="councilId">The council to narrow to, or null for all.</param>
        /// <param name="search">Matched against name, identification number and reference.</param>
        /// <param name="position">The position to filter to.</param>
        /// <param name="status">The standing to filter to.</param>
        /// <param name="includeFormer">Whether memberships that have ended are shown.</param>
        /// <param name="cancellationToken">A token to observe while waiting.</param>
        /// <returns>The membership register.</returns>
        /// <remarks>Requirements 62, 63 and 64. There was no list at all before this.</remarks>
        [HttpGet]
        public async Task<IActionResult> Index(
            Guid? councilId,
            string search,
            eTraditionalCouncilMemberPosition? position,
            eAppointmentStatus? status,
            bool includeFormer = false,
            CancellationToken cancellationToken = default)
        {
            var members = await _councilMembersService.GetMembersAsync(
                councilId, search, position, status, includeFormer, cancellationToken);

            await PopulateChoicesAsync(councilId, cancellationToken);

            ViewBag.CouncilId = councilId;
            ViewBag.Search = search;
            ViewBag.Position = position;
            ViewBag.Status = status;
            ViewBag.IncludeFormer = includeFormer;

            if (councilId != null && councilId != Guid.Empty)
            {
                ViewBag.Composition = await _councilMembersService.GetCompositionAsync(
                    councilId.Value, cancellationToken);
            }

            ViewBag.ExpiredTerms = (await _councilMembersService.GetExpiredTermsAsync(
                councilId, cancellationToken)).ToList();

            return View(members.ToList());
        }

        /// <summary>
        /// Shows one membership, with its appointment and position history.
        /// </summary>
        /// <param name="id">The membership's identifier.</param>
        /// <param name="cancellationToken">A token to observe while waiting.</param>
        /// <returns>The membership profile, or not found.</returns>
        /// <remarks>Requirement 65, and the part of 70 this module can fill today.</remarks>
        [HttpGet]
        public async Task<IActionResult> Details(Guid id, CancellationToken cancellationToken)
        {
            var member = await _councilMembersService.GetTraditionalCouncilMemberAsync(id, cancellationToken);

            if (member == null)
            {
                TempData["error"] = "Council member not found.";
                return RedirectToAction(nameof(Index));
            }

            ViewBag.History = (await _councilMembersService.GetMembershipHistoryAsync(id, cancellationToken)).ToList();

            return View(member);
        }

        /// <summary>
        /// Returns a membership's history as JSON, for the history modal.
        /// </summary>
        /// <param name="id">The membership's identifier.</param>
        /// <param name="cancellationToken">A token to observe while waiting.</param>
        /// <returns>The history entries.</returns>
        [HttpGet]
        public async Task<IActionResult> History(Guid id, CancellationToken cancellationToken)
            => Json(await _councilMembersService.GetMembershipHistoryAsync(id, cancellationToken));

        /// <summary>
        /// Registers a council membership.
        /// </summary>
        /// <param name="model">The membership details.</param>
        /// <param name="cancellationToken">A token to observe while waiting.</param>
        /// <returns>A redirect back to the register.</returns>
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RegisterTraditionalCouncilMember(
            TraditionalCouncilMemberViewModel model, CancellationToken cancellationToken)
        {
            if (!ModelState.IsValid)
            {
                TempData["error"] = FirstModelError();
                return RedirectToAction(nameof(Index), new { councilId = model?.TraditionalCouncilId });
            }

            var response = await _councilMembersService.CreateTraditionalCouncilMemberAsync(model, cancellationToken);

            // A validation failure is a message, not a 500. This used to throw
            // InvalidOperationException, so the one error the module could produce took the
            // user to an error page.
            TempData[response.IsError ? "error" : "success"] =
                response.IsError
                    ? response.Message
                    : $"{model.Name} registered as {model.Position.GetDisplayName().ToLowerInvariant()} ({model.MembershipReference}).";

            return RedirectToAction(nameof(Index), new { councilId = model.TraditionalCouncilId });
        }

        /// <summary>
        /// Corrects a membership's details.
        /// </summary>
        /// <param name="model">The corrected details.</param>
        /// <param name="cancellationToken">A token to observe while waiting.</param>
        /// <returns>A redirect back to the membership.</returns>
        /// <remarks>Requirement 35. There was no way to correct a membership at all.</remarks>
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(
            TraditionalCouncilMemberViewModel model, CancellationToken cancellationToken)
        {
            if (!ModelState.IsValid)
            {
                TempData["error"] = FirstModelError();
                return RedirectToAction(nameof(Details), new { id = model?.Id });
            }

            var response = await _councilMembersService.UpdateTraditionalCouncilMemberAsync(model, cancellationToken);

            TempData[response.IsError ? "error" : "success"] =
                response.IsError ? response.Message : "Council member updated.";

            return RedirectToAction(nameof(Details), new { id = model.Id });
        }

        /// <summary>
        /// Records a change in a member's standing.
        /// </summary>
        /// <param name="id">The membership's identifier.</param>
        /// <param name="status">The new standing.</param>
        /// <param name="reason">Why the standing changed.</param>
        /// <param name="effectiveOn">The date it took effect.</param>
        /// <param name="authority">The authority the decision was taken on.</param>
        /// <param name="cancellationToken">A token to observe while waiting.</param>
        /// <returns>A redirect back to the membership.</returns>
        /// <remarks>Requirements 43 to 49.</remarks>
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SetStatus(
            Guid id,
            eAppointmentStatus status,
            string reason,
            DateTime? effectiveOn,
            string authority,
            CancellationToken cancellationToken)
        {
            var response = await _councilMembersService.SetMembershipStatusAsync(
                id, status, reason, effectiveOn, authority, cancellationToken);

            TempData[response.IsError ? "error" : "success"] =
                response.IsError
                    ? response.Message
                    : $"Recorded as {status.GetDisplayName().ToLowerInvariant()}.";

            return RedirectToAction(nameof(Details), new { id });
        }

        /// <summary>
        /// Moves a member to another council position.
        /// </summary>
        /// <param name="id">The membership's identifier.</param>
        /// <param name="position">The position the member moves to.</param>
        /// <param name="reason">Why the member moved.</param>
        /// <param name="effectiveOn">The date it took effect.</param>
        /// <param name="cancellationToken">A token to observe while waiting.</param>
        /// <returns>A redirect back to the membership.</returns>
        /// <remarks>Requirement 36.</remarks>
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ChangePosition(
            Guid id,
            eTraditionalCouncilMemberPosition position,
            string reason,
            DateTime? effectiveOn,
            CancellationToken cancellationToken)
        {
            var response = await _councilMembersService.ChangePositionAsync(
                id, position, reason, effectiveOn, cancellationToken);

            TempData[response.IsError ? "error" : "success"] =
                response.IsError
                    ? response.Message
                    : $"Moved to {position.GetDisplayName().ToLowerInvariant()}.";

            return RedirectToAction(nameof(Details), new { id });
        }

        /// <summary>
        /// Renews or extends a member's term of office.
        /// </summary>
        /// <param name="id">The membership's identifier.</param>
        /// <param name="newTermEnd">The date the renewed term expires.</param>
        /// <param name="reason">Why the term was renewed.</param>
        /// <param name="newTermStart">The date the renewed term commences.</param>
        /// <param name="cancellationToken">A token to observe while waiting.</param>
        /// <returns>A redirect back to the membership.</returns>
        /// <remarks>Requirements 37 and 38.</remarks>
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RenewTerm(
            Guid id,
            DateTime? newTermEnd,
            string reason,
            DateTime? newTermStart,
            CancellationToken cancellationToken)
        {
            var response = await _councilMembersService.RenewTermAsync(
                id, newTermEnd, reason, newTermStart, cancellationToken);

            TempData[response.IsError ? "error" : "success"] =
                response.IsError ? response.Message : "Term of office renewed.";

            return RedirectToAction(nameof(Details), new { id });
        }

        #region Helpers

        /// <summary>
        /// Fills the dropdowns the register and its forms need.
        /// </summary>
        /// <param name="councilId">The council currently selected, if any.</param>
        /// <param name="cancellationToken">A token to observe while waiting.</param>
        private async Task PopulateChoicesAsync(Guid? councilId, CancellationToken cancellationToken)
        {
            var councils = await _councilService.GetTraditionalCouncilsAsync();

            ViewData["councils"] = councils
                .Select(c => new SelectListItem
                {
                    Value = c.Id.ToString(),
                    Text = c.Name,
                    Selected = councilId == c.Id,
                })
                .OrderBy(c => c.Text)
                .ToList();

            var residents = await _communityMembersService.GetCommunityMembersPartialInfoAsync();

            ViewData["members"] = residents
                .Select(x => new SelectListItem
                {
                    Value = x.Id.ToString(),
                    Text = $"{x.Name} {x.LastName}".Trim(),
                })
                .OrderBy(x => x.Text)
                .ToList();
        }

        /// <summary>Returns the first model binding error, for a redirect message.</summary>
        /// <returns>The message, or a generic one.</returns>
        private string FirstModelError()
        {
            var message = ModelState.Values
                .SelectMany(v => v.Errors)
                .Select(e => e.ErrorMessage)
                .FirstOrDefault(m => !string.IsNullOrWhiteSpace(m));

            return string.IsNullOrWhiteSpace(message)
                ? "The details supplied were not valid."
                : message;
        }

        #endregion
    }
}
