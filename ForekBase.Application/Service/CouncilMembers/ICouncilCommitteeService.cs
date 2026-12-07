// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Purpose:         A council's committees, who sits on them, and in what position.

#region Usings
using ForekBase.Domain.Entities.Common;
using ForekBase.Domain.Entities.ViewModels;
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
#endregion

namespace ForekBase.Application.Service.CouncilMembers
{
    /// <summary>
    /// Maintains a council's committees and subcommittees, and the seats on them.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Module 03 Phase F: requirements 22 and 23, and the committee half of 70. Kept apart from
    /// both the membership service and the position service for the reason the position service
    /// gives: the membership service is about a person's standing on the council, the position
    /// service is about the council's structure of offices, and this is about its committees.
    /// The membership service is already the largest file in the codebase and does not need a
    /// fourth subject.
    /// </para>
    /// <para>
    /// <b>What this service refuses, and why each one is here rather than in the database.</b>
    /// A unique index can say "not twice"; it cannot say "not that member" or "not any more".
    /// So: a member may only sit on a committee of their own council; a member whose membership
    /// has ended may not be given a seat; a disbanded committee takes no new members; a
    /// subcommittee's parent must belong to the same council and may not itself be a
    /// subcommittee; and a seat cannot start before the committee existed. The two filtered
    /// unique indexes handle what they can - one current holder of each single-occupant
    /// position per committee, and one current seat per member per committee.
    /// </para>
    /// </remarks>
    public interface ICouncilCommitteeService
    {
        /// <summary>Lists one council's committees, each with its subcommittees.</summary>
        /// <param name="traditionalCouncilId">The council.</param>
        /// <param name="includeDisbanded">Whether to include committees already disbanded.</param>
        /// <param name="cancellationToken">A token to observe while waiting.</param>
        /// <returns>The committees of the council, parents first.</returns>
        Task<IEnumerable<CouncilCommitteeViewModel>> GetCommitteesAsync(
            Guid traditionalCouncilId,
            bool includeDisbanded = false,
            CancellationToken cancellationToken = default);

        /// <summary>Reads one committee, with its seats and its subcommittees.</summary>
        /// <param name="id">The committee.</param>
        /// <param name="cancellationToken">A token to observe while waiting.</param>
        /// <returns>The committee, or <see langword="null"/> where there is none.</returns>
        Task<CouncilCommitteeViewModel> GetCommitteeAsync(
            Guid id, CancellationToken cancellationToken = default);

        /// <summary>Establishes a committee, or corrects one already established.</summary>
        /// <param name="model">The committee.</param>
        /// <param name="cancellationToken">A token to observe while waiting.</param>
        /// <returns>A <see cref="ValidationResponse"/> describing the outcome.</returns>
        /// <remarks>Requirement 22.</remarks>
        Task<ValidationResponse> SaveCommitteeAsync(
            CouncilCommitteeViewModel model, CancellationToken cancellationToken = default);

        /// <summary>Disbands a committee, or reverses a disbanding.</summary>
        /// <param name="id">The committee.</param>
        /// <param name="disbandedOn">The date it was disbanded, or null to reverse.</param>
        /// <param name="reason">Why it was disbanded.</param>
        /// <param name="cancellationToken">A token to observe while waiting.</param>
        /// <returns>A <see cref="ValidationResponse"/> describing the outcome.</returns>
        /// <remarks>
        /// Disbanding closes every seat still open on the committee, with the same date and
        /// reason. A committee that no longer exists cannot still have members sitting on it,
        /// and leaving those seats open is how a member's profile ends up listing a body that
        /// was dissolved years ago as a current duty.
        /// </remarks>
        Task<ValidationResponse> DisbandCommitteeAsync(
            Guid id,
            DateTime? disbandedOn,
            string reason = null,
            CancellationToken cancellationToken = default);

        /// <summary>Gives a council member a seat on a committee.</summary>
        /// <param name="model">The seat.</param>
        /// <param name="cancellationToken">A token to observe while waiting.</param>
        /// <returns>A <see cref="ValidationResponse"/> describing the outcome.</returns>
        /// <remarks>Requirements 22 and 23.</remarks>
        Task<ValidationResponse> AssignSeatAsync(
            CouncilCommitteeSeatViewModel model, CancellationToken cancellationToken = default);

        /// <summary>Ends a seat on a committee.</summary>
        /// <param name="id">The seat.</param>
        /// <param name="servedUntil">The date the member left it.</param>
        /// <param name="reason">Why they left.</param>
        /// <param name="cancellationToken">A token to observe while waiting.</param>
        /// <returns>A <see cref="ValidationResponse"/> describing the outcome.</returns>
        Task<ValidationResponse> EndSeatAsync(
            Guid id,
            DateTime servedUntil,
            string reason,
            CancellationToken cancellationToken = default);

        /// <summary>Lists the committees one member sits on, or has sat on.</summary>
        /// <param name="traditionalCouncilMemberId">The membership.</param>
        /// <param name="cancellationToken">A token to observe while waiting.</param>
        /// <returns>The member's committee seats, current ones first.</returns>
        /// <remarks>Requirement 70's committee half.</remarks>
        Task<IEnumerable<CouncilMemberCommitteeViewModel>> GetMemberCommitteesAsync(
            Guid traditionalCouncilMemberId, CancellationToken cancellationToken = default);
    }
}
