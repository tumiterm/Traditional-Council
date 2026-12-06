// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Created By:      IF Oliphant (on IFOliphantPC)
// Created Date:    01/12/2025 14:13 PM
// Purpose:         Defines the ChiefController Class

#region Usings
using ForekBase.Application.Common.Utility;
using ForekBase.Application.Service.TradCouncil;
using ForekBase.Domain.Entities.Enums;
using ForekBase.Application.Service.TraditionalLeaders;
using ForekBase.Domain.Entities.ViewModels;
using Microsoft.AspNetCore.Mvc;
using System.Linq;
#endregion

namespace ForekBase.Web.Controllers;

/// <summary>
/// Manages senior traditional leaders (chiefs).
/// </summary>
/// <remarks>
/// This controller previously bypassed <see cref="IChiefService"/> entirely: it injected
/// <c>IUnitOfWork</c> and wrote chiefs directly with its own hand-written mapping. The
/// service was registered in DI and injected nowhere, so its duplicate-ID check never ran
/// and nothing validated a chief's ID number at all. It now goes through the service, which
/// shares one validator with every other person record.
/// </remarks>
public class ChiefController : Controller
{
    #region Private Fields

    private readonly IChiefService _chiefService;
    private readonly ITraditionalCouncilService _councilService;
    private readonly ILogger<ChiefController> _logger;

    #endregion

    /// <summary>
    /// Initializes a new instance of the <see cref="ChiefController"/> class.
    /// </summary>
    /// <param name="chiefService">Service for traditional leader operations.</param>
    /// <param name="logger">Logger for controller events.</param>
    /// <exception cref="ArgumentNullException">Thrown if any argument is null.</exception>
    public ChiefController(IChiefService chiefService, ITraditionalCouncilService councilService, ILogger<ChiefController> logger)
    {
        _councilService = councilService;
        _chiefService = chiefService ?? throw new ArgumentNullException(nameof(chiefService));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    /// <summary>
    /// Lists the senior traditional leaders.
    /// </summary>
    /// <returns>The list view.</returns>
    /// <remarks>
    /// <c>Index</c> previously returned <c>View()</c> with no model, and there is no
    /// Index.cshtml, so it could only ever fail to resolve a view. It now renders the
    /// details-free list the application was missing.
    /// </remarks>
    /// <param name="search">Free text matched against name, surname, ID number and clan.</param>
    /// <param name="appointmentStatus">Limit to one leadership status.</param>
    /// <param name="title">Limit to one official title.</param>
    /// <param name="includeFormer">Include leaders no longer serving.</param>
    /// <param name="cancellationToken">A token to observe while waiting.</param>
    [HttpGet]
    public async Task<IActionResult> Index(
        string search,
        eAppointmentStatus? appointmentStatus,
        eTitle? title,
        bool includeFormer = false,
        CancellationToken cancellationToken = default)
    {
        var chiefs = await _chiefService.GetAllChiefsAsync(
            search, appointmentStatus, title, includeFormer, cancellationToken);

        ViewBag.Search = search;
        ViewBag.StatusFilter = appointmentStatus;
        ViewBag.TitleFilter = title;
        ViewBag.IncludeFormer = includeFormer;
        ViewBag.Successions = await _chiefService.GetSuccessionsAsync(cancellationToken: cancellationToken);
        ViewBag.Councils = await _councilService.GetTraditionalCouncilsForSelectAsync(cancellationToken);

        // Requirement 70. A vacancy was true after Phase B and visible nowhere; the council
        // still named its departed leader, because the column could not be null.
        ViewBag.VacantPositions = await _chiefService.GetVacantPositionsAsync(cancellationToken);

        return View("Index", chiefs.ToList());
    }

    /// <summary>
    /// Installs a traditional leader into a vacant council leadership position.
    /// </summary>
    /// <param name="traditionalCouncilId">The council whose position is being filled.</param>
    /// <param name="chiefId">The leader to install.</param>
    /// <param name="reason">Why.</param>
    /// <param name="effectiveOn">When it took effect.</param>
    /// <param name="cancellationToken">A token to observe while waiting.</param>
    /// <returns>A redirect back to the leadership list.</returns>
    /// <remarks>
    /// This lives on the chief's controller rather than the council's because the clerk doing
    /// it is working from the register of leaders, and because the council's own update path
    /// has never touched <c>ChiefId</c> — which is why, before this, who leads a council
    /// could not be changed at all.
    /// </remarks>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> InstallLeader(Guid traditionalCouncilId, Guid chiefId, string reason, DateTime? effectiveOn, CancellationToken cancellationToken)
    {
        var response = await _chiefService.InstallLeaderAsync(
            traditionalCouncilId, chiefId, reason, effectiveOn, cancellationToken);

        TempData[response.IsError ? "error" : "success"] =
            response.IsError ? response.Message : "Traditional leader installed into the leadership position.";

        return RedirectToAction(nameof(Index));
    }

    /// <summary>
    /// Returns a council leadership position's history.
    /// </summary>
    /// <param name="traditionalCouncilId">The council.</param>
    /// <param name="cancellationToken">A token to observe while waiting.</param>
    /// <returns>The history as JSON, for the screen to render.</returns>
    [HttpGet]
    public async Task<JsonResult> LeadershipHistory(Guid traditionalCouncilId, CancellationToken cancellationToken)
    {
        var history = await _chiefService.GetLeadershipHistoryAsync(traditionalCouncilId, cancellationToken);

        return Json(history.Select(h => new
        {
            on = h.On.ToString("yyyy-MM-dd"),
            what = h.What,
            outgoing = h.OutgoingChiefName,
            incoming = h.IncomingChiefName,
            reason = h.Reason,
            recordedBy = h.RecordedBy,
        }));
    }

    /// <summary>
    /// Records a change in a traditional leader's standing.
    /// </summary>
    /// <param name="id">The leader's identifier.</param>
    /// <param name="status">The standing to move them to.</param>
    /// <param name="reason">Why. Required for anything that ends a term of office.</param>
    /// <param name="effectiveOn">When it took effect.</param>
    /// <param name="cancellationToken">A token to observe while waiting.</param>
    /// <returns>A redirect back to the leadership list.</returns>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SetStatus(Guid id, eAppointmentStatus status, string reason, DateTime? effectiveOn, CancellationToken cancellationToken)
    {
        var response = await _chiefService.SetStatusAsync(id, status, reason, effectiveOn, cancellationToken);

        TempData[response.IsError ? "error" : "success"] =
            response.IsError ? response.Message : $"Recorded as {status.GetDisplayName().ToLowerInvariant()}.";

        return RedirectToAction(nameof(Index));
    }

    /// <summary>
    /// Puts a successor forward for a traditional leadership position.
    /// </summary>
    /// <param name="model">The succession details.</param>
    /// <param name="cancellationToken">A token to observe while waiting.</param>
    /// <returns>A redirect back to the leadership list.</returns>
    /// <remarks>
    /// A successor is recorded as <b>proposed</b>; recognition is a separate, deliberate
    /// step, because a proposed successor and a recognised one are not the same thing.
    /// </remarks>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ProposeSuccessor(ChiefSuccessionViewModel model, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            TempData["error"] = string.Join(" ", ModelState.Values
                .SelectMany(v => v.Errors)
                .Select(e => e.ErrorMessage)
                .Where(m => !string.IsNullOrWhiteSpace(m)));

