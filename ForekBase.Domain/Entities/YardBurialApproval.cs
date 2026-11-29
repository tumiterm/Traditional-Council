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
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
#endregion

namespace ForekBase.Domain.Entities
{
    /// <summary>
    /// Represents approval for a burial in a home yard.
    /// </summary>
    /// <remarks>
    /// The table and the repository exist but nothing creates or reads a row: there is no
    /// service, controller or view for the approval workflow, and the inverse navigation on
    /// DeathReport was commented out. The navigation is restored here so one death can carry
    /// only one decision, but the workflow itself is still unbuilt and is tracked in the audit.
    /// </remarks>
    [Table("YardBurialApproval", Schema = "VillageBurial")]
    public class YardBurialApproval : IEntity
    {
        /// <summary>
        /// The death this decision relates to.
        /// </summary>
        [Required]
        public Guid DeathReportId { get; set; }

        public DeathReport DeathReport { get; set; }

        /// <summary>
        /// Approval status.
        /// </summary>
        public eYardBurialApprovalStatus ApprovalStatus { get; set; } = eYardBurialApprovalStatus.Pending;

        /// <summary>
        /// Optional reason for rejection or approval.
        /// </summary>
        [StringLength(800)]
        public string Comments { get; set; }

        /// <summary>
        /// Date the approval was processed.
        /// </summary>
        public DateTime? ProcessedDate { get; set; }

        #region IEntity

        /// <summary>
        /// Gets or sets the unique identifier for the approval.
        /// </summary>
        public Guid Id { get; set; } = Guid.NewGuid();

        /// <summary>
        /// Gets or sets the display label for the approval.
        /// </summary>
        [StringLength(100)]
        public string Name { get; set; }

        /// <summary>
        /// The username or identifier of the user who created the approval.
        /// </summary>
        [StringLength(100)]
        public string CreatedBy { get; set; } = "System";

        /// <summary>
        /// The date and time when the approval was created.
        /// </summary>
        public DateTime CreatedOn { get; set; } = DateTime.UtcNow;

        /// <summary>
        /// The username or identifier of the user who last modified the approval.
        /// </summary>
        [StringLength(100)]
        public string ModifiedBy { get; set; } = "System";

        /// <summary>
        /// The date and time when the approval was last modified.
        /// </summary>
        public DateTime ModifiedOn { get; set; } = DateTime.UtcNow;

        /// <summary>
        /// Indicates whether the approval record is currently active.
        /// </summary>
        public bool IsActive { get; set; } = true;

        /// <summary>
        /// The version identifier for tracking changes or updates to the approval.
        /// </summary>
        [StringLength(20)]
        public string Version { get; set; } = "1.0.0";
        #endregion
    }
}
