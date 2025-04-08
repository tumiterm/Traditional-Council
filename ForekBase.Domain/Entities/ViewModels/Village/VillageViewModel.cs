// <copyright file="VillageViewModel.cs" company="Forek ICT Services">
//     Copyright © Forek ICT Services.
// </copyright>
// Created By:      Itumeleng Oliphant - (on DESKTOP-72504AI)
// Created Date:    05/04/2025 19:06 PM
// Purpose:         Defines the VillageViewModel class

#region Usings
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
        public Guid? ChiefId { get; set; }
    }

}
