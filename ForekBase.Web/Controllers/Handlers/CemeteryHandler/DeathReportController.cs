// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Created By:      IF Oliphant (on IFOliphantPC)
// Created Date:    16/06/2025 19:33 PM
// Purpose:         Defines the DeathReportController.

#region Usings
using ForekBase.Application.Service.Burial;
using ForekBase.Domain.Entities.ViewModels;
using Microsoft.AspNetCore.Mvc;
#endregion

namespace ForekBase.Web.Controllers.Handlers.CemeteryHandler
{
    /// <summary>
    /// Controller for managing death reports.
    /// </summary>
    public class DeathReportController : Controller
    {
        #region Fields

        /// <summary>
        /// Logger for capturing controller-specific log entries.
        /// </summary>
        private readonly ILogger<DeathReportController> _logger;

        /// <summary>
        /// Service for performing death-report business logic.
        /// </summary>
        private readonly IDeathReportService _deathReportService;

        #endregion

        /// <summary>
        /// Initializes a new instance of the <see cref="DeathReportController"/> class.
        /// </summary>
        /// <param name="deathReportService">The service for managing death-report data.</param>
        /// <param name="logger">The logger for recording controller events and errors.</param>
        /// <remarks>
        /// The community-member service used to be injected here so the controller could mark
        /// the deceased itself, after the death report had already been saved. That now happens
        /// inside the death report's own save, so the dependency is gone.
        /// </remarks>
        public DeathReportController(
            IDeathReportService deathReportService,
            ILogger<DeathReportController> logger)
        {
            _deathReportService = deathReportService ?? throw new ArgumentNullException(nameof(deathReportService));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        }

        /// <summary>
        /// Handles the HTTP POST request to log a new death report.
        /// </summary>
        /// <param name="deathReportViewModel">The view model containing the death-report details.</param>
        /// <returns>
        /// A redirect back to the burial configuration screen, carrying either the success
        /// message or the reason the report was refused.
        /// </returns>
        /// <remarks>
        /// <para>
        /// The action used to end its failure paths in <c>View(deathReportViewModel)</c>, which
        /// looks for <c>Views/DeathReport/LogDeathReport.cshtml</c> — a view that does not exist,
        /// in a folder that did not either. Every error path threw.
        /// </para>
        /// <para>
        /// It also never checked <c>ModelState</c>, so the annotations on the view model were
        /// only ever enforced in the browser and a direct post bypassed them.
        /// </para>
        /// </remarks>
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> LogDeathReport(DeathReportViewModel deathReportViewModel)
        {
            if (!ModelState.IsValid)
            {
                TempData["error"] = FirstModelStateError() ?? "Please correct the highlighted fields.";
                return RedirectToAction("ConfigureVillageBurials", "Cemetery");
            }

            try
            {
                var response = await _deathReportService.AddDeathReportAsync(deathReportViewModel);

                if (response.IsError)
                {
                    _logger.LogWarning(
                        "Refused a death report for member {MemberId}: {Reason}",
                        deathReportViewModel.CommunityMemberId,
                        response.ErrorDescription);

                    // ValidationResponse only ever populates ErrorDescription; Message is set by
                    // neither constructor, so reading it gave a null error every time.
                    TempData["error"] = response.ErrorDescription;

                    return RedirectToAction("ConfigureVillageBurials", "Cemetery");
                }

                // The service marks the member deceased and takes the plot inside the same save,
                // so there is nothing left for the controller to do here.
                TempData["success"] = "Death report successfully logged.";

                return RedirectToAction(nameof(GetAllDeathReports));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "An unexpected error occurred while logging a death report.");
                TempData["error"] = "An unexpected error occurred. Please try again.";

                return RedirectToAction("ConfigureVillageBurials", "Cemetery");
            }
        }

        /// <summary>
        /// Handles the HTTP GET request to retrieve all death reports.
        /// </summary>
        /// <returns>A view listing the death reports.</returns>
        /// <remarks>
        /// The view this returns did not exist, so the only action that could list death reports
        /// threw on every request: there was no way to see a death report in the application at
        /// all once it had been logged.
        /// </remarks>
        [HttpGet]
        public async Task<IActionResult> GetAllDeathReports()
        {
            try
            {
                var deathReports = await _deathReportService.GetAllDeathReportsAsync();

                return View(deathReports);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to retrieve the death reports.");
                TempData["error"] = "An unexpected error occurred while retrieving death reports.";

                return View(Enumerable.Empty<DeathReportViewModel>());
            }
        }

        /// <summary>
        /// Handles the HTTP GET request to retrieve a specific death report by ID.
        /// </summary>
        /// <param name="id">The unique identifier of the death report.</param>
        /// <returns>
        /// The death report list filtered to that report, or NotFound when there is no such
        /// report.
        /// </returns>
        /// <remarks>
        /// This used to fetch the report, throw the result away and redirect to the burial
        /// configuration screen, so the fetch was pure waste and the report was never shown.
        /// </remarks>
        [HttpGet]
        public async Task<IActionResult> GetDeathReportById(Guid id)
        {
            try
            {
                var deathReport = await _deathReportService.GetDeathReportByIdAsync(id);

                if (deathReport == null)
                {
                    _logger.LogWarning("Death report {Id} not found.", id);
                    return NotFound();
                }

                return View(nameof(GetAllDeathReports), new[] { deathReport });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to retrieve death report {Id}.", id);
                TempData["error"] = "An unexpected error occurred while retrieving the death report.";

                return RedirectToAction(nameof(GetAllDeathReports));
            }
        }

        /// <summary>
        /// Handles the HTTP POST request to withdraw a death report logged in error.
        /// </summary>
        /// <param name="id">The unique identifier of the death report to withdraw.</param>
        /// <returns>A redirect back to the death report list.</returns>
        /// <remarks>
        /// Withdrawing lifts the deceased flag from the member and frees the plot, which is why
        /// it is a POST and not a link.
        /// </remarks>
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> WithdrawDeathReport(Guid id)
        {
            try
            {
                var response = await _deathReportService.DeleteDeathReportAsync(
                    new DeathReportViewModel { Id = id });

                if (response.IsError)
                {
                    TempData["error"] = response.ErrorDescription;
                }
                else
                {
                    TempData["success"] = "Death report withdrawn. The member is no longer marked deceased.";
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "An unexpected error occurred while withdrawing death report {Id}.", id);
                TempData["error"] = "An unexpected error occurred. Please try again.";
            }

            return RedirectToAction(nameof(GetAllDeathReports));
        }

        /// <summary>
        /// Gets the first model-state error message, so the reason survives the redirect.
        /// </summary>
        private string FirstModelStateError()
        {
            return ModelState.Values
                .SelectMany(v => v.Errors)
                .Select(e => e.ErrorMessage)
                .FirstOrDefault(m => !string.IsNullOrWhiteSpace(m));
        }
    }
}
