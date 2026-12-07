// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Purpose:         Which committee positions only one person may hold at a time.

#region Usings
using System.Collections.Generic;
using System.Linq;
#endregion

namespace ForekBase.Domain.Entities.Enums
{
    /// <summary>
    /// What is true of a committee position regardless of who holds it.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Module 03 requirement 23. A committee has one chairperson, one deputy chairperson and
    /// one secretary; it has as many ordinary members as it has been given.
    /// </para>
    /// <para>
    /// The same shape as <see cref="CouncilPositionRules"/>, and for the same reason: single
    /// occupancy is guaranteed by a filtered unique index, the filter is built from
    /// <see cref="SingleOccupantOrdinals"/>, and so the rule in code and the rule in the
    /// database are written from one list and cannot drift apart.
    /// </para>
    /// <para>
    /// <b>Within a committee, not within a council.</b> A council may have a dozen committee
    /// chairpersons - one for each committee - and the same member may chair two committees.
    /// What is refused is two current chairpersons of <i>one</i> committee. That is why the
    /// index is keyed on the committee and not on the council, and it is the one place where
    /// a committee position's occupancy rule differs from a council position's.
    /// </para>
    /// </remarks>
    public static class CommitteePositionRules
    {
        /// <summary>The positions only one member may hold on a committee at a time.</summary>
        private static readonly eCommitteePosition[] SingleOccupant =
        {
            eCommitteePosition.Chairperson,
            eCommitteePosition.DeputyChairperson,
            eCommitteePosition.Secretary,
        };

        /// <summary>
        /// Gets the single-occupant committee positions, in the order a committee would list
        /// them.
        /// </summary>
        public static IReadOnlyList<eCommitteePosition> SingleOccupantPositions => SingleOccupant;

        /// <summary>Gets the stored ordinals of the single-occupant positions, ascending.</summary>
        /// <remarks>
        /// The migration's filtered index is written from this, so adding a single-occupant
        /// position means a migration as well as an enum entry - which is the point: a rule
        /// the database does not know is not a rule.
        /// </remarks>
        public static IReadOnlyList<int> SingleOccupantOrdinals
            => SingleOccupant.Select(p => (int)p).OrderBy(o => o).ToList();

        /// <summary>
        /// Returns whether only one member of a committee may hold the position at a time.
        /// </summary>
        /// <param name="position">The position.</param>
        /// <returns><see langword="true"/> where only one member may hold it.</returns>
        public static bool IsSingleOccupant(this eCommitteePosition position)
            => SingleOccupant.Contains(position);
    }
}
