// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Created By:      IF Oliphant (on IFOliphantPC)
// Created Date:    15/12/2025 12:33 PM
// Purpose:         Defines the YardBurialApproval Class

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
    /// Represents the council's decision on a request to bury outside a council cemetery.
    /// </summary>
    /// <remarks>
    /// <para>
    /// One decision per death, enforced by the unique index on <see cref="DeathReportId"/> that
    /// the inverse navigation on <see cref="DeathReport"/> puts there.
    /// </para>
    /// <para>
    /// The table, the repository and the unit-of-work property existed from the start but
    /// nothing ever wrote a row: there was no service, no controller and no view, and the
    /// screen's own modal said "Placeholder". A request is raised now whenever a death report
    /// records a burial that is not in a council cemetery.
    /// </para>
    /// </remarks>
    [Index(nameof(ApprovalStatus))]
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
        /// Why the family is asking to bury outside a cemetery, captured when the death is
        /// logged.
        /// </summary>
        /// <remarks>
        /// The entity only carried <see cref="Comments"/>, which is the decision-maker's note.
        /// A request with nothing stating what is being asked for, or why, is not something a
        /// council can rule on, and the screen's placeholder named a reason as part of the
        /// workflow it was standing in for.
        /// </remarks>
        [StringLength(800)]
        public string RequestReason { get; set; }

        /// <summary>
        /// The decision-maker's note. Required when a request is rejected, so the family is
        /// told why; optional on an approval.
        /// </summary>
        [StringLength(800)]
        public string Comments { get; set; }

        /// <summary>
        /// Who approved or rejected the request.
        /// </summary>
        /// <remarks>
        /// Separate from <see cref="ModifiedBy"/> on purpose: any later edit to the row
        /// overwrites that, which would lose the one fact an approval record exists to hold.
        /// </remarks>
        [StringLength(100)]
        public string ProcessedBy { get; set; }

        /// <summary>
        /// Date the approval was processed. Null while the request is still pending.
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
        /// Indicates whether the approval record is currently active. Set to false when the
        /// death report it belongs to is withdrawn.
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
