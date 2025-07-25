// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Created By:      IF Oliphant (on IFOliphantPC)
// Created Date:    23/Jul/2025 11:55 AM
// Purpose:         Defines the PlotHistoryViewModel Class

#region Usings
using ForekBase.Domain.Entities.Enums;
using System;
#endregion

namespace ForekBase.Domain.Entities.ViewModels
{
    public record PlotHistoryViewModel
    {

        /// <summary>
        /// Defines the PlotHistory Primary Key
        /// </summary>
        public Guid Id { get; set; } = Guid.NewGuid();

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
        public string? ChangeReason { get; set; }
    }
}
