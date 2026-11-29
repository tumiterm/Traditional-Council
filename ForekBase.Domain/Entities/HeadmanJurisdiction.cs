// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Purpose:         Defines the HeadmanJurisdiction Class

#region Usings
using ForekBase.Domain.Entities.Common;
using Microsoft.EntityFrameworkCore;
using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
#endregion

namespace ForekBase.Domain.Entities
{
    /// <summary>
    /// An area a headman or headwoman is responsible for: a whole village, or one section
    /// within it.
    /// </summary>
    /// <remarks>
    /// <para>
    /// This replaces <c>Village.HeadsmenId</c>, which could hold exactly one headman per
    /// village and so could not express the structure councils actually use. A jurisdiction is
    /// a row, and a headman may have several:
    /// </para>
    /// <list type="bullet">
    /// <item>
    /// <see cref="VillageSectionId"/> <b>null</b> — the headman is responsible for the whole
    /// village. This is the ordinary case for a village small enough to be governed as one.
    /// </item>
    /// <item>
    /// <see cref="VillageSectionId"/> <b>set</b> — the headman is responsible for that section
    /// only, and the village may have other headmen over other sections.
    /// </item>
    /// <item>
    /// Several rows for one headman — they oversee more than one village or section.
    /// </item>
    /// </list>
    /// <para>
    /// A section is never required. The unique index covers all three columns, and SQL Server
    /// treats nulls as equal in a unique index, so it catches the same headman being given the
    /// same whole village twice as well as the same section twice.
    /// </para>
    /// <para>
    /// Nothing restricts how many headmen cover one area. Two headmen over one village, or over
    /// one section, is the council's business — the specification asks for flexibility here,
    /// not for a rule.
    /// </para>
    /// </remarks>
    [Index(nameof(HeadsmanId), nameof(VillageId), nameof(VillageSectionId), IsUnique = true)]
    [Index(nameof(VillageId), nameof(VillageSectionId))]
    [Table("HeadmanJurisdiction", Schema = "MasterData")]
    public class HeadmanJurisdiction : IEntity
    {
        [Key]
        public Guid Id { get; set; }

        [Required]
        public Guid HeadsmanId { get; set; }

        public Headsman Headsman { get; set; }

        /// <summary>
        /// The village the jurisdiction falls in. Always set, even when the jurisdiction is a
        /// section, so that "which villages does this headman cover" is one query.
        /// </summary>
        [Required]
        public Guid VillageId { get; set; }

        public Village Village { get; set; }

        /// <summary>
        /// The section within the village, or null for the whole village.
        /// </summary>
        public Guid? VillageSectionId { get; set; }

        public VillageSection? VillageSection { get; set; }

        /// <summary>When the headman took responsibility for this area.</summary>
        public DateTime AssignedOn { get; set; } = DateTime.UtcNow;

        [StringLength(400)]
        public string? Notes { get; set; }

        #region IEntity

        /// <summary>A display label: the village, and the section where there is one.</summary>
        [StringLength(100)]
        public string Name { get; set; }

        [StringLength(100)]
        public string CreatedBy { get; set; } = "System";

        public DateTime CreatedOn { get; set; } = DateTime.UtcNow;

        [StringLength(100)]
        public string ModifiedBy { get; set; } = "System";

        public DateTime ModifiedOn { get; set; } = DateTime.UtcNow;

        /// <summary>
        /// Set to false when a headman stops covering the area. The row is kept, because who
        /// was responsible for an area and when is the sort of thing a council is asked.
        /// </summary>
        public bool IsActive { get; set; } = true;

        [StringLength(20)]
        public string Version { get; set; } = "1.0.0";
        #endregion
    }
}
