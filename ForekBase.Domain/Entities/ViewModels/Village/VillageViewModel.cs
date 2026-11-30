// <copyright file="VillageViewModel.cs" company="Forek ICT Services">
//     Copyright © Forek ICT Services.
// </copyright>
// Created By:      Itumeleng Oliphant - (on DESKTOP-72504AI)
// Created Date:    05/04/2025 19:06 PM
// Purpose:         Defines the VillageViewModel class

#region Usings
using ForekBase.Domain.Entities.Enums;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
#endregion

namespace ForekBase.Domain.Entities.ViewModels.Village
{
    /// <summary>
    /// Represents the data structure for displaying village information.
    /// </summary>
    public record VillageViewModel
    {
        /// <summary>
        /// Gets or sets the unique identifier of the village.
        /// </summary>
        public Guid Id { get; set; }

        /// <summary>
        /// Gets or sets the name of the village.
        /// </summary>
        public string Name { get; set; }

        /// <summary>
        /// Gets or sets the identifier of the chief associated with the village, if any.
        /// </summary>
        public Guid? AssociativeChiefId { get; set; }

        /// <summary>
        /// Gets or sets the the name(s) of the Chief.
        /// </summary>
        public string? ChiefNames { get; set; }

        public Guid TraditionalCouncilId { get; set; }

        /// <summary>
        /// The council the village falls under. Read only - filled on the way out for the
        /// detail screen, never bound from a post.
        /// </summary>
        [BindNever]
        public TraditionalCouncil TraditionalCouncil { get; set; }

        /// <summary>
        /// Gets or sets whether the village is active. A deactivated village keeps all its
        /// records and stays reachable; it simply drops out of the pickers.
        /// </summary>
        public bool IsActive { get; set; } = true;
        /// <summary>
        /// The headmen whose jurisdiction covers this village, whether over the whole village
        /// or over one of its sections. Replaces the single <c>HeadsmenId</c>, which could not
        /// express a village with more than one headman.
        /// </summary>
        public IReadOnlyList<string> HeadmanNames { get; set; } = new List<string>();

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
        /// Gets or sets the amount of land (in hectares) for the Village.
        /// </summary>
        public double LandHectares { get; set; }

        /// <summary>
        /// Gets or sets the population of the Village.
        /// </summary>
        public int Population { get; set; }

        /// <summary>
        /// Gets or sets the Province the village sits in.
        /// </summary>
        /// <remarks>
        /// Read from the village's traditional council, which is where it is actually
        /// recorded. The village itself has no province column, so this was previously the
        /// enum's default on every village ever shown - the create form collected a province
        /// and nothing received it.
        /// </remarks>
        public eProvince Province { get; set; }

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

        public string? LogoUrl { get; set; }
        public string? Moto { get; set; }

        /// <summary>
        /// A human-readable place name for the village's position, where one is known.
        /// </summary>
        /// <remarks>
        /// No longer filled by a reverse-geocoding lookup on every page view - see
        /// <c>VillageController.VillageInformation</c> for why that was removed.
        /// </remarks>
        public string? PlaceName { get; set; }
    }

}