            return RedirectToAction(nameof(Index));
        }

        var response = await _chiefService.ProposeSuccessorAsync(model, cancellationToken);

        TempData[response.IsError ? "error" : "success"] =
            response.IsError ? response.Message : "Successor recorded as proposed.";

        return RedirectToAction(nameof(Index));
    }

    /// <summary>
    /// Settles a proposed succession: recognised, declined or disputed.
    /// </summary>
    /// <param name="id">The succession record's identifier.</param>
    /// <param name="status">What was decided.</param>
    /// <param name="recognisedBy">The authority that decided.</param>
    /// <param name="successorChiefId">The successor's own chief record, where they have one.</param>
    /// <param name="decidedOn">When it was decided.</param>
    /// <param name="cancellationToken">A token to observe while waiting.</param>
    /// <returns>A redirect back to the leadership list.</returns>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SettleSuccession(Guid id, eSuccessionStatus status, string recognisedBy, Guid? successorChiefId, DateTime? decidedOn, CancellationToken cancellationToken)
    {
        var response = await _chiefService.SettleSuccessionAsync(
            id, status, recognisedBy, successorChiefId, decidedOn, cancellationToken);

        TempData[response.IsError ? "error" : "success"] =
            response.IsError ? response.Message : $"Succession recorded as {status.ToString().ToLowerInvariant()}.";

        return RedirectToAction(nameof(Index));
    }

    /// <summary>
    /// Returns a traditional leader's recorded changes.
    /// </summary>
    /// <param name="id">The leader's identifier.</param>
    /// <param name="cancellationToken">A token to observe while waiting.</param>
    /// <returns>The history as JSON, for the screen to render.</returns>
    [HttpGet]
    public async Task<JsonResult> History(Guid id, CancellationToken cancellationToken)
    {
        var history = await _chiefService.GetHistoryAsync(id, cancellationToken);

        return Json(history.Select(h => new
        {
            on = h.On.ToString("yyyy-MM-dd"),
            what = h.What,
            detail = h.Detail,
            reason = h.Reason,
            recordedBy = h.RecordedBy,
        }));
    }

    /// <summary>
    /// Displays the registration form.
    /// </summary>
    /// <returns>The registration view.</returns>
    /// <remarks>
    /// The village dropdown this action used to build has been removed: neither
    /// <see cref="ChiefViewModel"/> nor <c>Chief</c> has a village, and the view never
    /// referenced <c>ViewBag.VillageList</c>, so it loaded every village in the tenant on
    /// every page view for nothing.
    /// </remarks>
    [HttpGet]
    public IActionResult Register() => View(new ChiefViewModel());

    /// <summary>
    /// Registers a new senior traditional leader.
    /// </summary>
    /// <param name="model">The chief's details.</param>
    /// <returns>A redirect to the new chief's details, or the form with errors.</returns>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Register(ChiefViewModel model)
    {
        if (model == null)
        {
            _logger.LogWarning("{Action} received a null model.", nameof(Register));
            TempData["error"] = "No traditional leader details were submitted.";
            return RedirectToAction(nameof(Register));
        }

        // Restored. This check was commented out, so the view model's data annotations were
        // never enforced.
        if (!ModelState.IsValid)
        {
            var errors = ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage);
            _logger.LogWarning("Validation failed registering a traditional leader: {Errors}",
                string.Join(" | ", errors));
            TempData["error"] = "Please correct the highlighted fields and try again.";
            return View(model);
        }

        var response = await _chiefService.AddChiefAsync(model);

        if (response.IsError)
        {
            // Returned as a JSON payload before, from an HTML form post, so the user saw raw
            // JSON instead of the form with its errors.
            _logger.LogWarning("Failed to register a traditional leader: {Error}", response.ErrorDescription);
            TempData["error"] = response.ErrorDescription ?? "Unable to register the traditional leader.";
            ModelState.AddModelError(string.Empty, response.ErrorDescription ?? "Unable to register the traditional leader.");
            return View(model);
        }

        TempData["success"] = "Traditional leader registered successfully.";
        return RedirectToAction(nameof(TraditionalLeaderDetails), new { chiefId = model.Id });
    }

    /// <summary>
    /// Corrects a senior traditional leader's record.
    /// </summary>
    /// <param name="model">The amended details.</param>
    /// <param name="cancellationToken">A token to observe while waiting.</param>
    /// <returns>A redirect back to the leadership list.</returns>
    /// <remarks>
    /// <see cref="IChiefService.UpdateChiefAsync"/> existed but had no caller anywhere in the
    /// application, and there is no edit form: once a traditional leader was registered, a
    /// misspelt name, a wrong ID number or a missing proclamation reference could not be
    /// corrected at all. Requirement 65.
    /// </remarks>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(ChiefViewModel model, CancellationToken cancellationToken)
    {
        if (model == null || model.Id == Guid.Empty)
        {
            TempData["error"] = "No traditional leader was identified.";
            return RedirectToAction(nameof(Index));
        }

        if (!ModelState.IsValid)
        {
            TempData["error"] = string.Join(" ", ModelState.Values
                .SelectMany(v => v.Errors)
                .Select(e => e.ErrorMessage)
                .Where(m => !string.IsNullOrWhiteSpace(m)));

            return RedirectToAction(nameof(Index));
        }

        var response = await _chiefService.UpdateChiefAsync(model);

        TempData[response.IsError ? "error" : "success"] =
            response.IsError ? response.Message : "Traditional leader updated.";

        return RedirectToAction(nameof(Index));
    }

    /// <summary>
    /// Displays a senior traditional leader's details.
    /// </summary>
    /// <param name="chiefId">The chief's identifier.</param>
    /// <returns>The details view, or a redirect to the list if there is no such chief.</returns>
    /// <remarks>
    /// A missing chief previously threw <c>ArgumentNullException</c>, surfacing as a 500 for
    /// what is an ordinary "not found".
    /// </remarks>
    [HttpGet]
    public async Task<IActionResult> TraditionalLeaderDetails(Guid chiefId)
    {
        if (chiefId == Guid.Empty)
        {
            TempData["error"] = "No traditional leader was specified.";
            return RedirectToAction(nameof(Index));
        }

        var chief = await _chiefService.GetChiefByIdAsync(chiefId);

        if (chief == null)
        {
            _logger.LogInformation("Traditional leader {ChiefId} not found.", chiefId);
            TempData["error"] = "That traditional leader could not be found.";
            return RedirectToAction(nameof(Index));
        }

        // Requirements 20, 22, 24, 25, 28 and 32: what this leader is actually in charge of.
        // The relationships were all in place; nothing read them from the chief's side.
        ViewBag.Jurisdiction = await _chiefService.GetJurisdictionAsync(chiefId);

        return View(chief);
    }
}
