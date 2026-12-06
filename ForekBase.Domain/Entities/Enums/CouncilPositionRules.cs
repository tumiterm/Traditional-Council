// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Purpose:         Which council positions only one person may hold at a time.

#region Usings
using System.Collections.Generic;
using System.Linq;
#endregion

namespace ForekBase.Domain.Entities.Enums
{
    /// <summary>
    /// What is true of a council position regardless of who holds it.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Module 03 requirement 20 - prevent conflicting appointments to positions only one
    /// individual may occupy at a time - needs to know which positions those are. A council
    /// has one chairperson, one deputy chairperson, one secretary, one deputy secretary and
    /// one treasurer; it has as many ordinary members and elders as it has appointed.
    /// </para>
    /// <para>
    /// Requirement 9 asks that positions be <i>configurable</i>, which an enum cannot be. A
    /// <c>CouncilPosition</c> table would close 9, 20 and 24 together and is the right answer
    /// eventually; it is deliberately not this slice, because without a screen to edit it a
    /// table is no more configurable to a council than this is, and its real payoff is
    /// requirement 24 (responsibilities per position), which belongs to the next phase. The
    /// single-occupancy rule is needed now, so it lives here, in one place, rather than being
    /// restated by the service, the index and the view.
    /// </para>
    /// <para>
    /// The database enforces the same rule through a filtered unique index, whose filter is
    /// built from <see cref="SingleOccupantOrdinals"/> so the two cannot drift apart.
    /// </para>
    /// </remarks>
    public static class CouncilPositionRules
    {
        /// <summary>The positions only one member may hold on a council at a time.</summary>
        private static readonly eTraditionalCouncilMemberPosition[] SingleOccupant =
        {
            eTraditionalCouncilMemberPosition.Chairperson,
            eTraditionalCouncilMemberPosition.DeputyChairperson,
            eTraditionalCouncilMemberPosition.Secretary,
            eTraditionalCouncilMemberPosition.DeputySecretary,
            eTraditionalCouncilMemberPosition.Treasurer,
        };

        /// <summary>
        /// Gets the single-occupant positions, in the order a council would list them.
        /// </summary>
        public static IReadOnlyList<eTraditionalCouncilMemberPosition> SingleOccupantPositions
            => SingleOccupant;

        /// <summary>
        /// Gets the stored ordinals of the single-occupant positions, ascending.
        /// </summary>
        /// <remarks>
        /// Used to build the filtered unique index. Ordinals, not names, because that is what
        /// the column holds.
        /// </remarks>
        public static IReadOnlyList<int> SingleOccupantOrdinals
            => SingleOccupant.Select(p => (int)p).OrderBy(o => o).ToList();

        /// <summary>
        /// Returns whether only one member of a council may hold <paramref name="position"/>.
        /// </summary>
        /// <param name="position">The position to ask about.</param>
        /// <returns><c>true</c> when the position admits a single holder.</returns>
        public static bool IsSingleOccupant(this eTraditionalCouncilMemberPosition position)
            => SingleOccupant.Contains(position);
    }
}
