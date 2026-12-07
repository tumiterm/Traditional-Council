// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Purpose:         Defines the VillageSection Class

#region Usings
using ForekBase.Domain.Entities.Common;
using ForekBase.Domain.Entities.Enums;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
#endregion

namespace ForekBase.Domain.Entities
{
    /// <summary>
    /// A subdivision of a village in the traditional structure — a section, a traditional ward,
    /// a zone, whatever the council calls it.
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>This is not <see cref="Ward"/>.</b> That one is a municipal electoral ward: it hangs
    /// off <see cref="Municipality"/>, its boundaries are drawn by the municipality, and a
    /// traditional subdivision does not necessarily share them. The two are deliberately
    /// separate entities and a plot can sit in one of each.
    /// </para>
    /// <para>
    /// A village may have no sections at all. Where a village is small enough to be governed as
    /// a whole, its headman is assigned to the village directly and no section is created —
    /// which is why <see cref="HeadmanJurisdiction.VillageSectionId"/> is nullable.
    /// </para>
    /// </remarks>
    [Index(nameof(VillageId), nameof(Name), IsUnique = true)]
    [Table("VillageSection", Schema = "MasterData")]
    public class VillageSection : IEntity
    {
        [Key]
        public Guid Id { get; set; }

        [Required]
        public Guid VillageId { get; set; }

        public Village Village { get; set; }

        /// <summary>
        /// The traditional council this section belongs to, derived from <see cref="VillageId"/>.
        /// </summary>
        /// <remarks>
        /// Phase H, and a denormalisation for the same reason
        /// <see cref="CommunityMember.TraditionalCouncilId"/> is one: the council query filter
        /// has to read a column on the row, and reaching it through the required village
        /// navigation would make the scoping a side effect of an inner join. Stamped centrally
        /// by <c>ApplicationDbContext.StampCouncilFromVillage</c>; never set by a caller.
        /// </remarks>
        public Guid TraditionalCouncilId { get; set; }

        /// <summary>
        /// What the council calls this subdivision — a section, a traditional ward, a zone.
        /// The label varies by customary governance structure, so it is recorded rather than
        /// assumed.
        /// </summary>
        public eVillageSectionType SectionType { get; set; } = eVillageSectionType.Section;

        /// <summary>
        /// The subdivision's name or number, unique within its village: "Section B",
        /// "Ward 3", "Emfuleni".
        /// </summary>
        [Required]
        [StringLength(100)]
        public string SectionName { get; set; }

        /// <summary>A short code, where the council uses one.</summary>
        [StringLength(20)]
        public string? Code { get; set; }

        [StringLength(300)]
        public string? Description { get; set; }

        /// <summary>
        /// The headmen whose jurisdiction covers this section. More than one is allowed: the
        /// council decides its own structure.
        /// </summary>
        public ICollection<HeadmanJurisdiction> Jurisdictions { get; set; } = new List<HeadmanJurisdiction>();

        #region IEntity

        /// <summary>A display label, kept in step with the section name.</summary>
        [StringLength(100)]
        public string Name { get; set; }

        [StringLength(100)]
        public string CreatedBy { get; set; } = "System";

        public DateTime CreatedOn { get; set; } = DateTime.UtcNow;

        [StringLength(100)]
        public string ModifiedBy { get; set; } = "System";

        public DateTime ModifiedOn { get; set; } = DateTime.UtcNow;

        public bool IsActive { get; set; } = true;

        [StringLength(20)]
        public string Version { get; set; } = "1.0.0";
        #endregion
    }
}
