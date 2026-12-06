// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Purpose:         Declares the Council Composition Compliance Service

#region Usings
using ForekBase.Domain.Entities.Common;
using ForekBase.Domain.Entities.ViewModels;
using System;
using System.Threading;
using System.Threading.Tasks;
#endregion

namespace ForekBase.Application.Service.CouncilMembers
{
    /// <summary>
    /// Records what a council's composition is required to look like, and reports where its
    /// composition does not show those requirements being met.
    /// </summary>
    /// <remarks>
    /// Requirement 67. Kept apart from <see cref="ITraditionalCouncilMembersService"/>
    /// deliberately: that service counts the council, and this one judges the counts against a
    /// recorded rule. It takes the composition as an argument rather than querying the members
    /// itself, so there is exactly one place in the system that knows how to count a council
    /// and the two can never drift apart — which is the same reasoning that put Phase D's
    /// pickers in the service that validates them.
    /// </remarks>
    public interface ICouncilComplianceService
    {
        /// <summary>
        /// Gets the composition requirements recorded for a council, for display or editing.
        /// </summary>
        /// <param name="traditionalCouncilId">The council.</param>
        /// <param name="cancellationToken">Cancels the request.</param>
        /// <returns>
        /// The requirements in force, or a blank model carrying only the council where none
        /// are recorded. Never null for a council that exists, so the maintenance screen always
        /// has something to bind to; null when the council does not exist.
        /// </returns>
        Task<CouncilCompositionRuleViewModel> GetRuleAsync(
            Guid traditionalCouncilId, CancellationToken cancellationToken = default);

        /// <summary>
        /// Records or amends a council's composition requirements.
        /// </summary>
        /// <param name="model">The requirements as captured.</param>
        /// <param name="cancellationToken">Cancels the request.</param>
        /// <returns>The outcome, carrying a message naming what was refused.</returns>
        Task<ValidationResponse> SaveRuleAsync(
            CouncilCompositionRuleViewModel model, CancellationToken cancellationToken = default);

        /// <summary>
        /// Withdraws a council's composition requirements, leaving the record of them.
        /// </summary>
        /// <param name="traditionalCouncilId">The council.</param>
        /// <param name="cancellationToken">Cancels the request.</param>
        /// <returns>The outcome.</returns>
        /// <remarks>
        /// Deactivates rather than deletes, so what the council was held to last year can still
        /// be read, and so the filtered unique index lets a replacement determination be
        /// recorded afterwards.
        /// </remarks>
        Task<ValidationResponse> WithdrawRuleAsync(
            Guid traditionalCouncilId, CancellationToken cancellationToken = default);

        /// <summary>
        /// Reports where a council's composition does not show its recorded requirements being
        /// met.
        /// </summary>
        /// <param name="composition">
        /// The council's composition, as counted by the membership service.
        /// </param>
        /// <param name="cancellationToken">Cancels the request.</param>
        /// <returns>
        /// The findings, the checks that could not be run and why, or null when no composition
        /// was supplied.
        /// </returns>
        /// <remarks>
        /// A council with no requirements recorded produces no findings and is **not** reported
        /// compliant: <see cref="CouncilComplianceViewModel.HasRequirements"/> says so
        /// separately, because a clean screen for a council nobody has set requirements for
        /// would be the most misleading thing this feature could show.
        /// </remarks>
        Task<CouncilComplianceViewModel> GetComplianceAsync(
            CouncilCompositionViewModel composition, CancellationToken cancellationToken = default);
    }
}
