// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Created By:      IF Oliphant (on IFOliphantPC)
// Created Date:    18/06/2025 20:35 PM
// Purpose:         Defines the BurialRecordViewModel DTO.

#region Usings
using ForekBase.Domain.Entities.Enums;
using System;
using System.ComponentModel.DataAnnotations;
#endregion

namespace ForekBase.Domain.Entities.ViewModels
{
    /// <summary>
    /// Represents a burial record dto.
    /// </summary>
    public record BurialRecordViewModel
    {
        /// <summary>
        /// Gets or sets the Unique identifier
        /// </summary>
        public Guid Id { get; set; }

        /// <summary>
        /// Associated death report.
        /// </summary>
        [Required]
        public Guid DeathReportId { get; set; }

        public DeathReport DeathReport { get; set; }

        /// <summary>
        /// Burial site used (if cemetery selected).
        /// </summary>
        public Guid? BurialSiteId { get; set; }

        public BurialSite BurialSite { get; set; }

        /// <summary>
        /// Date of actual burial.
        /// </summary>
        public DateTime BurialDate { get; set; }

        /// <summary>
        /// Any custom ceremony notes.
        /// </summary>
        public string CeremonyDetails { get; set; }

        /// <summary>
        /// Gets or Sets the burial type.
        /// </summary>
        public eBurialType BurialType { get; set; }
        public Guid? ServiceProvidersId { get; set; }
        public ServiceProviders ServiceProviders { get; set; }

        /// <summary>
        /// Burial preference - cemetery or home.
        /// </summary>
        public eBurialPreference BurialPreference { get; set; }
    }
}
