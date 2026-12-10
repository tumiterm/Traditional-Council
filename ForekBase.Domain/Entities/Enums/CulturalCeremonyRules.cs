// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Purpose:         The standard list of cultural ceremonies every council starts with.

#region Usings
using System.Collections.Generic;
#endregion

namespace ForekBase.Domain.Entities.Enums
{
    /// <summary>
    /// The ceremonies a council's register starts with, before it adds its own.
    /// </summary>
    /// <remarks>
    /// <para>
    /// A ceremony type used to be a member of <see cref="eCulturalCeremonyType"/>, which meant
    /// adding one needed a code change, a migration-free but still a deployed build, and a
    /// renumbering risk - the ordinals are what the stored rows hold. It also meant the list
    /// was whatever one person had thought of: it carried a public holiday
    /// (<c>BasothoMoshoeshoeDay</c>), a dance style (<c>XigubuXibelani</c>) and a catch-all for
    /// two peoples (<c>SanKhoiTraditionalCeremonies</c>) beside actual ceremonies, while
    /// Umgidi - the welcome home after initiation, which the register next door exists for -
    /// was missing, and so were Intonjane, Imbeleko, Ukubuyisa, lobola and the communal work
    /// party. The gap was found by trying to register a Letsema and discovering that the only
    /// type that fitted was <c>Other</c>.
    /// </para>
    /// <para>
    /// This is the same shape <see cref="CouncilPositionRules.SeededPositions"/> established
    /// for council positions, for the same reason: the migration, the startup seeder and the
    /// service all read this one list, so a council's own additions and the seeded rows cannot
    /// drift. <see cref="SeededCeremonies"/> pairs each seeded row with the enum member a
    /// stored event held, which is what <c>CulturalCeremonyType.LegacyOrdinal</c> records.
    /// </para>
    /// <para>
    /// The enum stays in the code. It is no longer a column - an event now points at a row -
    /// but it is the identity of the sixteen rows that existed before, and the migration that
    /// moved events over has to be readable, re-runnable and auditable against it.
    /// </para>
    /// <para>
    /// A seeded row has <c>IsSystem</c> set and cannot be deleted, because stored events refer
    /// to it. A council that does not hold a ceremony retires it instead, which takes it out of
    /// the picker and leaves the events that already name it alone. The display order leaves
    /// gaps of ten so a council can slot its own ceremony between two seeded ones without
    /// renumbering anything.
    /// </para>
    /// <para>
    /// The list is national, not regional. A council in QwaQwa does not hold the same ceremonies
    /// as one in Venda, and neither this file nor a dropdown should be deciding which: that is
    /// what retiring a row and adding your own are for.
    /// </para>
    /// </remarks>
    public static class CulturalCeremonyRules
    {
        /// <summary>
        /// A ceremony in the standard list: its name, where it sorts, and the enum member it
        /// replaced where it replaced one.
        /// </summary>
        /// <param name="Name">The name as a council reads it.</param>
        /// <param name="DisplayOrder">Where it sorts in the picker.</param>
        /// <param name="Legacy">
        /// The enum member a stored event held, or <see langword="null"/> for a ceremony that
        /// was missing from the enum altogether.
        /// </param>
        /// <param name="Description">What the ceremony is, for somebody who does not know.</param>
        public readonly record struct SeededCeremony(
            string Name,
            int DisplayOrder,
            eCulturalCeremonyType? Legacy,
            string Description);

