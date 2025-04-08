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
    /// Represents the data required to update an existing village.
    /// </summary>
    public record UpdateVillageViewModel
    {
        /// <summary>
        /// Gets or sets the updated name of the village.
        /// </summary>
        [Required]
        public string Name { get; set; }

        /// <summary>
        /// Gets or sets the updated identifier of the chief associated with the village, if any.
        /// </summary>
        public Guid? CheifId { get; set; }
    }

}
