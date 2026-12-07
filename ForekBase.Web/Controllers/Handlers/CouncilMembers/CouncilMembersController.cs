// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Created By:      IF Oliphant (on IFOliphantPC)
// Created Date:    25/05/2025 17:20 PM
// Purpose:         Defines the CouncilMembersController

#region Usings
using ForekBase.Application.Common.Interfaces;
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
        private readonly ICouncilPositionService _positionService;
        private readonly ICouncilCommitteeService _committeeService;
        private readonly ICouncilMemberAccountService _accessService;
        private readonly ICouncilComplianceService _complianceService;
        private readonly ITraditionalCouncilService _councilService;
        private readonly ICouncilContext _councilContext;
        private readonly ILogger<CouncilMembersController> _logger;

        #endregion

        /// <summary>
        /// Initializes a new instance of the <see cref="CouncilMembersController"/> class.
        /// </summary>
        /// <param name="councilMembersService">Service for council membership operations.</param>
        /// <param name="positionService">Service for positions and responsibilities.</param>
        /// <param name="committeeService">Service for committees and their seats. Phase F.</param>
        /// <param name="accessService">Service for a member's system access. Phase G.</param>
        /// <param name="complianceService">Service for composition requirements. Requirement 67.</param>
        /// <param name="councilService">Service for traditional council operations.</param>
        /// <param name="councilContext">The council a confined user is held to. Phase H.</param>
        /// <param name="logger">Logger instance for controller events.</param>
        public CouncilMembersController(
            ITraditionalCouncilMembersService councilMembersService,
            ICouncilPositionService positionService,
            ICouncilCommitteeService committeeService,
            ICouncilMemberAccountService accessService,
            ICouncilComplianceService complianceService,
            ITraditionalCouncilService councilService,
            ICouncilContext councilContext,
            ILogger<CouncilMembersController> logger)
        {
            _councilMembersService = councilMembersService ?? throw new ArgumentNullException(nameof(councilMembersService));
            _positionService = positionService ?? throw new ArgumentNullException(nameof(positionService));
            _committeeService = committeeService ?? throw new ArgumentNullException(nameof(committeeService));
            _accessService = accessService ?? throw new ArgumentNullException(nameof(accessService));
            _complianceService = complianceService ?? throw new ArgumentNullException(nameof(complianceService));
            _councilService = councilService ?? throw new ArgumentNullException(nameof(councilService));
            _councilContext = councilContext ?? throw new ArgumentNullException(nameof(councilContext));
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
            eCouncilAppointmentType? appointmentType = null,
            Guid? villageId = null,
            eCouncilTermFilter termFilter = eCouncilTermFilter.Any,
            CancellationToken cancellationToken = default)
        {
            // Phase H. A confined clerk has exactly one council, so asking them to pick it
            // out of a list of one before the screen shows them anything would be theatre.
            // Everything below is confined by the query filters whatever is passed here; this
            // only decides what the register opens on, which for a clerk is their own council
            // and for an administrator is still every council in the tenant.
            councilId ??= _councilContext.CurrentCouncilId;

            var members = await _councilMembersService.GetMembersAsync(
                councilId,
                search,
                position,
                status,
                includeFormer,
                appointmentType,
                villageId,
                termFilter,
                cancellationToken);

            await PopulateChoicesAsync(councilId, null, cancellationToken);

            ViewBag.CouncilId = councilId;
            ViewBag.Search = search;
            ViewBag.Position = position;
            ViewBag.Status = status;
            ViewBag.IncludeFormer = includeFormer;

            // Requirement 63. Appointment type and village only became filterable once the
            // columns existed, in Phases C and D.
            ViewBag.AppointmentType = appointmentType;
            ViewBag.VillageId = villageId;
            ViewBag.TermFilter = termFilter;

            if (councilId != null && councilId != Guid.Empty)
            {
                var composition = await _councilMembersService.GetCompositionAsync(
                    councilId.Value, cancellationToken);

                ViewBag.Composition = composition;

                // Requirement 67. The compliance service judges the composition rather than
                // counting the council again, so the figures on the screen and the figures the
                // findings are drawn from are the same figures.
                ViewBag.Compliance = await _complianceService.GetComplianceAsync(
                    composition, cancellationToken);

                ViewBag.CompositionRule = await _complianceService.GetRuleAsync(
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

            // Requirement 70. The positions and duties were built in Phase C with a screen of
            // their own, and the profile only linked to it - so the one page that is supposed
            // to consolidate a member did not say what they actually do. The full screen stays
            // for managing them; this is the summary.
            ViewBag.Duties = await _positionService.GetMemberResponsibilitiesAsync(id, cancellationToken);

            // Requirement 70's remaining half. Phase F gave the council committees; what the
            // profile was still missing is that sitting on one is part of what this person
            // does on this council, and a profile that lists the offices but not the
            // committees answers only part of its own question.
            ViewBag.Committees = (await _committeeService.GetMemberCommitteesAsync(
                id, cancellationToken)).ToList();

            // Requirements 29, 30, 32 and the reading half of 52. On the profile rather than a
            // screen of its own because "does this person sign in, and as what" is part of who
            // they are on this council, and it has to be read beside the standing: a suspended
            // member showing no permissions makes sense only next to the suspension.
            ViewBag.Access = await _accessService.GetAccessAsync(id, cancellationToken);

            // The edit modal corrects the member's village, section, ward and office, so it
            // needs this council's choices. The membership itself is excluded so that the
            // traditional leader already on it is still listed.
            await PopulateChoicesAsync(member.TraditionalCouncilId, member.Id, cancellationToken);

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

        #region Positions

        /// <summary>
        /// Maintains the council positions.
        /// </summary>
        /// <param name="includeRetired">Whether positions taken out of use are shown.</param>
        /// <param name="cancellationToken">A token to observe while waiting.</param>
        /// <returns>The position maintenance screen.</returns>
        /// <remarks>
        /// Requirements 9 and 24. The table on its own would not make positions configurable
        /// to anyone who is not a developer; this screen is what does.
        /// </remarks>
        [HttpGet]
        public async Task<IActionResult> Positions(
            bool includeRetired = false, CancellationToken cancellationToken = default)
        {
            ViewBag.IncludeRetired = includeRetired;

            var positions = await _positionService.GetPositionsAsync(includeRetired, cancellationToken);

            return View(positions.ToList());
        }

        /// <summary>
        /// Creates or corrects a council position.
        /// </summary>
        /// <param name="model">The position.</param>
        /// <param name="includeRetired">The filter to return to.</param>
        /// <param name="cancellationToken">A token to observe while waiting.</param>
        /// <returns>A redirect back to the position screen.</returns>
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SavePosition(
            CouncilPositionViewModel model,
            bool includeRetired,
            CancellationToken cancellationToken)
        {
            if (!ModelState.IsValid)
            {
                TempData["error"] = FirstModelError();
                return RedirectToAction(nameof(Positions), new { includeRetired });
            }

            var response = await _positionService.SavePositionAsync(model, cancellationToken);

            TempData[response.IsError ? "error" : "success"] =
                response.IsError
                    ? response.Message
                    : $"{model.Name} saved.";

            return RedirectToAction(nameof(Positions), new { includeRetired });
        }

        /// <summary>
        /// Takes a position out of use, or puts it back.
        /// </summary>
        /// <param name="id">The position.</param>
        /// <param name="available">Whether it is offered for new appointments.</param>
        /// <param name="includeRetired">The filter to return to.</param>
        /// <param name="cancellationToken">A token to observe while waiting.</param>
        /// <returns>A redirect back to the position screen.</returns>
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SetPositionAvailability(
            Guid id,
            bool available,
            bool includeRetired,
            CancellationToken cancellationToken)
        {
            var response = await _positionService.SetPositionAvailabilityAsync(
                id, available, cancellationToken);

            TempData[response.IsError ? "error" : "success"] =
                response.IsError
                    ? response.Message
                    : available ? "Position available for appointment." : "Position taken out of use.";

            return RedirectToAction(nameof(Positions), new { includeRetired });
        }

        /// <summary>
        /// Shows the positions a member holds and what they are answerable for.
        /// </summary>
        /// <param name="id">The membership's identifier.</param>
        /// <param name="cancellationToken">A token to observe while waiting.</param>
        /// <returns>The member's positions and responsibilities.</returns>
        /// <remarks>Requirements 18, 19, 24, 39 and 40.</remarks>
        [HttpGet]
        public async Task<IActionResult> Responsibilities(Guid id, CancellationToken cancellationToken)
        {
            var model = await _positionService.GetMemberResponsibilitiesAsync(id, cancellationToken);

            if (model == null)
            {
                TempData["error"] = "Council member not found.";
                return RedirectToAction(nameof(Index));
            }

            ViewBag.Positions = (await _positionService.GetPositionsAsync(false, cancellationToken)).ToList();

            return View(model);
        }

        /// <summary>
        /// Gives a member an additional or acting position.
        /// </summary>
        /// <param name="id">The membership's identifier.</param>
        /// <param name="positionId">The position.</param>
        /// <param name="isActing">Whether they hold it in an acting capacity.</param>
        /// <param name="heldFrom">When they took it.</param>
        /// <param name="heldUntil">When it ends.</param>
        /// <param name="cancellationToken">A token to observe while waiting.</param>
        /// <returns>A redirect back to the member's positions.</returns>
        /// <remarks>Requirements 19, 39 and 40.</remarks>
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AssignPosition(
            Guid id,
            Guid positionId,
            bool isActing,
            DateTime? heldFrom,
            DateTime? heldUntil,
            CancellationToken cancellationToken)
        {
            var response = await _positionService.AssignPositionAsync(
                id, positionId, isActing, heldFrom, heldUntil, cancellationToken);

            TempData[response.IsError ? "error" : "success"] =
                response.IsError ? response.Message : "Position recorded.";

            return RedirectToAction(nameof(Responsibilities), new { id });
        }

        /// <summary>
        /// Ends a position a member holds.
        /// </summary>
        /// <param name="id">The membership's identifier, for the redirect.</param>
        /// <param name="holdingId">The holding to end.</param>
        /// <param name="reason">Why it ended.</param>
        /// <param name="endedOn">When.</param>
        /// <param name="cancellationToken">A token to observe while waiting.</param>
        /// <returns>A redirect back to the member's positions.</returns>
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EndHolding(
            Guid id,
            Guid holdingId,
            string reason,
            DateTime? endedOn,
            CancellationToken cancellationToken)
        {
            var response = await _positionService.EndHoldingAsync(
                holdingId, reason, endedOn, cancellationToken);

            TempData[response.IsError ? "error" : "success"] =
                response.IsError ? response.Message : "Position ended.";

            return RedirectToAction(nameof(Responsibilities), new { id });
        }

        /// <summary>
        /// Records a responsibility against a position or a member.
        /// </summary>
        /// <param name="model">The responsibility.</param>
        /// <param name="positionId">The position it belongs to, if any.</param>
        /// <param name="memberId">The member it belongs to, if any.</param>
        /// <param name="cancellationToken">A token to observe while waiting.</param>
        /// <returns>A redirect back to wherever the responsibility was recorded.</returns>
        /// <remarks>Requirements 18 and 24.</remarks>
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SaveResponsibility(
            CouncilResponsibilityViewModel model,
            Guid? positionId,
            Guid? memberId,
            CancellationToken cancellationToken)
        {
            if (!ModelState.IsValid)
            {
                TempData["error"] = FirstModelError();
            }
            else
            {
                var response = await _positionService.SaveResponsibilityAsync(
                    model, positionId, memberId, cancellationToken);

                TempData[response.IsError ? "error" : "success"] =
                    response.IsError ? response.Message : "Responsibility saved.";
            }

            return memberId != null && memberId != Guid.Empty
                ? RedirectToAction(nameof(Responsibilities), new { id = memberId })
                : RedirectToAction(nameof(Positions));
        }

        /// <summary>
        /// Ends a responsibility.
        /// </summary>
        /// <param name="id">The responsibility.</param>
        /// <param name="memberId">The member to return to, where there is one.</param>
        /// <param name="endedOn">When it ended.</param>
        /// <param name="cancellationToken">A token to observe while waiting.</param>
        /// <returns>A redirect back to wherever the responsibility was ended.</returns>
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EndResponsibility(
            Guid id,
            Guid? memberId,
            DateTime? endedOn,
            CancellationToken cancellationToken)
        {
            var response = await _positionService.EndResponsibilityAsync(id, endedOn, cancellationToken);

            TempData[response.IsError ? "error" : "success"] =
                response.IsError ? response.Message : "Responsibility ended.";

            return memberId != null && memberId != Guid.Empty
                ? RedirectToAction(nameof(Responsibilities), new { id = memberId })
                : RedirectToAction(nameof(Positions));
        }

        #endregion

        #region System access

        /// <summary>
        /// Creates a system user account for a member who has none.
        /// </summary>
        /// <param name="request">The membership, the login and the first password.</param>
        /// <param name="cancellationToken">A token to observe while waiting.</param>
        /// <returns>A redirect back to the member's profile.</returns>
        /// <remarks>
        /// Requirement 29, and requirement 31 with it: the account is created holding no
        /// roles. The password is posted and passed straight to the service; it is never put
        /// in TempData, a query string or a log line.
        /// </remarks>
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateMemberAccount(
            CouncilMemberAccountRequest request,
            CancellationToken cancellationToken)
        {
            if (!ModelState.IsValid)
            {
                TempData["error"] = FirstModelError();
            }
            else
            {
                var response = await _accessService.CreateAccountAsync(request, cancellationToken);

                TempData[response.IsError ? "error" : "success"] = response.Message;
            }

            return RedirectToAction(
                nameof(Details), new { id = request?.TraditionalCouncilMemberId });
        }

        /// <summary>
        /// Links an account that already exists to a member who has none.
        /// </summary>
        /// <param name="id">The membership.</param>
        /// <param name="userAccountId">The account.</param>
        /// <param name="cancellationToken">A token to observe while waiting.</param>
        /// <returns>A redirect back to the member's profile.</returns>
        /// <remarks>Requirement 29, for a member whose login already exists.</remarks>
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> LinkMemberAccount(
            Guid id,
            Guid userAccountId,
            CancellationToken cancellationToken)
        {
            var response = await _accessService.LinkAccountAsync(id, userAccountId, cancellationToken);

            TempData[response.IsError ? "error" : "success"] = response.Message;

            return RedirectToAction(nameof(Details), new { id });
        }

        /// <summary>
        /// Separates a member from the account they were signing in with.
        /// </summary>
        /// <param name="id">The membership.</param>
        /// <param name="cancellationToken">A token to observe while waiting.</param>
        /// <returns>A redirect back to the member's profile.</returns>
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UnlinkMemberAccount(
            Guid id,
            CancellationToken cancellationToken)
        {
            var response = await _accessService.UnlinkAccountAsync(id, cancellationToken);

            TempData[response.IsError ? "error" : "success"] = response.Message;

            return RedirectToAction(nameof(Details), new { id });
        }

        /// <summary>
        /// Makes the roles a member holds through their membership exactly the ones ticked.
        /// </summary>
        /// <param name="id">The membership.</param>
        /// <param name="roleIds">The roles ticked; none means all of the seat's access goes.</param>
        /// <param name="cancellationToken">A token to observe while waiting.</param>
        /// <returns>A redirect back to the member's profile.</returns>
        /// <remarks>
        /// Requirements 30 and 32's permissions half. Nothing is inferred from the position or
        /// the standing: the roles are the ones somebody ticked, which is requirement 31.
        /// </remarks>
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SetMemberRoles(
            Guid id,
            Guid[] roleIds,
            CancellationToken cancellationToken)
        {
            var response = await _accessService.SetRolesAsync(
                id, roleIds ?? Array.Empty<Guid>(), cancellationToken);

            TempData[response.IsError ? "error" : "success"] = response.Message;

            return RedirectToAction(nameof(Details), new { id });
        }

        #endregion

        #region Committees

        /// <summary>
        /// Maintains one council's committees and subcommittees.
        /// </summary>
        /// <param name="councilId">The council, or null to open on the user's own.</param>
        /// <param name="includeDisbanded">Whether committees already disbanded are shown.</param>
        /// <param name="cancellationToken">A token to observe while waiting.</param>
        /// <returns>The committee screen.</returns>
        /// <remarks>
        /// Requirements 22 and 23. A committee belongs to a council, unlike a position, which
        /// is configured once for the whole tenant - so this screen needs a council before it
        /// has anything to show, and the register's own council selection is reused rather
        /// than invented again here.
        /// </remarks>
        [HttpGet]
        public async Task<IActionResult> Committees(
            Guid? councilId,
            bool includeDisbanded = false,
            CancellationToken cancellationToken = default)
        {
            councilId ??= _councilContext.CurrentCouncilId;

            var committees = councilId != null && councilId != Guid.Empty
                ? (await _committeeService.GetCommitteesAsync(
                    councilId.Value, includeDisbanded, cancellationToken)).ToList()
                : new List<CouncilCommitteeViewModel>();

            ViewBag.CouncilId = councilId;
            ViewBag.IncludeDisbanded = includeDisbanded;

            // Only the councils, and only the serving members of the selected council. The
            // seat form offers people, so it must not offer people who have left: the service
            // refuses them, and a picker that lists them only to have the save come back as an
            // error is a picker that teaches the clerk to distrust the screen.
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

            ViewData["servingMembers"] = councilId == null || councilId == Guid.Empty
                ? new List<SelectListItem>()
                : (await _councilMembersService.GetMembersAsync(
                        councilId, null, null, null, false, null, null,
                        eCouncilTermFilter.Any, cancellationToken))
                    .Select(m => new SelectListItem
                    {
                        Value = m.Id.ToString(),
                        Text = $"{m.Name} — {m.Position.GetDisplayName()}",
                    })
                    .OrderBy(m => m.Text)
                    .ToList();

            return View(committees);
        }

        /// <summary>
        /// Establishes a committee, or corrects one already established.
        /// </summary>
        /// <param name="model">The committee.</param>
        /// <param name="includeDisbanded">The filter to return to.</param>
        /// <param name="cancellationToken">A token to observe while waiting.</param>
        /// <returns>A redirect back to the committee screen.</returns>
        /// <remarks>Requirement 22.</remarks>
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SaveCommittee(
            CouncilCommitteeViewModel model,
            bool includeDisbanded,
            CancellationToken cancellationToken)
        {
            if (!ModelState.IsValid)
            {
                TempData["error"] = FirstModelError();
            }
            else
            {
                var response = await _committeeService.SaveCommitteeAsync(model, cancellationToken);

                TempData[response.IsError ? "error" : "success"] = response.Message;
            }

            return RedirectToAction(
                nameof(Committees),
                new { councilId = model?.TraditionalCouncilId, includeDisbanded });
        }

        /// <summary>
        /// Disbands a committee, or reverses a disbanding.
        /// </summary>
        /// <param name="id">The committee.</param>
        /// <param name="councilId">The council, for the redirect.</param>
        /// <param name="disbandedOn">The date it was disbanded, or null to reverse.</param>
        /// <param name="reason">Why.</param>
        /// <param name="includeDisbanded">The filter to return to.</param>
        /// <param name="cancellationToken">A token to observe while waiting.</param>
        /// <returns>A redirect back to the committee screen.</returns>
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DisbandCommittee(
            Guid id,
            Guid councilId,
            DateTime? disbandedOn,
            string reason,
            bool includeDisbanded,
            CancellationToken cancellationToken)
        {
            var response = await _committeeService.DisbandCommitteeAsync(
                id, disbandedOn, reason, cancellationToken);

            TempData[response.IsError ? "error" : "success"] = response.Message;

            return RedirectToAction(nameof(Committees), new { councilId, includeDisbanded });
        }

        /// <summary>
        /// Seats a council member on a committee.
        /// </summary>
        /// <param name="model">The seat.</param>
        /// <param name="councilId">The council, for the redirect.</param>
        /// <param name="includeDisbanded">The filter to return to.</param>
        /// <param name="cancellationToken">A token to observe while waiting.</param>
        /// <returns>A redirect back to the committee screen.</returns>
        /// <remarks>Requirements 22 and 23.</remarks>
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AssignSeat(
            CouncilCommitteeSeatViewModel model,
            Guid councilId,
            bool includeDisbanded,
            CancellationToken cancellationToken)
        {
            if (!ModelState.IsValid)
            {
                TempData["error"] = FirstModelError();
            }
            else
            {
                var response = await _committeeService.AssignSeatAsync(model, cancellationToken);

                TempData[response.IsError ? "error" : "success"] = response.Message;
            }

            return RedirectToAction(nameof(Committees), new { councilId, includeDisbanded });
        }

        /// <summary>
        /// Ends a seat on a committee.
        /// </summary>
        /// <param name="id">The seat.</param>
        /// <param name="councilId">The council, for the redirect.</param>
        /// <param name="servedUntil">The date the member left it.</param>
        /// <param name="reason">Why they left.</param>
        /// <param name="includeDisbanded">The filter to return to.</param>
        /// <param name="cancellationToken">A token to observe while waiting.</param>
        /// <returns>A redirect back to the committee screen.</returns>
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EndSeat(
            Guid id,
            Guid councilId,
            DateTime? servedUntil,
            string reason,
            bool includeDisbanded,
            CancellationToken cancellationToken)
        {
            var response = await _committeeService.EndSeatAsync(
                id, servedUntil ?? DateTime.UtcNow.Date, reason, cancellationToken);

            TempData[response.IsError ? "error" : "success"] = response.Message;

            return RedirectToAction(nameof(Committees), new { councilId, includeDisbanded });
        }

        #endregion

        #region Composition requirements

        /// <summary>
        /// Records or amends a council's composition requirements.
        /// </summary>
        /// <param name="model">The requirements as captured.</param>
        /// <param name="cancellationToken">A token to observe while waiting.</param>
        /// <returns>A redirect back to the register.</returns>
        /// <remarks>
        /// Requirement 67. The requirements are per council rather than constants in code: the
        /// gender threshold may expressly be lowered for a particular council, and the number
        /// of members comes from a formula published against the size of the community.
        /// </remarks>
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SaveCompositionRule(
            CouncilCompositionRuleViewModel model,
            CancellationToken cancellationToken)
        {
            if (!ModelState.IsValid)
            {
                TempData["error"] = FirstModelError();

                return RedirectToAction(
                    nameof(Index), new { councilId = model?.TraditionalCouncilId });
            }

            var response = await _complianceService.SaveRuleAsync(model, cancellationToken);

            TempData[response.IsError ? "error" : "success"] =
                response.IsError
                    ? response.Message
                    : "The council's composition requirements have been recorded.";

            return RedirectToAction(nameof(Index), new { councilId = model.TraditionalCouncilId });
        }

        /// <summary>
        /// Withdraws a council's composition requirements, leaving the record of them.
        /// </summary>
        /// <param name="councilId">The council.</param>
        /// <param name="cancellationToken">A token to observe while waiting.</param>
        /// <returns>A redirect back to the register.</returns>
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> WithdrawCompositionRule(
            Guid councilId,
            CancellationToken cancellationToken)
        {
            var response = await _complianceService.WithdrawRuleAsync(councilId, cancellationToken);

            TempData[response.IsError ? "error" : "success"] =
                response.IsError
                    ? response.Message
                    : "The council's composition requirements have been withdrawn. The compliance "
                      + "panel will report that none are recorded until new ones are.";

            return RedirectToAction(nameof(Index), new { councilId });
        }

        #endregion

        #region Helpers

        /// <summary>
        /// Fills the dropdowns the register and its forms need.
        /// </summary>
        /// <param name="councilId">The council currently selected, if any.</param>
        /// <param name="excluding">
        /// A membership being edited, so that the traditional leader already on it is still
        /// offered by the leader picker.
        /// </param>
        /// <param name="cancellationToken">A token to observe while waiting.</param>
        private async Task PopulateChoicesAsync(
            Guid? councilId, Guid? excluding, CancellationToken cancellationToken)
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

            // Requirements 7, 25 and 28. A village, section, ward, office, leader or resident
            // is only valid for the council it belongs to, so there is nothing to offer until
            // a council is known. The register modal only appears once one is selected and
            // posts to that council, and the edit modal is already on a membership, so both
            // forms get their choices here - no second request on change, because the council
            // cannot change under either of them.
            var places = councilId != null && councilId != Guid.Empty
                ? await _councilMembersService.GetPlaceChoicesAsync(
                    councilId.Value, excluding, cancellationToken)
                : new CouncilMemberPlaceChoicesViewModel();

            ViewBag.Places = places;

            // The residents offered are the council's own. This list used to be every resident
            // in the tenant, which showed a confined clerk people living under another council
            // and offered anybody a resident they had no business appointing.
            ViewData["members"] = places.Residents
                .Select(r => new SelectListItem
                {
                    Value = r.Id.ToString(),
                    Text = r.DisplayText,
                })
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
