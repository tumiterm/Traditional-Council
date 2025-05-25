// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Created By:      IF Oliphant (on IFOliphantPC)
// Created Date:    03/12/2025 09:13 PM
// Purpose:         Defines the ChiefViewModel Class


#region Usings
using ForekBase.Domain.Entities.Enums;
using System;
using System.Collections.Generic;
using System.Linq;
#endregion

namespace ForekBase.Domain.Entities.ViewModels
{
    public record ChiefViewModel
    {
        /// <summary>
        /// Gets or sets the Primary Key.
        /// </summary>
        public Guid Id { get; set; }

        /// <summary>
        /// Gets or sets the Title of the Chief.
        /// </summary>
        public eTitle Title { get; set; }

        /// <summary>
        /// Gets or sets the name of the Chief.
        /// </summary>
        public string Name { get; set; }

        /// <summary>
        /// Gets or sets the LastName of the Chief.
        /// </summary>
        public string LastName { get; set; }

        /// <summary>
        /// Gets or sets the IDNumber of the Chief.
        /// </summary>
        public string IDNumber { get; set; }

        /// <summary>
        /// Gets or sets the Gender of the Chief.
        /// </summary>
        public eGender Gender { get; set; }

        /// <summary>
        /// Gets or sets the Tribe of the Chief.
        /// </summary>
        public eTribes Tribe { get; set; }

        /// <summary>
        /// Gets or sets the collection of villages the Chief oversees.
        /// </summary>
        public List<Entities.Village> Villages { get; set; } = new();

        /// <summary>
        /// Gets the total hectares of land managed by the Chief across all villages.
        /// </summary>
        public double TotalLandHectares => Villages.Sum(v => v.LandHectares);

        /// <summary>
        /// Gets the total population across all villages the Chief oversees.
        /// </summary>
        public int TotalPopulation => Villages.Sum(v => v.Population);


        /// <summary>
        /// Gets the biography of the Traditional Leader.
        /// </summary>
        public string Biography { get; set; }
    }
}
