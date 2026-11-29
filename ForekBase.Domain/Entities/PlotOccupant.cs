// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Created By:      IF Oliphant (on IFOliphantPC)
// Created Date:    23/07/2025 01:02 AM
// Purpose:         Defines the PlotOccupant Class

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
    /// Represents a person occupying a plot, in a given role.
    /// </summary>
    /// <remarks>
    /// One person occupies a plot once, which the unique index enforces. The service checked for
    /// the same pair in code but nothing stopped a concurrent request, and nothing at all stopped
    /// a plot having two primary occupants — that rule is enforced by the filtered unique index
    /// below, the same shape used for a community member's primary beneficiary.
    /// </remarks>
    [Index(nameof(PlotId), nameof(CommunityMemberId), IsUnique = true)]
    [Table("PlotOccupant", Schema = "VillagePlot")]
    public class PlotOccupant : IEntity
    {
        [Key]
        public Guid Id { get; set; }

        [Required]
        public Guid PlotId { get; set; }

        public Plot Plot { get; set; }

        [Required]
        public Guid CommunityMemberId { get; set; }

        public CommunityMember CommunityMember { get; set; }

        /// <summary>
        /// Whether this is the plot's primary occupant. At most one active occupant per plot may
        /// be primary, enforced by a filtered unique index configured in
        /// <c>ApplicationDbContext.OnModelCreating</c>.
        /// </summary>
        public bool IsPrimaryOccupant { get; set; }

        public ePlotOccupantRole Role { get; set; }

        public DateTime StartDate { get; set; }

        public DateTime? EndDate { get; set; }

        [StringLength(400)]
        public string? Notes { get; set; }

        #region IEntity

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
