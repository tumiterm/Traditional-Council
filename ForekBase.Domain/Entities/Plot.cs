// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Created By:      IF Oliphant (on IFOliphantPC)
// Created Date:    22/07/2025 20:04 PM
// Purpose:         Defines the Plot Class

#region Usings
using ForekBase.Domain.Entities.Common;
using ForekBase.Domain.Entities.Enums;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
#endregion

namespace ForekBase.Domain.Entities
{
    /// <summary>
    /// Represents a plot of land in a village.
    /// </summary>
    /// <remarks>
    /// A plot number is unique within its village. There was no constraint at all before, and
    /// the service replaced whatever the user typed with
    /// <c>$"P-{yyMMdd}-{Random.Next(1000, 9999)}"</c> without checking it was free — so
    /// duplicates were possible and, worse, the duplicate check ran against the number the user
    /// supplied and was then thrown away.
    /// </remarks>
    [Index(nameof(VillageId), nameof(PlotNumber), IsUnique = true)]
    [Index(nameof(VillageId), nameof(Status))]
    [Table("Plot", Schema = "VillagePlot")]
    public class Plot : IEntity
    {
        [Key]
        public Guid Id { get; set; }

        /// <summary>
        /// The plot number, unique within the village.
        /// </summary>
        [Required]
        [StringLength(40)]
        public string PlotNumber { get; set; }

        [StringLength(600)]
        public string? Description { get; set; }

        /// <summary>
        /// Plot size in square metres.
        /// </summary>
        public double? Size { get; set; }

        public ePlotType Type { get; set; }

        public ePlotStatus Status { get; set; } = ePlotStatus.Vacant;

        [Required]
        public Guid VillageId { get; set; }

        public Village Village { get; set; }

        /// <summary>
        /// The member the plot is currently allocated to, if any.
        /// </summary>
        /// <remarks>
        /// This duplicates what <see cref="PlotOccupant"/> records with
        /// <c>IsPrimaryOccupant</c>. Both are kept because the screens read this one directly,
        /// but <c>PlotOccupantService</c> is the only thing that sets it, and it sets it from the
        /// primary occupant so the two cannot drift.
        /// </remarks>
        public Guid? CommunityMemberId { get; set; }

        public CommunityMember? CommunityMember { get; set; }

        public Guid? WardId { get; set; }

        /// <summary>
        /// Navigation property for the ward. Nullable, because <see cref="WardId"/> is: it was
        /// declared non-nullable, which misrepresented a plot with no ward captured.
        /// </summary>
        public Ward? Ward { get; set; }

        public ICollection<PlotTransaction> Transactions { get; set; } = new List<PlotTransaction>();

        public ICollection<PlotDocument> Documents { get; set; } = new List<PlotDocument>();

        public ICollection<PlotHistory> History { get; set; } = new List<PlotHistory>();

        public ICollection<PlotOccupant> Occupants { get; set; } = new List<PlotOccupant>();

        #region IEntity

        /// <summary>A display label for the plot. Set to the plot number.</summary>
        [StringLength(100)]
        public string Name { get; set; }

        [StringLength(100)]
        public string CreatedBy { get; set; } = "System";

        public DateTime CreatedOn { get; set; } = DateTime.UtcNow;

        [StringLength(100)]
        public string ModifiedBy { get; set; } = "System";

        public DateTime ModifiedOn { get; set; } = DateTime.UtcNow;

        public bool IsActive { get; set; } = true;

        [StringLength(20)]
        public string Version { get; set; } = "1.0.0";
        #endregion
    }
}
