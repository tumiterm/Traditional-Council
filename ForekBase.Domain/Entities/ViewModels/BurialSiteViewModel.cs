// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Created By:      IF Oliphant (on IFOliphantPC)
// Created Date:    15/12/2025 12:06 PM
// Purpose:         Defines the BurialSiteViewModel DTO.

#region Usings
using ForekBase.Domain.Entities.Enums;
using System;
using System.ComponentModel.DataAnnotations.Schema;
using System.ComponentModel.DataAnnotations;
#endregion

namespace ForekBase.Domain.Entities.ViewModels
{
    /// <summary>
    /// Represents a burial plot within a cemetery dto.
    /// </summary>
    public record BurialSiteViewModel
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
    }
}
