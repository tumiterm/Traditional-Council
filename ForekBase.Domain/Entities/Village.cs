// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Created By:      IF Oliphant (on IFOliphantPC)
// Created Date:    06/12/2024 21:33 PM
// Purpose:         Defines the Village Class

#region Usings
using ForekBase.Domain.Entities.Common;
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
    public class Village : IEntity
	{
        /// <summary>
		/// Gets or sets the Description.
		/// </summary>
        public string? Description { get; set; }

        /// <summary>
		/// Gets or sets the Code.
		/// </summary>
        public string? Code { get; set; }

        /// <summary>
        /// Gets or sets the FoundedDate.
        /// </summary>
        public DateTime FoundedDate { get; set; }

        /// <summary>
        /// Gets or sets the Region.
        /// </summary>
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
		/// Gets or sets the ChiefId FK.
		/// </summary>
        [ForeignKey(nameof(Chief))]
        public Guid ChiefId { get; set; }

        /// <summary>
        /// Gets or sets the ChiefId navigation property.
        /// </summary>
        public CommunityMember Chief { get; set; }

        /// <summary>
        /// Gets or sets the amount of land (in hectares) for the Village.
        /// </summary>
        public double LandHectares { get; set; }

		/// <summary>
		/// Gets or sets the population of the Village.
		/// </summary>
		public int Population { get; set; }

        /// <summary>
        /// Gets or sets the Headsman appointed to the Village.
        /// </summary>
        public List<Headsman> Headsman { get; set; } = new();

        /// <summary>
        /// Gets or sets the Traditional Council appointed to the Village.
        /// </summary>
        public TraditionalCouncil TraditionalCouncil { get; set; }

        /// <summary>
        /// Gets or sets the families on the Village.
        /// </summary>
        public List<Family> Family { get; set; } = new();

        /// <summary>
        /// Gets or sets the Province on the Village.
        /// </summary>
        public eProvince Province { get; set; }

        /// <summary>
        /// Gets or sets the Logo on the Village.
        /// </summary>
        public string? LogoUrl { get; set; }

        /// <summary>
        /// Gets or sets the slogan on the Village.
        /// </summary>
        public string? Moto { get; set; }

        /// <summary>
        /// Gets or sets the Latitude on the Village.
        /// </summary>
        public double Latitude { get; set; }

        /// <summary>
        /// Gets or sets the Longitude on the Village.
        /// </summary>
        public double Longitude { get; set; }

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
