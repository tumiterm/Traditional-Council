// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Created By:      IF Oliphant (on IFOliphantPC)
// Created Date:    15/12/2025 12:26 PM
// Purpose:         Defines the DeathReport Class

#region Usings
using ForekBase.Domain.Entities.Common;
using ForekBase.Domain.Entities.Enums;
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
    [Index(nameof(CommunityMemberId), IsUnique = true)]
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
        public string Notes { get; set; }
        public BurialRecord BurialRecord { get; set; }
        //public YardBurialApproval YardBurialApproval { get; set; }

        #region IEntity

        /// <summary>
        /// Gets or sets the unique identifier for the Village.
        /// </summary>
        public Guid Id { get; set; } = Guid.NewGuid();

        /// <summary>
        /// Gets or sets the name of the Village.
        /// </summary>
        public string Name { get; set; }

        /// <summary>
        /// The username or identifier of the user who created the village record.
        /// </summary>
        public string CreatedBy { get; set; } = "System";

        /// <summary>
        /// The date and time when the village record was created.
        /// </summary>
        public DateTime CreatedOn { get; set; } = DateTime.UtcNow;

        /// <summary>
        /// The username or identifier of the user who last modified the village record.
        /// </summary>
        public string ModifiedBy { get; set; } = "System";

        /// <summary>
        /// The date and time when the village record was last modified.
        /// </summary>

        public DateTime ModifiedOn { get; set; } = DateTime.UtcNow;

        /// <summary>
        /// Indicates whether the village record is currently active.
        /// </summary>
        public bool IsActive { get; set; } = true;

        /// <summary>
        /// The version identifier for tracking changes or updates to the village record.
        /// </summary>
        public string Version { get; set; } = "1.0.0";
        #endregion
    }
}
