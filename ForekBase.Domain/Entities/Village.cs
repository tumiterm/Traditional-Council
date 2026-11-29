// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Created By:      IF Oliphant (on IFOliphantPC)
// Created Date:    06/12/2024 21:33 PM
// Purpose:         Defines the Village Class

#region Usings
using ForekBase.Domain.Entities.Common;
using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;
using ForekBase.Domain.Entities.Enums;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations.Schema;
using System.Numerics;
#endregion

namespace ForekBase.Domain.Entities
{
    /// <summary>
    /// Represents a village managed under a Chief's oversight.
    /// </summary>
    [Table("Villages", Schema = "MasterData")]
    // Code identifies the village on letters and in dropdowns, so it has to be unique.
    // It is filtered so the many existing rows with no code do not collide.
    [Index(nameof(Code), IsUnique = true)]
    public class Village : IEntity
	{
        /// <summary>
		/// Gets or sets the Description.
		/// </summary>
        [MaxLength(500)]
        public string? Description { get; set; }

        /// <summary>
		/// Gets or sets the Code.
		/// </summary>
        [MaxLength(20)]
        public string? Code { get; set; }

        /// <summary>
        /// Gets or sets the FoundedDate.
        /// </summary>
        public DateTime FoundedDate { get; set; }

        /// <summary>
        /// Gets or sets the Region.
        /// </summary>
        [MaxLength(100)]
        public string? Region { get; set; }

        /// <summary>
        /// Gets or sets the Village Language.
        /// </summary>
        public eLanguage Language { get; set; }

        /// <summary>
        /// Gets or sets the Village Culture.
        /// </summary>
        public eCulture Culture { get; set; }

        /// <summary>
        /// Gets or sets the Village Tribe.
        /// </summary>
        public eTribes Tribe { get; set; } 

        /// <summary>
        /// Gets or sets the amount of land (in hectares) for the Village.
        /// </summary>
        public double LandHectares { get; set; }

		/// <summary>
		/// Gets or sets the population of the Village.
		/// </summary>
		public int Population { get; set; }

        /// <summary>
        /// Gets or sets the Logo on the Village.
        /// </summary>
        [MaxLength(300)]
        public string? LogoUrl { get; set; }

        /// <summary>
        /// Gets or sets the slogan on the Village.
        /// </summary>
        [MaxLength(200)]
        public string? Moto { get; set; }

        /// <summary>
        /// Gets or sets the Latitude on the Village.
        /// </summary>
        public double Latitude { get; set; }

        /// <summary>
        /// Gets or sets the Longitude on the Village.
        /// </summary>
        public double Longitude { get; set; }

        public Guid TraditionalCouncilId {  get; set; }
        public TraditionalCouncil TraditionalCouncil { get; set;}

        /// <summary>
        /// The village's subdivisions, where the council uses them.
        /// </summary>

        /// <summary>
        /// The single headman this village was limited to. <b>Superseded</b> by
        /// <see cref="HeadmanJurisdictions"/>, which can express a village with several
        /// headmen and a headman over one section. Still here only so the readers that have
        /// not been moved across yet keep compiling; the migration that drops it will backfill
        /// whatever it holds as a whole-village jurisdiction.
        /// </summary>
        public Guid? HeadsmenId { get; set; }

        public Headsman? Headsmen { get; set; }
        public ICollection<VillageSection> Sections { get; set; } = new List<VillageSection>();

        /// <summary>
        /// Every headman jurisdiction that falls in this village, whether over the whole
        /// village or over one of its sections.
        /// </summary>
        /// <remarks>
        /// Replaces <c>HeadsmenId</c>, which held exactly one headman per village and so could
        /// not express a village governed in sections, or one with more than one headman. The
        /// column is dropped by the HeadmanJurisdiction migration, which backfills whatever it
        /// held as a whole-village jurisdiction.
        /// </remarks>
        public ICollection<HeadmanJurisdiction> HeadmanJurisdictions { get; set; } = new List<HeadmanJurisdiction>();

        /// <summary>
        /// Helper property for navigating to the respective location.
        /// </summary>
        public string GoogleMapsUrl => $"https://www.google.com/maps?q={Latitude},{Longitude}";

        #region IEntity

        /// <summary>
        /// Gets or sets the unique identifier for the Village.
        /// </summary>
        public Guid Id { get; set; } = Guid.NewGuid();

        /// <summary>
        /// Gets or sets the name of the Village.
        /// </summary>
        [MaxLength(150)]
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
