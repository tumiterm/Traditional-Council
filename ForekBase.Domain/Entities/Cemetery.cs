// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Created By:      IF Oliphant (on IFOliphantPC)
// Created Date:    15/12/2025 14:13 PM
// Purpose:         Defines the Cemetery Class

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
    /// Represents a cemetery serving a village.
    /// </summary>
    /// <remarks>
    /// A cemetery name only has to be unique within its own village: two villages in the same
    /// council may each have a "Community Cemetery". The service used to reject the name
    /// globally, which made the second village unable to register one at all.
    /// </remarks>
    [Index(nameof(VillageId), nameof(Name), IsUnique = true)]
    [Table("Cemetery", Schema = "VillageBurial")]
    public class Cemetery : IEntity
    {
        [Key]
        public Guid Id { get; set; }

        /// <summary>
        /// Name of the cemetery.
        /// </summary>
        [Required]
        [StringLength(200)]
        public string Name { get; set; }

        /// <summary>
        /// Location or physical address description of the cemetery.
        /// </summary>
        [StringLength(500)]
        public string LocationDescription { get; set; }

        /// <summary>
        /// Size of the cemetery in square meters.
        /// </summary>
        [Column(TypeName = "decimal(18,2)")]
        public decimal SizeSqMeters { get; set; }

        /// <summary>
        /// Number of plots currently allocated or occupied.
        /// </summary>
        /// <remarks>
        /// Denormalised counter. <c>BurialSiteService</c> keeps it in step with the number of
        /// <see cref="BurialSite"/> rows; it is never trusted as the source of truth when
        /// deciding whether the cemetery is full.
        /// </remarks>
        public int PlotsAllocated { get; set; }

        /// <summary>
        /// Type of cemetery: Public, Private, Tribal, Faith-based, etc.
        /// </summary>
        public eCemeteryType CemeteryType { get; set; }

        /// <summary>
        /// Date the cemetery was established or registered.
        /// </summary>
        public DateTime EstablishedDate { get; set; }

        /// <summary>
        /// Indicates if cemetery has been registered with the local authority.
        /// </summary>
        public bool IsRegisteredWithMunicipality { get; set; }

        /// <summary>
        /// Contact person or manager responsible for the cemetery.
        /// </summary>
        [StringLength(150)]
        public string ContactPerson { get; set; }

        /// <summary>
        /// Contact number for the cemetery.
        /// </summary>
        [StringLength(20)]
        public string ContactNumber { get; set; }

        /// <summary>
        /// Any fees required for burial allocation.
        /// </summary>
        [Column(TypeName = "decimal(18,2)")]
        public decimal? BurialFee { get; set; }

        /// <summary>
        /// Remarks or additional notes.
        /// </summary>
        [StringLength(800)]
        public string Remarks { get; set; }

        /// <summary>
        /// Total capacity of burial plots.
        /// </summary>
        public int TotalCapacity { get; set; }

        /// <summary>
        /// Village Id.
        /// </summary>
        [Required]
        public Guid VillageId { get; set; }

        /// <summary>
        /// Navigation property.
        /// </summary>
        public Village Village { get; set; }

        public ICollection<BurialSite> BurialSites { get; set; }

        #region IEntity

        /// <summary>
        /// The username or identifier of the user who created the cemetery record.
        /// </summary>
        [StringLength(100)]
        public string CreatedBy { get; set; } = "System";

        /// <summary>
        /// The date and time when the cemetery record was created.
        /// </summary>
        public DateTime CreatedOn { get; set; } = DateTime.UtcNow;

        /// <summary>
        /// The username or identifier of the user who last modified the cemetery record.
        /// </summary>
        [StringLength(100)]
        public string ModifiedBy { get; set; } = "System";

        /// <summary>
        /// The date and time when the cemetery record was last modified.
        /// </summary>
        public DateTime ModifiedOn { get; set; } = DateTime.UtcNow;

        /// <summary>
        /// Indicates whether the cemetery is currently active and accepting burials.
        /// </summary>
        /// <remarks>
        /// Defaults to <see langword="true"/>. It used to default to <see langword="false"/>
        /// while every sibling entity defaulted to true, so a cemetery created through any path
        /// that did not set the flag explicitly was born inactive.
        /// </remarks>
        public bool IsActive { get; set; } = true;

        /// <summary>
        /// The version identifier for tracking changes or updates to the cemetery record.
        /// </summary>
        [StringLength(20)]
        public string Version { get; set; } = "1.0.0";
        #endregion
    }
}
