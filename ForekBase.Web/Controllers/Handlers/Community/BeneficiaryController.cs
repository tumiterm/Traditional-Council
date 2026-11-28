// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Created By:      IF Oliphant (on IFOliphantPC)
// Created Date:    05/Sept/2025 14:14 PM
// Purpose:         Defines the BeneficiaryController Class

#region Usings
using ForekBase.Application.Service.Community;
using ForekBase.Domain.Entities.ViewModels;
using Microsoft.AspNetCore.Mvc;
#endregion

namespace ForekBase.Web.Controllers.Handlers.Community
{
    /// <summary>
    /// Manages the beneficiaries nominated by a community member.
    /// </summary>
    /// <remarks>
    /// Beneficiaries are captured and listed from the community member's details page; this
    /// controller has no views of its own. Every action therefore redirects back to that page
    /// or answers with JSON.
    /// <para>
    /// That matters because every path here previously ended in <c>View(beneficiaryViewModel)</c>
    /// — including the success path — and there is no <c>Views/Beneficiary</c> folder. So
    /// adding a beneficiary always ended in a view-not-found error, even when the record had
    /// been saved perfectly well.
    /// </para>
    /// </remarks>
    public class BeneficiaryController : Controller
    {
        #region Private Fields

        private readonly IBeneficiaryService _beneficiaryService;
        private readonly ILogger<BeneficiaryController> _logger;

        #endregion

        /// <summary>
        /// Initializes a new instance of the <see cref="BeneficiaryController"/> class.
        /// </summary>
        /// <param name="beneficiaryService">Service for beneficiary operations.</param>
        /// <param name="logger">Logger for controller events.</param>
        /// <exception cref="ArgumentNullException">Thrown if any argument is null.</exception>
        public BeneficiaryController(IBeneficiaryService beneficiaryService, ILogger<BeneficiaryController> logger)
        {
            _beneficiaryService = beneficiaryService ?? throw new ArgumentNullException(nameof(beneficiaryService));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        }

        /// <summary>
        /// Nominates a beneficiary for a community member.
        /// </summary>
        /// <param name="beneficiaryViewModel">The beneficiary's details.</param>
        /// <returns>A redirect back to the member's details page.</returns>
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddBeneficiary(BeneficiaryViewModel beneficiaryViewModel)
        {
            // Guard clauses here used to throw for an empty member id, turning a form mistake
            // into a 500 before validation had a chance to report it.
            if (beneficiaryViewModel == null || beneficiaryViewModel.CommunityMemberId == Guid.Empty)
            {
                _logger.LogWarning("{Action} received no community member.", nameof(AddBeneficiary));
                TempData["error"] = "A community member must be selected before adding a beneficiary.";
                return RedirectToAction("SearchCommunityMember", "CommunityMember");
            }

            var memberId = beneficiaryViewModel.CommunityMemberId;

            if (!ModelState.IsValid)
            {
                var errors = ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage);
                _logger.LogWarning("Validation failed adding a beneficiary: {Errors}", string.Join(" | ", errors));
                TempData["error"] = string.Join(" ", errors.Take(3));
                return BackToMember(memberId);
            }

            var response = await _beneficiaryService.AddBeneficiaryAsync(beneficiaryViewModel);

            if (response.IsError)
            {
                // Reported response.Message before, which the service usually leaves null, so
                // the user saw an empty error.
                _logger.LogInformation("Could not add beneficiary: {Error}", response.ErrorDescription);
                TempData["error"] = response.ErrorDescription ?? "Unable to add the beneficiary.";
                return BackToMember(memberId);
            }

            TempData["success"] = "Beneficiary added.";
            return BackToMember(memberId);
        }

        /// <summary>
        /// Removes a beneficiary from a member's nominations.
        /// </summary>
        /// <param name="id">The beneficiary to remove.</param>
        /// <param name="memberId">The member to return to.</param>
        /// <returns>A redirect back to the member's details page.</returns>
        /// <remarks>
        /// There was no way to remove a beneficiary at all, so a mistyped nomination was
        /// permanent and still counted towards the member's allocated share.
        /// </remarks>
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RemoveBeneficiary(Guid id, Guid memberId)
        {
            if (id == Guid.Empty)
            {
                TempData["error"] = "No beneficiary was specified.";
                return BackToMember(memberId);
            }

            var response = await _beneficiaryService.RemoveBeneficiaryAsync(id);

            TempData[response.IsError ? "error" : "success"] =
                response.IsError
                    ? response.ErrorDescription ?? "Unable to remove the beneficiary."
                    : "Beneficiary removed.";

            return BackToMember(memberId);
        }

        /// <summary>
        /// Returns a member's beneficiaries as JSON, for the panel on the details page.
        /// </summary>
        /// <param name="memberId">The nominating member.</param>
        /// <returns>The member's beneficiaries and their share summary.</returns>
        /// <remarks>
        /// The payload now carries the beneficiary id, the relationship and the share summary.
        /// It previously returned only first name, surname and share, so the panel had no way
        /// to offer removal and no way to show how much of the estate was still unallocated.
        /// The cascade of catch blocks is gone with the exceptions the service used to throw
        /// for ordinary outcomes.
        /// </remarks>
        [HttpGet]
        public async Task<IActionResult> BeneficiaryList(Guid memberId)
        {
            if (memberId == Guid.Empty)
            {
                _logger.LogWarning("BeneficiaryList called with an empty member id.");
                return BadRequest(new { error = "A community member must be specified." });
            }

            var beneficiaries = await _beneficiaryService.GetBeneficiariesByMainMemberIdAsync(memberId);
            var (allocated, remaining) = await _beneficiaryService.GetShareSummaryAsync(memberId);

            return Json(new
            {
                allocated,
                remaining,
                items = beneficiaries.Select(b => new
                {
                    id = b.Id,
                    name = b.FirstName,
                    lastName = b.LastName,
                    relationship = b.Relationship.ToString(),
                    percentageShare = b.PercentageShare,
                    isPrimary = b.IsPrimary,
                    contactNumber = b.ContactNumber,
                }),
            });
        }

        #region Private

        /// <summary>
        /// Redirects to the community member's details page, where beneficiaries are managed.
        /// </summary>
        /// <param name="memberId">The member to return to.</param>
        private IActionResult BackToMember(Guid memberId)
            => memberId == Guid.Empty
                ? RedirectToAction("SearchCommunityMember", "CommunityMember")
                : RedirectToAction("GetCommunityMember", "CommunityMember", new { id = memberId });

        #endregion
    }
}
