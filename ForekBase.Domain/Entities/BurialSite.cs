// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Created By:      IF Oliphant (on IFOliphantPC)
// Created Date:    15/12/2025 12:06 PM
// Purpose:         Defines the BurialSite Class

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
    /// Represents a burial plot within a cemetery.
    /// </summary>
    [Index(nameof(CemeteryId), nameof(PlotNumber), IsUnique = true)]
    [Table("BurialSite", Schema = "VillageBurial")]
    public class BurialSite : IEntity
    {
        [Key]
        public Guid Id { get; set; }

        /// <summary>
        /// The cemetery to which this plot belongs.
        /// </summary>
        [Required]
        public Guid CemeteryId { get; set; }

        /// <summary>
        /// Navigation property for the cemetery.
        /// </summary>
        public Cemetery Cemetery { get; set; }

        /// <summary>
        /// Unique plot identifier within a cemetery.
        /// </summary>
        [Required]
        public string PlotNumber { get; set; }

        /// <summary>
        /// Indicates whether the plot is available, reserved, or sold.
        /// </summary>
        public eBurialPlotStatus BurialPlotStatus { get; set; } = eBurialPlotStatus.Available;

        /// <summary>
        /// Optional price of the burial plot.
        /// </summary>
        [Column(TypeName = "decimal(18,2)")]
        public decimal? Price { get; set; }

        /// <summary>
        /// Notes or section information (e.g., adult, child, VIP).
        /// </summary>
        public eBurialSection Section { get; set; }

        public BurialRecord BurialRecord { get; set; }

        #region IEntity

        /// <summary>
        /// The name of the record record.
        /// </summary>
        public string Name { get; set; } = "System";

        /// <summary>
        /// The username or identifier of the user who created the village record.
        /// </summary>
        public string CreatedBy { get; set; } = "System";

        /// <summary>
        /// The date and time when the village record was created.
        /// </summary>
        public DateTime CreatedOn { get; set; } = DateTime.UtcNow;

        /// <summary>
        /// The username or identifier of the user who last modified the village record.
        /// </summary>
        public string ModifiedBy { get; set; } = "System";

        /// <summary>
        /// The date and time when the village record was last modified.
        /// </summary>

        public DateTime ModifiedOn { get; set; } = DateTime.UtcNow;

        /// <summary>
        /// The version identifier for tracking changes or updates to the village record.
        /// </summary>
        public string Version { get; set; } = "1.0.0";
        public bool IsActive { get; set; } = true;
        #endregion
    }
}
