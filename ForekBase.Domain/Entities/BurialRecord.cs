// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Created By:      IF Oliphant (on IFOliphantPC)
// Created Date:    15/12/2025 12:19 PM
// Purpose:         Defines the BurialRecord Class

#region Usings
using ForekBase.Domain.Entities.Common;
using ForekBase.Domain.Entities.Enums;
using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
#endregion

namespace ForekBase.Domain.Entities
{
    /// <summary>
    /// Represents the burial details for a deceased person.
    /// </summary>
    [Table("BurialRecord", Schema = "VillageBurial")]
    public class BurialRecord : IEntity
    {
        /// <summary>
        /// Associated death report.
        /// </summary>
        [Required]
        public Guid DeathReportId { get; set; }

        /// <summary>
        /// 
        /// </summary>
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

        #region IEntity

        /// <summary>
        /// Gets or sets the unique identifier for the Village.
        /// </summary>
        public Guid Id { get; set; } = Guid.NewGuid();

        /// <summary>
        /// Gets or sets the name of the Village.
        /// </summary>
        public string Name { get; set; }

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
        /// Indicates whether the village record is currently active.
        /// </summary>
        public bool IsActive { get; set; } = true;

        /// <summary>
        /// The version identifier for tracking changes or updates to the village record.
        /// </summary>
        public string Version { get; set; } = "1.0.0";
        #endregion
    }
}
