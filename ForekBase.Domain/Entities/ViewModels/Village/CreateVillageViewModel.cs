// <copyright file="VillageViewModel.cs" company="Forek ICT Services">
//     Copyright © Forek ICT Services.
// </copyright>
// Created By:      Itumeleng Oliphant - (on DESKTOP-72504AI)
// Created Date:    05/04/2025 19:07 PM
// Purpose:         Defines the VillageViewModel class

#region Usings
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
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
        public List<Headsman> Headsman { get; set; } = new();

        /// <summary>
        /// Gets or sets the Traditional Council appointed to the Village.
        /// </summary>
        public TraditionalCouncil TraditionalCouncil { get; set; }

        /// <summary>
        /// Gets or sets the families on the Village.
        /// </summary>
        public List<Family> Family { get; set; } = new();

    }

}
