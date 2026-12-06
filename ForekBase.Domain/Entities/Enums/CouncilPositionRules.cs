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
    /// Requirement 9 asks that positions be <i>configurable</i>, which an enum cannot be.
    /// Phase C added the <c>CouncilPosition</c> table and the screen that makes it worth
    /// having, so 9 and 24 are closed. The enum stays because every stored membership holds
    /// its ordinal, and because single occupancy is still guaranteed by a filtered unique
    /// index over that column - a filtered index cannot read another table, so the rule can
    /// only be expressed over values the indexed row carries itself.
    /// </para>
    /// <para>
    /// <see cref="SeededPositions"/> is the bridge: it says which seeded row corresponds to
    /// which enum member, and it is the one list the migration, the startup seeder and the
    /// service all work from, so a council's own additions and the enum cannot drift.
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
        /// Gets the positions seeded into every tenant, in the order a council lists them.
        /// </summary>
        /// <remarks>
        /// <para>
        /// Each entry pairs the configurable row with the enum member a stored membership
        /// holds, which is what <c>CouncilPosition.LegacyOrdinal</c> records. A council may
        /// add positions of its own; those have no ordinal, which is why they can be held as
        /// additional positions but not as a substantive seat.
        /// </para>
        /// <para>
        /// The display order leaves gaps of ten, so a council can slot its own position
        /// between two seeded ones without renumbering anything.
        /// </para>
        /// </remarks>
        public static IReadOnlyList<(eTraditionalCouncilMemberPosition Position, string Name, int DisplayOrder)>
            SeededPositions { get; } = new[]
            {
                (eTraditionalCouncilMemberPosition.Chairperson, "Chairperson", 10),
                (eTraditionalCouncilMemberPosition.DeputyChairperson, "Deputy Chairperson", 20),
                (eTraditionalCouncilMemberPosition.Secretary, "Secretary", 30),
                (eTraditionalCouncilMemberPosition.DeputySecretary, "Deputy Secretary", 40),
                (eTraditionalCouncilMemberPosition.Treasurer, "Treasurer", 50),
                (eTraditionalCouncilMemberPosition.Elder, "Elder", 60),
                (eTraditionalCouncilMemberPosition.Member, "Ordinary Council Member", 70),
            };

        /// <summary>
        /// Returns whether only one member of a council may hold <paramref name="position"/>.
        /// </summary>
        /// <param name="position">The position to ask about.</param>
        /// <returns><c>true</c> when the position admits a single holder.</returns>
        public static bool IsSingleOccupant(this eTraditionalCouncilMemberPosition position)
            => SingleOccupant.Contains(position);
    }
}
