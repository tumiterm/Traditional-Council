// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Created By:      IF Oliphant (on IFOliphantPC)
// Created Date:    22/Jul/2025 22:00 PM
// Purpose:         Defines the Plot Class

#region Usings
using ForekBase.Domain.Entities.Common;
using ForekBase.Domain.Entities.Enums;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations.Schema;
#endregion

namespace ForekBase.Domain.Entities
{
    /// <summary>
    /// Represents a plot of land in the Tribal Land Management System.
    /// </summary>
    [Table("Plot", Schema = "VillagePlot")]
    public class Plot : IEntity
    {
        /// <summary>
        /// Defines the Primary Key
        /// </summary>
        public Guid Id { get; set; }

        /// <summary>
        /// Unique plot number, possibly scoped to the village.
        /// </summary>
        public string PlotNumber { get; set; }

        /// <summary>
        /// Description of the plot (optional notes, landmarks, etc.)
        /// </summary>
        public string? Description { get; set; }

        /// <summary>
        /// Size of the plot in square meters or another unit.
        /// </summary>
        public double? Size { get; set; }

        /// <summary>
        /// Type of the plot, e.g., Residential, Agricultural, Communal.
        /// </summary>
        public ePlotType Type { get; set; }

        /// <summary>
        /// Current status of the plot, such as Vacant, Assigned, Disputed.
        /// </summary>
        public ePlotStatus Status { get; set; }

        /// <summary>
        /// The village to which this plot belongs.
        /// </summary>
        public Guid VillageId { get; set; }
        public Village Village { get; set; }

        /// <summary>
        /// Current owner of the plot (can be a household or individual).
        /// </summary>
        public Guid? CommunityMemberId { get; set; }
        public CommunityMember? CommunityMember { get; set; }

        /// <summary>
        /// The ward that the plot belongs to (geographical clustering).
        /// </summary>
        public Guid? WardId { get; set; }
        public Ward Ward { get; set; }

        /// <summary>
        /// History of ownership and plot actions like transfer, disputes, sales.
        /// </summary>
        public ICollection<PlotTransaction> Transactions { get; set; } = new List<PlotTransaction>();

        /// <summary>
        /// Related documents (affidavits, sale letters, etc.)
        /// </summary>
        public ICollection<PlotDocument> Documents { get; set; } = new List<PlotDocument>();

        /// <summary>
        /// Ownership History
        /// </summary>
        public ICollection<PlotHistory> History { get; set; } = new List<PlotHistory>();

        #region IEntity

        /// <summary>
        /// Gets or sets the name of the Plot.
        /// </summary>
        public string Name { get; set; }

        /// <summary>
        /// The username or identifier of the user who created the Plot record.
        /// </summary>
        public string CreatedBy { get; set; } = "System";

        /// <summary>
        /// The date and time when the Plot record was created.
        /// </summary>
        public DateTime CreatedOn { get; set; } = DateTime.UtcNow;

        /// <summary>
        /// The username or identifier of the user who last modified the Plot record.
        /// </summary>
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
        public string Version { get; set; } = "1.0.0";
        #endregion
    }
}
