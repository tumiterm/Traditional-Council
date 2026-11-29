// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Created By:      IF Oliphant (on IFOliphantPC)
// Created Date:    22/Jul/2025 21:59 PM
// Purpose:         Defines the PlotTransaction Class

#region Usings
using ForekBase.Domain.Entities.Common;
using ForekBase.Domain.Entities.Enums;
using System;
using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
#endregion

namespace ForekBase.Domain.Entities
{
    /// <summary>
    /// Represents a transaction or activity performed on a plot, such as assignment, transfer, or sale.
    /// </summary>
    [Index(nameof(PlotId), nameof(TransactionDate))]
    [Table("PlotTransaction", Schema = "VillagePlot")]
    public class PlotTransaction : IEntity
    {
        /// <summary>
        /// Defines the Primary Key
        /// </summary>
        public Guid Id { get; set; }

        /// <summary>
        /// The plot involved in the transaction.
        /// </summary>
        public Guid PlotId { get; set; }
        public Plot Plot { get; set; }

        /// <summary>
        /// Type of transaction (Assignment, Sale, Dispute, Inheritance).
        /// </summary>
        public ePlotTransactionType Type { get; set; }

        /// <summary>
        /// Date the transaction occurred.
        /// </summary>
        public DateTime TransactionDate { get; set; }

        /// <summary>
        /// From owner (if applicable), used for transfer or sale.
        /// </summary>
        public Guid? FromOwnerId { get; set; }
        public CommunityMember? FromOwner { get; set; }

        /// <summary>
        /// To owner (new assignee, buyer, etc.)
        /// </summary>
        public Guid? ToOwnerId { get; set; }
        public CommunityMember? ToOwner { get; set; }

        /// <summary>
        /// Optional sale amount if this was a purchase.
        /// </summary>
        [Column(TypeName = "decimal(18,2)")]
        public decimal? Amount { get; set; }

        /// <summary>
        /// Notes or reason for the transaction.
        /// </summary>
        [StringLength(600)]
        public string? Notes { get; set; }

        #region IEntity

        /// <summary>
        /// Gets or sets the name of the Plot.
        /// </summary>
        [StringLength(100)]
        public string Name { get; set; }

        /// <summary>
        /// The username or identifier of the user who created the Plot record.
        /// </summary>
        [StringLength(100)]
        public string CreatedBy { get; set; } = "System";

        /// <summary>
        /// The date and time when the Plot record was created.
        /// </summary>
        public DateTime CreatedOn { get; set; } = DateTime.UtcNow;

        /// <summary>
        /// The username or identifier of the user who last modified the Plot record.
        /// </summary>
        [StringLength(100)]
        public string ModifiedBy { get; set; } = "System";

        /// <summary>
        /// The date and time when the Plot record was last modified.
        /// </summary>

        public DateTime ModifiedOn { get; set; } = DateTime.UtcNow;

        /// <summary>
        /// Indicates whether the Plot record is currently active.
        /// </summary>
        public bool IsActive { get; set; } = true;

        /// <summary>
        /// The version identifier for tracking changes or updates to the Plot record.
        /// </summary>
        [StringLength(20)]
        public string Version { get; set; } = "1.0.0";
        #endregion
    }
}
