// <copyright file="VillageViewModel.cs" company="Forek ICT Services">
//     Copyright © Forek ICT Services.
// </copyright>
// Created By:      Itumeleng Oliphant - (on DESKTOP-72504AI)
// Created Date:    05/04/2025 19:07 PM
// Purpose:         Defines the VillageViewModel class

#region Usings
using ForekBase.Domain.Entities.Enums;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.AspNetCore.Http;
#endregion

namespace ForekBase.Domain.Entities.ViewModels.Village
{
    /// <summary>
    /// Represents the data required to create a new village.
    /// </summary>
    public record CreateVillageViewModel
    {
        /// <summary>
        /// Gets or sets the name of the village.
        /// </summary>
        [Required]
        public string Name { get; set; }

        /// <summary>
        /// Gets or sets the description of the village.
        /// </summary>
        public string? Description { get; set; }

        /// <summary>
        /// Gets or sets the identifier of the chief associated with the village, if any.
        /// </summary>
        public Guid? ChiefId { get; set; }

        /// <summary>
		/// Gets or sets the population of the Village.
		/// </summary>
        public double Population { get; set; }

        /// <summary>
        /// Gets or sets the amount of land (in hectares) for the Village.
        /// </summary>
        public double LandHectares { get; set; }

        /// <summary>
        /// Gets or sets the Headsman appointed to the Village.
        /// </summary>
        /// <remarks>
        /// Optional. Where one is chosen, the village is created and the headman is given a
        /// whole-village jurisdiction in the same save. A village may later have several
        /// headmen, assigned per section from the jurisdiction screen.
        /// </remarks>
        public Guid? HeadsmenId { get; set; }

        /// <summary>
        /// Gets or sets the Traditional Council appointed to the Village.
        /// </summary>
        public TraditionalCouncil TraditionalCouncil { get; set; }
        public Guid TraditionalCouncilId { get; set; }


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

        [NotMapped]
        public IFormFile? LogoFile { get; set;}



    }

}
