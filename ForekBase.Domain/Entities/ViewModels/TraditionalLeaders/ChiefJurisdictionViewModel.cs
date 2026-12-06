// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Purpose:         What a senior traditional leader is actually in charge of.

#region Usings
using System;
using System.Collections.Generic;
using System.Linq;
#endregion

namespace ForekBase.Domain.Entities.ViewModels
{
    /// <summary>
    /// A senior traditional leader's jurisdiction: the council they lead and everything
    /// beneath it.
    /// </summary>
    /// <remarks>
    /// Requirements 20, 22, 24, 25, 28 and 32. A chief has no jurisdiction of their own —
    /// it is the council's, held through <c>TraditionalCouncil.ChiefId</c>, and the chain
    /// below it (villages, sections, headman jurisdictions) was already in place. This is a
    /// projection over relationships that exist, not new structure.
    /// <para>
    /// What this does <b>not</b> do is scope anything to the signed-in chief. That is
    /// requirement 80/93/94, the row-level authorisation gap now recorded against four
    /// modules. Until it exists, a user with this page sees any leader's jurisdiction.
    /// </para>
    /// </remarks>
    public record ChiefJurisdictionViewModel
    {
        /// <summary>The leader whose jurisdiction this is.</summary>
        public Guid ChiefId { get; set; }

        /// <summary>The leader's display name.</summary>
        public string ChiefName { get; set; }

        /// <summary>
        /// The council whose leadership position this leader holds, or null if they hold
        /// none — either because they have left office or because they were never installed.
        /// </summary>
        public Guid? TraditionalCouncilId { get; set; }

        /// <summary>The council's name, where there is one.</summary>
        public string TraditionalCouncilName { get; set; }

        /// <summary>The villages under the council.</summary>
        public IReadOnlyList<JurisdictionVillageViewModel> Villages { get; set; }
            = new List<JurisdictionVillageViewModel>();

        /// <summary>The headmen serving under this leader.</summary>
        public IReadOnlyList<JurisdictionHeadmanViewModel> Headmen { get; set; }
            = new List<JurisdictionHeadmanViewModel>();

        /// <summary>Gets the number of villages in the jurisdiction. Requirement 21.</summary>
        public int VillageCount => Villages.Count;

        /// <summary>
        /// Gets the number of traditional wards and sections across every village.
        /// Requirement 22.
        /// </summary>
        public int SectionCount => Villages.Sum(v => v.SectionCount);

        /// <summary>
        /// Gets the villages with no headman assigned. Requirement 24: a village needs no
        /// headman, and the council has to be able to see which ones have none.
        /// </summary>
        public IEnumerable<JurisdictionVillageViewModel> VillagesWithoutAHeadman
            => Villages.Where(v => v.HeadmanCount == 0);
    }

    /// <summary>One village in a leader's jurisdiction.</summary>
    public record JurisdictionVillageViewModel
    {
        /// <summary>The village's identifier.</summary>
        public Guid Id { get; set; }

        /// <summary>The village's name.</summary>
        public string Name { get; set; }

        /// <summary>How many sections and traditional wards it is divided into.</summary>
        public int SectionCount { get; set; }

        /// <summary>How many of those sections are traditional wards specifically.</summary>
        public int TraditionalWardCount { get; set; }

        /// <summary>How many headmen hold a jurisdiction in this village.</summary>
        public int HeadmanCount { get; set; }
    }

    /// <summary>One headman serving under a leader.</summary>
    public record JurisdictionHeadmanViewModel
    {
        /// <summary>The headman's identifier.</summary>
        public Guid Id { get; set; }

        /// <summary>The headman's display name.</summary>
        public string Name { get; set; }

        /// <summary>Where they stand: active, retired and so on.</summary>
        public string Standing { get; set; }

        /// <summary>The villages they hold a jurisdiction in, named.</summary>
        public IReadOnlyList<string> Villages { get; set; } = new List<string>();
    }

    /// <summary>
    /// One line of a leadership position's history.
    /// </summary>
    /// <remarks>Requirements 27 and 74.</remarks>
    public record CouncilLeadershipEntryViewModel
    {
        /// <summary>When the change took effect.</summary>
        public DateTime On { get; set; }

        /// <summary>What happened: vacated, installed or a handover.</summary>
        public string What { get; set; }

        /// <summary>The leader who left, where there was one.</summary>
        public string OutgoingChiefName { get; set; }

        /// <summary>The leader who took the position, where there was one.</summary>
        public string IncomingChiefName { get; set; }

        /// <summary>Why, where a reason was recorded.</summary>
        public string Reason { get; set; }

        /// <summary>Who recorded it.</summary>
        public string RecordedBy { get; set; }
    }
}
