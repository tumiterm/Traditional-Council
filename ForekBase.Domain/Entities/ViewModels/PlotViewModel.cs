// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Created By:      IF Oliphant (on IFOliphantPC)
// Created Date:    23/Jul/2025 03:53 AM
// Purpose:         Defines the PlotViewModel Class

#region Usings
using ForekBase.Domain.Entities.Enums;
using System;
using System.Collections.Generic;
#endregion

namespace ForekBase.Domain.Entities.ViewModels
{
    /// <summary>
    /// Defines the plot view-model
    /// </summary>
    public record PlotViewModel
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
        public Entities.Village Village { get; set; }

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
    }
}
