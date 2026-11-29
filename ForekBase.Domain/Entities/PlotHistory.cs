// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Created By:      IF Oliphant (on IFOliphantPC)
// Created Date:    23/Jul/2025 11:54 AM
// Purpose:         Defines the PlotHistory Class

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
    /// Historical snapshot of a plot at a specific point in time.
    /// </summary>
    [Index(nameof(PlotId), nameof(Timestamp))]
    [Table("PlotHistory", Schema = "VillagePlot")]
    public class PlotHistory : IEntity
    {
        /// <summary>
        /// Defines the PlotHistory Primary Key
        /// </summary>
        public Guid Id { get; set; }

        /// <summary>
        /// The plot this history entry is for.
        /// </summary>
        public Guid PlotId { get; set; }
        public Plot Plot { get; set; }

        /// <summary>
        /// Owner at this point in time.
        /// </summary>
        public Guid? OwnerId { get; set; }
        public CommunityMember? Owner { get; set; }

        /// <summary>
        /// Ward and Village the plot belonged to.
        /// </summary>
        public Guid WardId { get; set; }
        public Guid VillageId { get; set; }

        /// <summary>
        /// Size, type, and status of the plot at this time.
        /// </summary>
        public double? Size { get; set; }
        public ePlotType Type { get; set; }
        public ePlotStatus Status { get; set; }

        /// <summary>
        /// When the snapshot was recorded.
        /// </summary>
        public DateTime Timestamp { get; set; }

        /// <summary>
        /// Optional reason for the change.
        /// </summary>
        [StringLength(600)]
        public string? ChangeReason { get; set; }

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
