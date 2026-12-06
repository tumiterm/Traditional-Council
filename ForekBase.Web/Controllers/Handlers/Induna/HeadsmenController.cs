// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Created By:      IF Oliphant (on IFOliphantPC)
// Purpose:         Defines the HeadsmenController Class

#region Usings
using ForekBase.Application.Common.Utility;
using ForekBase.Application.Service.TraditionalLeaders;
using ForekBase.Domain.Entities.Enums;
using ForekBase.Domain.Entities.ViewModels.TraditionalLeaders;
using Microsoft.AspNetCore.Mvc;
using System.Linq;
#endregion

namespace ForekBase.Web.Controllers.Handlers.Induna
{
    /// <summary>
    /// Manages headmen (izinduna) serving under a senior traditional leader.
    /// </summary>
    /// <remarks>
    /// Headmen are captured from the initial setup screen, so the mutating actions redirect
    /// back there rather than rendering a view of their own — there is no
    /// <c>Views/Headsmen</c> folder, which is why the previous error path,
    /// <c>return View(validationResponse)</c>, could only ever fail to resolve a view. It
    /// also passed a <c>ValidationResponse</c> as the model.
    /// </remarks>
    public class HeadsmenController : Controller
    {
        #region Private Fields

        private readonly IHeadsmenService _headsmenService;
        private readonly ILogger<HeadsmenController> _logger;

        #endregion

        /// <summary>
        /// Initializes a new instance of the <see cref="HeadsmenController"/> class.
        /// </summary>
        /// <param name="headsmenService">Service for headman operations.</param>
        /// <param name="logger">Logger for controller events.</param>
        /// <exception cref="ArgumentNullException">Thrown if any argument is null.</exception>
        /// <remarks>
        /// <c>IUnitOfWork</c>, <c>IHttpContextAccessor</c> and <c>IWebHostEnvironment</c> were
        /// all injected and never used — the last of them presumably left from an abandoned
        /// photo upload, which is also why the setup form still carries
        /// <c>enctype="multipart/form-data"</c> with no file field.
        /// </remarks>
        public HeadsmenController(IHeadsmenService headsmenService, ILogger<HeadsmenController> logger)
        {
            _headsmenService = headsmenService ?? throw new ArgumentNullException(nameof(headsmenService));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        }

        /// <summary>
        /// Lists the headmen.
        /// </summary>
        /// <returns>The list view.</returns>
        /// <remarks>
        /// There was no way to see the headmen at all: the controller had a single action, and
        /// that one only created them.
        /// </remarks>
        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var headsmen = await _headsmenService.GetHeadsmenAsync();
            return View("Index", headsmen.ToList());
        }

        /// <summary>
        /// Registers a new headman.
        /// </summary>
        /// <param name="headsmenViewModel">The headman's details.</param>
        /// <returns>A redirect back to the initial setup screen.</returns>
        /// <remarks>
        /// <c>[HttpPost]</c> was absent, so this state-changing action also answered GET —
        /// and antiforgery does not apply to GET, so a headman could be created by following
        /// a crafted link. It also had no <c>ModelState</c> check at all.
        /// </remarks>
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddHeadsmen(HeadsmenViewModel headsmenViewModel)
        {
            if (headsmenViewModel == null)
            {
                // Threw ArgumentException, surfacing an empty form post as a 500.
                _logger.LogWarning("{Action} received a null model.", nameof(AddHeadsmen));
                TempData["error"] = "No headman details were submitted.";
                return BackToSetup();
            }

            if (!ModelState.IsValid)
            {
                var errors = ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage);
                _logger.LogWarning("Validation failed adding a headman: {Errors}", string.Join(" | ", errors));
                TempData["error"] = string.Join(" ", errors.Take(3));
                return BackToSetup();
            }

            var response = await _headsmenService.AddHeadsmenAsync(headsmenViewModel);

            if (response.IsError)
            {
                // Reported response.Message, which the service leaves null.
                _logger.LogInformation("Could not add headman: {Error}", response.ErrorDescription);
                TempData["error"] = response.ErrorDescription ?? "An error occurred while adding the headman.";
                return BackToSetup();
            }

            TempData["success"] = "Headman added successfully.";
            return BackToSetup();
        }

        /// <summary>
        /// Updates an existing headman.
        /// </summary>
        /// <param name="headsmenViewModel">The updated details.</param>
        /// <returns>A redirect back to the list.</returns>
        /// <remarks>
        /// The service method behind this used to throw <see cref="NotImplementedException"/>,
        /// so a headman could be created but never corrected.
        /// </remarks>
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateHeadsmen(HeadsmenViewModel headsmenViewModel)
        {
            if (headsmenViewModel == null || headsmenViewModel.Id == Guid.Empty)
            {
                TempData["error"] = "No headman was specified.";
                return RedirectToAction(nameof(Index));
            }

            if (!ModelState.IsValid)
            {
                var errors = ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage);
                TempData["error"] = string.Join(" ", errors.Take(3));
                return RedirectToAction(nameof(Index));
            }

            var response = await _headsmenService.UpdateHeadsmen(headsmenViewModel);

            TempData[response.IsError ? "error" : "success"] =
                response.IsError
                    ? response.ErrorDescription ?? "Unable to update the headman."
                    : "Headman updated.";

            return RedirectToAction(nameof(Index));
        }

        /// <summary>
        /// Records a change in a headman's standing.
        /// </summary>
        /// <param name="id">The headman.</param>
        /// <param name="status">The standing to record.</param>
        /// <param name="reason">Why. Required when the standing ends the tenure.</param>
        /// <param name="effectiveOn">When it took effect.</param>
        /// <param name="authority">Under whose authority.</param>
        /// <returns>A redirect back to the register.</returns>
        /// <remarks>
        /// There was no way to do this from a screen. The only route to a headman's standing
        /// was the edit form, which moved the column and nothing else - no reason, no
        /// release of the jurisdictions, no history. That path is closed and this is the
        /// replacement.
        /// </remarks>
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SetStatus(
            Guid id,
            eAppointmentStatus status,
            string reason,
            DateTime? effectiveOn,
            string authority)
        {
            if (id == Guid.Empty)
            {
                TempData["error"] = "No headman was specified.";
                return RedirectToAction(nameof(Index));
            }

            var response = await _headsmenService.SetStatusAsync(id, status, reason, effectiveOn, authority);

            TempData[response.IsError ? "error" : "success"] =
                response.IsError
                    ? response.Message ?? "Unable to record the change."
                    : $"Recorded as {status.GetDisplayName().ToLowerInvariant()}.";

            return RedirectToAction(nameof(Index));
        }

        /// <summary>
        /// Returns a headman's recorded history.
        /// </summary>
        /// <param name="id">The headman.</param>
        /// <returns>The history, as JSON for the register's history panel.</returns>
        [HttpGet]
        public async Task<IActionResult> History(Guid id)
        {
            if (id == Guid.Empty)
            {
                return BadRequest("No headman was specified.");
            }

            var history = await _headsmenService.GetHistoryAsync(id);

            return Json(history.Select(c => new
            {
                what = c.What,
                previous = c.PreviousValue,
                now = c.NewValue,
                reason = c.Reason,
                authority = c.Authority,
                effectiveOn = c.EffectiveOn.ToString("dd MMM yyyy"),
                recordedBy = c.RecordedBy,
            }));
        }

        #region Private

        /// <summary>Returns to the initial setup screen, where headmen are captured.</summary>
        private IActionResult BackToSetup() => RedirectToAction("InitialSetup", "Configurations");

        #endregion
    }
}