        /// <summary>
        /// Gets the ceremonies seeded into every tenant, in the order a council lists them.
        /// </summary>
        /// <remarks>
        /// Every member of <see cref="eCulturalCeremonyType"/> appears here exactly once, so
        /// that no stored event is left without a row to point at. The seven with a null
        /// <c>Legacy</c> are the ones the enum never had.
        /// </remarks>
        public static IReadOnlyList<SeededCeremony> SeededCeremonies { get; } = new[]
        {
            new SeededCeremony(
                "Initiation (Ulwaluko / Lebollo)", 10, eCulturalCeremonyType.Initiation,
                "The initiation of young men. The school, the initiates and the outcome of a "
                + "season are kept in the initiation register, not here."),

            new SeededCeremony(
                "Umgidi (Welcome Home After Initiation)", 20, null,
                "The feast at which a young man is welcomed home from initiation and received "
                + "as a man."),

            new SeededCeremony(
                "Intonjane (Girls' Initiation)", 30, null,
                "The initiation and seclusion of a young woman."),

            new SeededCeremony(
                "Umhlanga (Reed Dance)", 40, eCulturalCeremonyType.Umhlanga,
                "The reed dance, at which maidens present reeds to the king or the chief."),

            new SeededCeremony(
                "uMemulo (Coming of Age)", 50, eCulturalCeremonyType.uMemulo,
                "The coming of age of a young woman, held when she turns twenty-one."),

            new SeededCeremony(
                "Imbeleko (Introducing a Newborn)", 60, null,
                "The ceremony at which a newborn child is introduced to the ancestors and "
                + "given a name."),

            new SeededCeremony(
                "Lobola Negotiations", 70, null,
                "The negotiation between two families before a marriage."),

            new SeededCeremony(
                "Traditional Wedding", 80, eCulturalCeremonyType.Wedding,
                "A marriage conducted under customary law."),

            new SeededCeremony(
                "Ukubuyisa (Bringing the Spirit Home)", 90, null,
                "The ceremony at which the spirit of somebody who has died is brought home, "
                + "held a year or more after the burial."),

            new SeededCeremony(
                "Memorial (Unveiling of a Tombstone)", 100, eCulturalCeremonyType.Memorial,
                "A memorial gathering, commonly the unveiling of a tombstone."),

            new SeededCeremony(
                "Umkhosi Wokweshwama (First Fruits)", 110,
                eCulturalCeremonyType.UmkhosiWokweshwama,
                "The first-fruits ceremony, at which the king tastes the new harvest before "
                + "the nation may."),

            new SeededCeremony(
                "Incwala (First Fruits, Eswatini)", 120, eCulturalCeremonyType.Incwala,
                "The Eswatini first-fruits ceremony. Kept because events already name it; it "
                + "is the same occasion as Umkhosi Wokweshwama under another nation's name."),

            new SeededCeremony(
                "Harvest Celebration", 130, eCulturalCeremonyType.HarvestCelebration,
                "A celebration held when the harvest is in."),

            new SeededCeremony(
                "Letsema (Communal Work Party)", 140, null,
                "The communal work party, at which a village works one family's fields or "
                + "builds together."),

            new SeededCeremony(
                "Mokete wa Pula (Rainmaking)", 150, null,
                "The ceremony held to ask for rain."),

            new SeededCeremony(
                "Domba (Python Dance)", 160, eCulturalCeremonyType.DombaDance,
                "The python dance that closes the Venda initiation of young women."),

            new SeededCeremony(
                "Xigubu / Xibelani Dance", 170, eCulturalCeremonyType.XigubuXibelani,
                "A dance rather than a ceremony in itself, and kept because events already "
                + "name it. Retire it if your council records the occasion instead."),

            new SeededCeremony(
                "San and Khoi Ceremony", 180,
                eCulturalCeremonyType.SanKhoiTraditionalCeremonies,
                "A catch-all the enum carried for two peoples' ceremonies rather than a "
                + "ceremony. Kept because events already name it; add the particular ceremony "
                + "your council holds and retire this."),

            new SeededCeremony(
                "Moshoeshoe Day", 190, eCulturalCeremonyType.BasothoMoshoeshoeDay,
                "A commemoration rather than a customary ceremony, and kept because events "
                + "already name it."),

            new SeededCeremony(
                "Royal Installation", 200, eCulturalCeremonyType.RoyalInstallation,
                "The installation of a chief or a king."),

            new SeededCeremony(
                "Clan Meeting (Imbizo / Pitso)", 210, eCulturalCeremonyType.ClanMeeting,
                "A called gathering of the clan or the community."),

            new SeededCeremony(
                "Conflict Resolution Hearing", 220, eCulturalCeremonyType.ConflictResolution,
                "A hearing held to settle a dispute under customary law."),

            new SeededCeremony(
                "Other", 999, eCulturalCeremonyType.Other,
                "Anything the list does not name. If your council uses this often, add the "
                + "ceremony itself instead - that is what the list is for."),
        };
    }
}
