// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Created By:      IF Oliphant (on IFOliphantPC)
// Created Date:    15/12/2025 12:26 PM
// Purpose:         Defines the DeathReport Class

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
    /// Represents a reported death of a community member.
    /// </summary>
    /// <remarks>
    /// A person dies once, so CommunityMemberId is uniquely indexed. The service used to look
    /// for a duplicate on member and date together, which let a second report past the
    /// application check only for the database to reject it with a raw constraint violation.
    /// </remarks>
    [Index(nameof(CommunityMemberId), IsUnique = true)]
    [Index(nameof(DateOfDeath))]
    [Table("DeathReport", Schema = "VillageBurial")]
    public class DeathReport : IEntity
    {
        /// <summary>
        /// The deceased community member.
        /// </summary>
        [Required]
        public Guid CommunityMemberId { get; set; }

        public CommunityMember CommunityMember { get; set; }

        /// <summary>
        /// Date and time of death.
        /// </summary>
        public DateTime DateOfDeath { get; set; }

        /// <summary>
        /// Optional notes or cause of death.
        /// </summary>
        [StringLength(600)]
        public string Notes { get; set; }

        /// <summary>
        /// The burial arranged for this death, if one has been recorded.
        /// </summary>
        public BurialRecord BurialRecord { get; set; }

        /// <summary>
        /// The yard-burial approval for this death, where the family asked to bury at home.
        /// </summary>
        /// <remarks>
        /// One death, one approval decision. This inverse navigation makes the relationship
        /// one-to-one, which is what puts a unique index on the foreign key; without it the
        /// relationship was one-to-many and a single death could carry any number of
        /// contradictory approvals.
        /// </remarks>
        public YardBurialApproval YardBurialApproval { get; set; }

        #region IEntity

        /// <summary>
        /// Gets or sets the unique identifier for the death report.
        /// </summary>
        public Guid Id { get; set; } = Guid.NewGuid();

        /// <summary>
        /// Gets or sets the display label for the death report.
        /// </summary>
        [StringLength(100)]
        public string Name { get; set; }

        /// <summary>
        /// The username or identifier of the user who created the death report.
        /// </summary>
        [StringLength(100)]
        public string CreatedBy { get; set; } = "System";

        /// <summary>
        /// The date and time when the death report was created.
        /// </summary>
        public DateTime CreatedOn { get; set; } = DateTime.UtcNow;

        /// <summary>
        /// The username or identifier of the user who last modified the death report.
        /// </summary>
        [StringLength(100)]
        public string ModifiedBy { get; set; } = "System";

        /// <summary>
        /// The date and time when the death report was last modified.
        /// </summary>
        public DateTime ModifiedOn { get; set; } = DateTime.UtcNow;

        /// <summary>
        /// Indicates whether the death report is currently active.
        /// </summary>
        public bool IsActive { get; set; } = true;

        /// <summary>
        /// The version identifier for tracking changes or updates to the death report.
        /// </summary>
        [StringLength(20)]
        public string Version { get; set; } = "1.0.0";
        #endregion
    }
}
