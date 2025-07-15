// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Created By:      IF Oliphant (on IFOliphantPC)
// Created Date:    16/06/2025 19:33 PM
// Purpose:         Defines the DeathReportController.

#region Usings
using ForekBase.Application.Common.GuardClauses;
using ForekBase.Application.Service.Burial;
using ForekBase.Application.Service.Community;
using ForekBase.Domain.Entities.ViewModels;
using ForekBase.Domain.Entities.ViewModels.Community;
using Microsoft.AspNetCore.Mvc;
#endregion

namespace ForekBase.Web.Controllers.Handlers.CemeteryHandler
{
    /// <summary>
    /// Controller for managing service death-report.
    /// </summary>
    public class DeathReportController : Controller
    {
        #region Fields

        /// <summary>
        /// Logger for capturing controller-specific log entries.
        /// </summary
        private readonly ILogger<DeathReportController> _logger;

        /// <summary>
        /// Service for performing service death-report business logic.
        /// </summary>
        private readonly IDeathReportService _deathReportService;

        /// <summary>
        /// Service for performing service community-member business logic.
        /// </summary>
        private readonly ICommunityMembersService _communityMembersService;

        #endregion

        /// <summary>
        /// Initializes a new instance of the DeathReportController class.
        /// </summary>
        /// <param name="deathReportService">The service for managing death-report data.</param>
        /// <param name="logger">The logger for recording controller events and errors.</param>
        /// <param name="communityMembersService">The service for managing community-members data.</param>
        public DeathReportController(IDeathReportService deathReportService, ILogger<DeathReportController> logger, ICommunityMembersService communityMembersService)
        {
            _deathReportService = deathReportService ?? throw new ArgumentNullException(nameof(deathReportService));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
            _communityMembersService = communityMembersService ?? throw new ArgumentNullException(nameof(communityMembersService));
        }

        /// <summary>
        /// Handles the HTTP POST request to add a new death-report.
        /// </summary>
        /// <param name="deathReportViewModel">The view model containing the death-report details.</param>
        /// <returns>A redirect to the list view on success, or the same view with errors on failure.</returns>
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> LogDeathReport(DeathReportViewModel deathReportViewModel)
        {
            try
            {
                var response = await _deathReportService.AddDeathReportAsync(deathReportViewModel);
                if (response.IsError)
                {
                    _logger.LogError("Failed to add death-report: {ErrorMessage}", response.Message);
                    TempData["error"] = response.ErrorDescription;
                    return RedirectToAction("ConfigureVillageBurials", "Cemetery");
                }

                TempData["success"] = "Death-report Successfully Logged.";

                var communityMember = await GetCommunityMemberById(deathReportViewModel.CommunityMemberId);

                communityMember.IsDeceased = true;
                var updateMember = await _communityMembersService.UpdateCommunityMemberAsync(communityMember);    

                return RedirectToAction("ConfigureVillageBurials", "Cemetery");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "An unexpected error occurred while adding a death-report.");
                TempData["error"] = "An unexpected error occurred. Please try again.";
                return View(deathReportViewModel);
            }
        }

        /// <summary>
        /// Handles the HTTP GET request to retrieve all death-reports.
        /// </summary>
        /// <returns>A view displaying a list of all death-reports.</returns>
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
                _logger.LogError(ex, "Failed to retrieve all deathReports.");
                TempData["error"] = "An unexpected error occurred while retrieving deathReports.";
                return View(Enumerable.Empty<DeathReportViewModel>());
            }
        }

        /// <summary>
        /// Handles the HTTP GET request to retrieve a specific death-report by ID.
        /// </summary>
        /// <param name="id">The unique identifier of the death-report.</param>
        /// <returns>A view with the death-report details, or NotFound if the death-report does not exist.</returns>
        [HttpGet]
        public async Task<IActionResult> GetDeathReportById(Guid id)
        {
            try
            {
                var deathReport = await _deathReportService.GetDeathReportByIdAsync(id);
                if (deathReport == null)
                {
                    _logger.LogWarning("Death Report with ID {Id} not found.", id);
                    return NotFound();
                }
                return RedirectToAction("ConfigureVillageBurials", "Cemetery");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to retrievedeathReport with ID {Id}.", id);
                TempData["error"] = "An unexpected error occurred while retrieving the deathReport.";
                return RedirectToAction("ConfigureVillageBurials", "Cemetery");
            }
        }
        private async Task<CommunityMemberViewModel> GetCommunityMemberById(Guid communityMemberId)
        {
            Guard.AgainstEmptyGuid(communityMemberId, nameof(communityMemberId));

            return await _communityMembersService.GetCommunityMemberByIdAsync(communityMemberId);
        }
    }
}
