// <copyright file="UpdateVillageViewModel.cs" company="Forek ICT Services">
//     Copyright © Forek ICT Services.
// </copyright>
// Created By:      Itumeleng Oliphant - (on DESKTOP-72504AI)
// Created Date:    05/04/2025 19:07 PM
// Purpose:         Defines the UpdateVillageViewModel class

#region Usings
using ForekBase.Domain.Entities.Enums;
using System;
using System.ComponentModel.DataAnnotations;
#endregion

namespace ForekBase.Domain.Entities.ViewModels.Village
{
    /// <summary>
    /// Represents the data required to update an existing village.
    /// </summary>
    /// <remarks>
    /// <para>
    /// This used to hold two members: <c>Name</c>, and a <c>CheifId</c> whose spelling matched
    /// nothing on the entity and so was silently dropped by the mapper. Since the service
    /// updates the village by mapping this model onto it, <b>the name was the only thing
    /// about a village that could ever be corrected</b> - not its description, region,
    /// founding date, language, culture, tribe, population, land area, motto or position. In
    /// practice not even that, because no screen posted to the update action at all.
    /// </para>
    /// <para>
    /// The code is not here: it identifies the village on letters and in dropdowns, and is
    /// unique, so it is assigned once and kept. Neither is the council: moving a village to
    /// another traditional council is a transfer, not a detail edit.
    /// </para>
    /// </remarks>
    public record UpdateVillageViewModel
    {
        /// <summary>
        /// Gets or sets the updated name of the village.
        /// </summary>
        [Required(ErrorMessage = "A village name is required.")]
        [StringLength(150, ErrorMessage = "A village name may be at most 150 characters.")]
        public string Name { get; set; }

        /// <summary>
        /// Gets or sets the description of the village.
        /// </summary>
        [StringLength(500, ErrorMessage = "A description may be at most 500 characters.")]
        public string? Description { get; set; }

        /// <summary>
        /// Gets or sets the region the village sits in.
        /// </summary>
        [StringLength(100, ErrorMessage = "A region may be at most 100 characters.")]
        public string? Region { get; set; }

        /// <summary>
        /// Gets or sets the date the village was founded.
        /// </summary>
        [DataType(DataType.Date)]
        public DateTime FoundedDate { get; set; }

        /// <summary>
        /// Gets or sets the language spoken in the village.
        /// </summary>
        public eLanguage Language { get; set; }

        /// <summary>
        /// Gets or sets the village's culture.
        /// </summary>
        public eCulture Culture { get; set; }

        /// <summary>
        /// Gets or sets the village's tribe.
        /// </summary>
        public eTribes Tribe { get; set; }

        /// <summary>
        /// Gets or sets the village's population.
        /// </summary>
        [Range(0, 100_000_000, ErrorMessage = "A population cannot be negative.")]
        public int Population { get; set; }

        /// <summary>
        /// Gets or sets the village's land area, in hectares.
        /// </summary>
        [Range(0, 10_000_000, ErrorMessage = "A land area cannot be negative.")]
        public double LandHectares { get; set; }

        /// <summary>
        /// Gets or sets the village's motto.
        /// </summary>
        [StringLength(200, ErrorMessage = "A motto may be at most 200 characters.")]
        public string? Moto { get; set; }

        /// <summary>
        /// Gets or sets the village's latitude.
        /// </summary>
        public double Latitude { get; set; }

        /// <summary>
        /// Gets or sets the village's longitude.
        /// </summary>
        public double Longitude { get; set; }
    }
}
