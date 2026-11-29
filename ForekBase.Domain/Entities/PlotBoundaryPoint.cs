// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Purpose:         Defines the PlotBoundaryPoint Class

#region Usings
using ForekBase.Domain.Entities.Common;
using Microsoft.EntityFrameworkCore;
using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
#endregion

namespace ForekBase.Domain.Entities
{
    /// <summary>
    /// One beacon on a plot's boundary.
    /// </summary>
    /// <remarks>
    /// <para>
    /// A plot boundary is held as an ordered list of beacons rather than a spatial geometry
    /// column. A <c>geography</c> polygon would need NetTopologySuite added to every project
    /// and would not match how the boundary actually arrives: a surveyor hands over a list of
    /// numbered beacons with coordinates, which is what a council records and reads back.
    /// </para>
    /// <para>
    /// The points are owned by the plot. <c>PlotService</c> writes them as part of the plot
    /// aggregate — there is no separate boundary service, because a boundary has no meaning
    /// apart from the plot it encloses.
    /// </para>
    /// </remarks>
    [Index(nameof(PlotId), nameof(Sequence), IsUnique = true)]
    [Table("PlotBoundaryPoint", Schema = "VillagePlot")]
    public class PlotBoundaryPoint : IEntity
    {
        [Key]
        public Guid Id { get; set; }

        [Required]
        public Guid PlotId { get; set; }

        public Plot Plot { get; set; }

        /// <summary>
        /// Position of this beacon in the boundary, starting at 1. The boundary closes from the
        /// last point back to the first.
        /// </summary>
        public int Sequence { get; set; }

        public double Latitude { get; set; }

        public double Longitude { get; set; }

        /// <summary>
        /// The surveyor's own reference for the beacon, where there is one.
        /// </summary>
        [StringLength(40)]
        public string? BeaconReference { get; set; }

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
