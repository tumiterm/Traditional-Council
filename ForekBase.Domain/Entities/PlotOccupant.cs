// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Created By:      IF Oliphant (on IFOliphantPC)
// Created Date:    23/Jul/2025 11:56 AM
// Purpose:         Defines the PlotOccupant Class

#region Usings
using ForekBase.Domain.Entities.Common;
using ForekBase.Domain.Entities.Enums;
using System;
using System.ComponentModel.DataAnnotations.Schema;
#endregion

namespace ForekBase.Domain.Entities
{
    /// <summary>
    /// Represents the relationship between a plot and a community member,
    /// including occupancy, ownership, and historical tracking.
    /// </summary>
    [Table("PlotOccupant", Schema = "VillagePlot")]
    public class PlotOccupant : IEntity
    {
        /// <summary>
        /// Defines the Plot Primary Key
        /// </summary>
        public Guid Id { get; set; }

        /// <summary>
        /// The plot that this community member is associated with.
        /// </summary>
        public Guid PlotId { get; set; }
        public Plot Plot { get; set; }

        /// <summary>
        /// The community member who occupies or owns the plot.
        /// </summary>
        public Guid CommunityMemberId { get; set; }
        public CommunityMember CommunityMember { get; set; }

        /// <summary>
        /// Indicates whether this person is the primary occupant (e.g. plot holder or family head).
        /// </summary>
        public bool IsPrimaryOccupant { get; set; }

        /// <summary>
        /// The role of the person in relation to the plot (e.g. Owner, Dependent, Tenant, Inherited).
        /// </summary>
        public ePlotOccupantRole Role { get; set; }

        /// <summary>
        /// When this person started occupying or owning the plot.
        /// </summary>
        public DateTime StartDate { get; set; }

        /// <summary>
        /// When this person stopped occupying the plot, if applicable.
        /// </summary>
        public DateTime? EndDate { get; set; }

        /// <summary>
        /// Any notes or comments related to the occupancy.
        /// </summary>
        public string? Notes { get; set; }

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
