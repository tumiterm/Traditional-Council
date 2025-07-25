// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Created By:      IF Oliphant (on IFOliphantPC)
// Created Date:    23/Jul/2025 11:56 AM
// Purpose:         Defines the PlotOccupantViewModel Class

#region Usings
using ForekBase.Domain.Entities.Enums;
using System;
#endregion

namespace ForekBase.Domain.Entities.ViewModels
{
    public record PlotOccupantViewModel
    {
        /// <summary>
        /// Defines the Plot Primary Key
        /// </summary>
        public Guid Id { get; set; } = Guid.NewGuid();  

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
    }
}
