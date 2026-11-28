// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Created By:      IF Oliphant (on IFOliphantPC)
// Created Date:    20/Jun/2025 14:59 PM
// Purpose:         Defines the CommunityMemberLevy Class

#region Usings
using ForekBase.Domain.Entities.Common;
using Microsoft.EntityFrameworkCore;
using System;
using System.ComponentModel.DataAnnotations.Schema;
#endregion

namespace ForekBase.Domain.Entities.Finance
{
    /// <summary>
    /// Represents a specific levy assigned to a community member, including payment tracking and due dates.
    /// </summary>
    [Table("CommunityMemberLevy", Schema = "Finance")]
    // Every query against this table filters by member, by levy, or by both; none of
    // those columns were indexed.
    [Index(nameof(CommunityMemberId))]
    [Index(nameof(CommunityMemberId), nameof(LevyId))]
    public class CommunityMemberLevy : IEntity
    {
        /// <summary>
        /// The unique identifier for the community member levy record.
        /// </summary>
        public Guid Id { get; set; }

        /// <summary>
        /// The identifier of the community member who is being charged the levy.
        /// </summary>
        public Guid CommunityMemberId { get; set; }

        /// <summary>
        /// The identifier of the levy being assigned.
        /// </summary>
        public Guid LevyId { get; set; }

        /// <summary>
        /// The date the levy is due.
        /// </summary>
        public DateTime DueDate { get; set; }

        /// <summary>
        /// Indicates whether this levy has been fully paid.
        /// </summary>
        public bool IsPaid { get; set; }

        /// <summary>
        /// The date the levy was marked as paid, if applicable.
        /// </summary>
        public DateTime? PaidDate { get; set; }

        /// <summary>
        /// Navigation property to the related community member.
        /// </summary>
        public CommunityMember CommunityMember { get; set; }

        /// <summary>
        /// Navigation property to the related levy definition.
        /// </summary>
        public Levy Levy { get; set; }

        #region IEntity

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
