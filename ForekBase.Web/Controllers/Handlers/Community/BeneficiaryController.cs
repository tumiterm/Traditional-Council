// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Created By:      IF Oliphant (on IFOliphantPC)
// Created Date:    05/Sept/2025 14:14 PM
// Purpose:         Defines the BeneficiaryController Class

#region Usings
using ForekBase.Application.Common.GuardClauses;
using ForekBase.Application.Service.Community;
using ForekBase.Domain.Entities.ViewModels;
using Microsoft.AspNetCore.Mvc;
#endregion

namespace ForekBase.Web.Controllers.Handlers.Community
{
    /// <summary>
    /// Controller responsible for handling beneficiaries-related operations,
    /// including creating, searching, and retrieving beneficiaries.
    /// </summary>
    public class BeneficiaryController : Controller
    {
        #region Private Fields
        private readonly IBeneficiaryService _context;
        private readonly IHttpContextAccessor _contextAccessor;
        private readonly ILogger<BeneficiaryController> _logger;
        #endregion

        /// <summary>
        /// Initializes a new instance of the <see cref="BeneficiaryController"/> class.
        /// </summary>
        /// <param name="context">Service for managing beneficiary-related operations.</param>
        /// <param name="contextAccessor">Provides access to the current HTTP context.</param>
        /// <param name="logger">Logger instance for logging beneficiary controller events.</param>
        public BeneficiaryController(IBeneficiaryService context, IHttpContextAccessor contextAccessor, ILogger<BeneficiaryController> logger)
        {
            _context = context;
            _contextAccessor = contextAccessor;
            _logger = logger;
        }

        /// <summary>
        /// Handles the submission of the beneficiary member registration form.
        /// Validates the model, logs errors, and attempts to register the member.
        /// </summary>
        /// <param name="beneficiaryViewModel">The beneficiary data submitted by the form.</param>
        /// <returns>
        /// Redirects to the list of members on success, or returns the same view with validation errors or error messages.
        /// </returns>
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddBeneficiary(BeneficiaryViewModel beneficiaryViewModel)
        {
            Guard.AgainstNull(beneficiaryViewModel, nameof(beneficiaryViewModel));
            Guard.AgainstEmptyGuid(beneficiaryViewModel.CommunityMemberId, nameof(beneficiaryViewModel.CommunityMemberId));

            if (!ModelState.IsValid)
            {
                var errors = ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage);
                _logger.LogError("Validation failed for adding a beneficiary. Errors: {Errors}", string.Join(", ", errors));
                TempData["error"] = "Error: Validation Error";
                return View(beneficiaryViewModel);
            }

            try
            {
                var response = await _context.AddBeneficiaryAsync(beneficiaryViewModel);

                if (response.IsError)
                {
                    TempData["error"] = response.Message;
                    ModelState.AddModelError(string.Empty, response.ErrorDescription ?? "An error occurred while registering the beneficiary.");
                    return View(beneficiaryViewModel);
                }

                TempData["success"] = "Beneficiary successfully added!";
                return View(beneficiaryViewModel);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "An error occurred while registering the beneficiary.");
                TempData["error"] = "An unexpected error occurred. Please try again later.";
                return View(beneficiaryViewModel);
            }
        }

        /// <summary>
        /// Retrieves and displays a list of all beneficiaries.
        /// </summary>
        /// <returns>A view containing the list of beneficiaries.</returns>
        public async Task<IActionResult> BeneficiaryList(Guid memberId)
        {
            if (memberId == Guid.Empty)
            {
                _logger.LogWarning("BeneficiaryList called with empty memberId.");
                return BadRequest(new { error = "Member ID cannot be empty." });
            }

            try
            {
                var beneficiaries = await _context.GetBeneficiariesByMainMemberIdAsync(memberId);

                var result = beneficiaries.Select(b => new
                {
                    name = b.FirstName,
                    lastName = b.LastName,
                    percentageShare = b.PercentageShare
                }).ToList();

                _logger.LogInformation("Successfully retrieved {Count} beneficiaries for MemberId {MemberId}.", result.Count, memberId);
                return Json(result);
            }
            catch (ArgumentException ex)
            {
                _logger.LogWarning(ex, "Invalid memberId provided: {MemberId}", memberId);
                return BadRequest(new { error = ex.Message });
            }
            catch (KeyNotFoundException ex)
            {
                _logger.LogWarning(ex, "Main member not found for ID: {MemberId}", memberId);
                return NotFound(new { error = "Community member not found." });
            }
            catch (InvalidOperationException ex)
            {
                _logger.LogError(ex, "Mapping error while retrieving beneficiaries for MemberId {MemberId}", memberId);
                return StatusCode(500, new { error = "Failed to process beneficiary data." });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Unexpected error while retrieving beneficiaries for MemberId {MemberId}", memberId);
                return StatusCode(500, new { error = "An unexpected error occurred." });
            }
        }
    }
}
