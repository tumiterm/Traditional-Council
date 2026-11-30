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
using Microsoft.AspNetCore.Mvc.ModelBinding;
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
        [Required(ErrorMessage = "A village name is required.")]
        [StringLength(150, ErrorMessage = "A village name may be at most 150 characters.")]
        public string Name { get; set; }

        /// <summary>
        /// Gets or sets the description of the village.
        /// </summary>
        [StringLength(500, ErrorMessage = "A description may be at most 500 characters.")]
        public string? Description { get; set; }

        /// <summary>
		/// Gets or sets the population of the Village.
		/// </summary>
        /// <remarks>
        /// An integer, as the entity stores it. This was a <c>double</c>, which AutoMapper
        /// quietly truncated on the way in - a posted 1200.7 became 1200 with nothing said.
        /// </remarks>
        [Range(0, 100_000_000, ErrorMessage = "A population cannot be negative.")]
        public int Population { get; set; }

        /// <summary>
        /// Gets or sets the amount of land (in hectares) for the Village.
        /// </summary>
        [Range(0, 10_000_000, ErrorMessage = "A land area cannot be negative.")]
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
        /// Gets or sets the Traditional Council the village falls under. Required.
        /// </summary>
        /// <remarks>
        /// <b>The create form never collected this.</b> It offered a "Select Traditional
        /// Leader" dropdown bound to a <c>ChiefId</c> that the village has no column for,
        /// so every submission left this at <see cref="Guid.Empty"/> and the insert died on
        /// <c>FK_Villages_TraditionalCouncil_TraditionalCouncilId</c>. Registering a village
        /// through the screen could not succeed. The entity navigation that sat beside this
        /// is gone: with a bare mapper profile it let a posted form write into the council
        /// through the village.
        /// </remarks>
        [Required(ErrorMessage = "A traditional council must be selected.")]
        public Guid TraditionalCouncilId { get; set; }

        /// <summary>
        /// Gets or sets the Code. Optional; one is generated from the name when blank.
        /// </summary>
        [StringLength(20, ErrorMessage = "A village code may be at most 20 characters.")]
        public string? Code { get; set; }

        /// <summary>
        /// Gets or sets the FoundedDate.
        /// </summary>
        public DateTime FoundedDate { get; set; }

        /// <summary>
        /// Gets or sets the Region.
        /// </summary>
        [StringLength(100, ErrorMessage = "A region may be at most 100 characters.")]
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

        // Province and Municipality are deliberately absent.
        //
        // The form collected both and nothing received them: Village has no column for
        // either, so they were bound and discarded on every registration. They are not being
        // added, because the village's traditional council already carries a Province and a
        // MunicipalityId. Two places holding one fact is how they come to disagree - the same
        // reasoning that put District on the council's list of things to resolve rather than
        // duplicate. The read model fills Province from the council.

        /// <summary>
        /// Gets or sets the stored logo file name. Set by the upload, not by the form.
        /// </summary>
        [BindNever]
        public string? LogoUrl { get; set; }

        /// <summary>
        /// Gets or sets the slogan on the Village.
        /// </summary>
        [StringLength(200, ErrorMessage = "A motto may be at most 200 characters.")]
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
