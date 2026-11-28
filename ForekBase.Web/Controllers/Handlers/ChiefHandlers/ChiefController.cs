// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Created By:      IF Oliphant (on IFOliphantPC)
// Created Date:    01/12/2025 14:13 PM
// Purpose:         Defines the ChiefController Class

#region Usings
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
    private readonly ILogger<ChiefController> _logger;

    #endregion

    /// <summary>
    /// Initializes a new instance of the <see cref="ChiefController"/> class.
    /// </summary>
    /// <param name="chiefService">Service for traditional leader operations.</param>
    /// <param name="logger">Logger for controller events.</param>
    /// <exception cref="ArgumentNullException">Thrown if any argument is null.</exception>
    public ChiefController(IChiefService chiefService, ILogger<ChiefController> logger)
    {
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
    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var chiefs = await _chiefService.GetAllChiefsAsync();
        return View("Index", chiefs.ToList());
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

        return View(chief);
    }
}
