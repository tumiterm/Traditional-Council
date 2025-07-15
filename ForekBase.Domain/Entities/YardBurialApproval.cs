// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Created By:      IF Oliphant (on IFOliphantPC)
// Created Date:    15/12/2025 12:33 PM
// Purpose:         Defines the YardBurialApproval Class

#region Usings
using ForekBase.Domain.Entities.Common;
using ForekBase.Domain.Entities.Enums;
using System;
using System.ComponentModel.DataAnnotations.Schema;
#endregion

namespace ForekBase.Domain.Entities
{
    /// <summary>
    /// Represents approval for a burial in a home yard.
    /// </summary>
    [Table("YardBurialApproval", Schema = "VillageBurial")]
    public class YardBurialApproval : IEntity
    {
        public Guid DeathReportId { get; set; }
        public DeathReport DeathReport { get; set; }

        /// <summary>
        /// Approval status.
        /// </summary>
        public eYardBurialApprovalStatus ApprovalStatus { get; set; } = eYardBurialApprovalStatus.Pending;

        /// <summary>
        /// Optional reason for rejection or approval.
        /// </summary>
        public string Comments { get; set; }

        /// <summary>
        /// Date the approval was processed.
        /// </summary>
        public DateTime? ProcessedDate { get; set; }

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
