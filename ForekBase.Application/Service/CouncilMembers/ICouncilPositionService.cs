// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Purpose:         Configurable council positions, who holds them, and what they carry.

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
    /// Maintains the council positions, the positions members hold, and the responsibilities
    /// that go with either.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Module 03 Phase C: requirements 9, 18, 19, 24, 39 and 40. Kept apart from
    /// <see cref="ITraditionalCouncilMembersService"/> on purpose. That service is about a
    /// person's membership - who they are, whether they are serving, how their standing
    /// changed. This one is about the structure of the council: what positions exist, what
    /// each carries, and who holds what. They are different subjects with different
    /// lifetimes, and the membership service is already the largest in the codebase.
    /// </para>
    /// </remarks>
    public interface ICouncilPositionService
    {
        /// <summary>Lists the configurable positions, in display order.</summary>
        /// <param name="includeRetired">Whether to include positions taken out of use.</param>
        /// <param name="cancellationToken">A token to observe while waiting.</param>
        /// <returns>The positions.</returns>
        Task<IEnumerable<CouncilPositionViewModel>> GetPositionsAsync(
            bool includeRetired = false, CancellationToken cancellationToken = default);

        /// <summary>Creates or corrects a council position.</summary>
        /// <param name="model">The position.</param>
        /// <param name="cancellationToken">A token to observe while waiting.</param>
        /// <returns>A <see cref="ValidationResponse"/> describing the outcome.</returns>
        /// <remarks>
        /// Requirement 9. Changing <c>IsSingleOccupant</c> is the one edit with teeth: it is
        /// denormalised onto every open holding for the uniqueness index to read, so the
        /// change has to reach them all, and turning it <i>on</i> is refused while more than
        /// one member already holds the position.
        /// </remarks>
        Task<ValidationResponse> SavePositionAsync(
            CouncilPositionViewModel model, CancellationToken cancellationToken = default);

        /// <summary>Takes a position out of use, or puts it back.</summary>
        /// <param name="id">The position.</param>
        /// <param name="available">Whether it should be offered for new appointments.</param>
        /// <param name="cancellationToken">A token to observe while waiting.</param>
        /// <returns>A <see cref="ValidationResponse"/> describing the outcome.</returns>
        /// <remarks>
        /// Positions are never deleted. Memberships and history rows refer to them, so
        /// deleting one would make stored records unreadable - the same reason a membership
        /// cannot be deleted either.
        /// </remarks>
        Task<ValidationResponse> SetPositionAvailabilityAsync(
            Guid id, bool available, CancellationToken cancellationToken = default);

        /// <summary>Gives a member an additional or acting position.</summary>
        /// <param name="memberId">The membership.</param>
        /// <param name="positionId">The position.</param>
        /// <param name="isActing">Whether they hold it in an acting capacity.</param>
        /// <param name="heldFrom">When they took it. Defaults to today.</param>
        /// <param name="heldUntil">When it ends. Required for an acting appointment.</param>
        /// <param name="cancellationToken">A token to observe while waiting.</param>
        /// <returns>A <see cref="ValidationResponse"/> describing the outcome.</returns>
        /// <remarks>
        /// Requirements 19, 39 and 40. An acting appointment must carry an end date: acting
        /// without one is simply holding the position, and the distinction is the whole of
        /// requirement 39.
        /// </remarks>
        Task<ValidationResponse> AssignPositionAsync(
            Guid memberId,
            Guid positionId,
            bool isActing,
            DateTime? heldFrom = null,
            DateTime? heldUntil = null,
            CancellationToken cancellationToken = default);

        /// <summary>Ends a position a member holds.</summary>
        /// <param name="holdingId">The holding.</param>
        /// <param name="reason">Why it ended.</param>
        /// <param name="endedOn">When. Defaults to today.</param>
        /// <param name="cancellationToken">A token to observe while waiting.</param>
        /// <returns>A <see cref="ValidationResponse"/> describing the outcome.</returns>
        /// <remarks>
        /// A member's substantive position is not ended here - that is a change of position,
        /// which <see cref="ITraditionalCouncilMembersService.ChangePositionAsync"/> records.
        /// </remarks>
        Task<ValidationResponse> EndHoldingAsync(
            Guid holdingId,
            string reason,
            DateTime? endedOn = null,
            CancellationToken cancellationToken = default);

        /// <summary>Records a responsibility against a position or a member.</summary>
        /// <param name="model">The responsibility.</param>
        /// <param name="positionId">The position it belongs to, if any.</param>
        /// <param name="memberId">The member it belongs to, if any.</param>
        /// <param name="cancellationToken">A token to observe while waiting.</param>
        /// <returns>A <see cref="ValidationResponse"/> describing the outcome.</returns>
        /// <remarks>
        /// Requirements 18 and 24. Exactly one of <paramref name="positionId"/> and
        /// <paramref name="memberId"/> must be given; a check constraint backs it up.
        /// </remarks>
        Task<ValidationResponse> SaveResponsibilityAsync(
            CouncilResponsibilityViewModel model,
            Guid? positionId,
            Guid? memberId,
            CancellationToken cancellationToken = default);

        /// <summary>Ends a responsibility rather than deleting it.</summary>
        /// <param name="id">The responsibility.</param>
        /// <param name="endedOn">When it ended. Defaults to today.</param>
        /// <param name="cancellationToken">A token to observe while waiting.</param>
        /// <returns>A <see cref="ValidationResponse"/> describing the outcome.</returns>
        Task<ValidationResponse> EndResponsibilityAsync(
            Guid id, DateTime? endedOn = null, CancellationToken cancellationToken = default);

        /// <summary>
        /// Returns what a member is answerable for: their positions, and the responsibilities
        /// that come from those positions together with the ones given to them personally.
        /// </summary>
        /// <param name="memberId">The membership.</param>
        /// <param name="cancellationToken">A token to observe while waiting.</param>
        /// <returns>The member's positions and responsibilities.</returns>
        /// <remarks>Requirements 18 and 24, answered as one question.</remarks>
        Task<CouncilMemberResponsibilitiesViewModel> GetMemberResponsibilitiesAsync(
            Guid memberId, CancellationToken cancellationToken = default);

        /// <summary>
        /// Lists acting appointments that have run past their end date.
        /// </summary>
        /// <param name="councilId">The council, or null for every council.</param>
        /// <param name="cancellationToken">A token to observe while waiting.</param>
        /// <returns>The lapsed acting appointments.</returns>
        /// <remarks>
        /// Requirement 40. An acting appointment nobody closed is somebody exercising a
        /// position they are no longer entitled to, which is worth surfacing rather than
        /// leaving to be noticed.
        /// </remarks>
        Task<IEnumerable<CouncilMemberPositionViewModel>> GetLapsedActingAsync(
            Guid? councilId = null, CancellationToken cancellationToken = default);
    }
}
