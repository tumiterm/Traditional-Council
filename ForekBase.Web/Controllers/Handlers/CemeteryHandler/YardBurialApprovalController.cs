// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Purpose:         Defines the YardBurialApprovalController

#region Usings
using ForekBase.Application.Service.Burial;
using ForekBase.Domain.Entities.Enums;
using ForekBase.Domain.Entities.ViewModels;
using Microsoft.AspNetCore.Mvc;
#endregion

namespace ForekBase.Web.Controllers.Handlers.CemeteryHandler
{
    /// <summary>
    /// Controller for the queue of requests to bury outside a council cemetery.
    /// </summary>
    /// <remarks>
    /// This controller did not exist. The burial configuration screen had a "Yard Burial"
    /// button and a "Review" button, both of which opened a modal whose entire body read
    /// "Placeholder - implement request list, approval workflow &amp; compliance checks".
    /// </remarks>
    public class YardBurialApprovalController : Controller
    {
        #region Fields

        /// <summary>
        /// Logger for capturing controller-specific log entries.
        /// </summary>
        private readonly ILogger<YardBurialApprovalController> _logger;

        /// <summary>
        /// Service for performing yard-burial approval business logic.
        /// </summary>
        private readonly IYardBurialApprovalService _approvalService;

        #endregion

        /// <summary>
        /// Initializes a new instance of the <see cref="YardBurialApprovalController"/> class.
        /// </summary>
        /// <param name="approvalService">The service for managing yard-burial requests.</param>
        /// <param name="logger">The logger for recording controller events and errors.</param>
        public YardBurialApprovalController(
            IYardBurialApprovalService approvalService,
            ILogger<YardBurialApprovalController> logger)
        {
            _approvalService = approvalService ?? throw new ArgumentNullException(nameof(approvalService));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        }

        /// <summary>
        /// Shows the requests to bury outside a cemetery, pending ones first.
        /// </summary>
        /// <param name="status">Limit to one status, or null for all of them.</param>
        /// <returns>A view listing the requests.</returns>
        [HttpGet]
        public async Task<IActionResult> Index(eYardBurialApprovalStatus? status = null)
        {
            try
            {
                var approvals = await _approvalService.GetApprovalsAsync(status);

                ViewData["Status"] = status;

                return View(approvals);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to retrieve the yard burial requests.");
                TempData["error"] = "An unexpected error occurred while retrieving yard burial requests.";

                ViewData["Status"] = status;

                return View(Enumerable.Empty<YardBurialApprovalViewModel>());
            }
        }

        /// <summary>
        /// Approves a pending request.
        /// </summary>
        /// <param name="id">The request identifier.</param>
        /// <param name="comments">An optional note from the decision-maker.</param>
        /// <returns>A redirect back to the queue.</returns>
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Approve(Guid id, string comments)
        {
            try
            {
                var response = await _approvalService.ApproveAsync(id, comments);

                if (response.IsError)
                {
                    TempData["error"] = response.ErrorDescription;
                }
                else
                {
                    TempData["success"] = "Yard burial request approved.";
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "An unexpected error occurred while approving request {Id}.", id);
                TempData["error"] = "An unexpected error occurred. Please try again.";
            }

            return RedirectToAction(nameof(Index));
        }

        /// <summary>
        /// Rejects a pending request.
        /// </summary>
        /// <param name="id">The request identifier.</param>
        /// <param name="comments">
        /// The reason for the rejection, which the service requires.
        /// </param>
        /// <returns>A redirect back to the queue.</returns>
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Reject(Guid id, string comments)
        {
            try
            {
                var response = await _approvalService.RejectAsync(id, comments);

                if (response.IsError)
                {
                    TempData["error"] = response.ErrorDescription;
                }
                else
                {
                    TempData["success"] = "Yard burial request rejected. The family should be told why.";
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "An unexpected error occurred while rejecting request {Id}.", id);
                TempData["error"] = "An unexpected error occurred. Please try again.";
            }

            return RedirectToAction(nameof(Index));
        }
    }
}
