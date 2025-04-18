// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Created By:      IF Oliphant (on IFOliphantPC)
// Created Date:    06/12/2024 21:33 PM
// Purpose:         Defines the Chief Class

#region Using Directive
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations.Schema;
using System.Linq;
using ForekBase.Domain.Entities.Common;
using ForekBase.Domain.Entities.Enums;
#endregion

namespace ForekBase.Domain.Entities
{
    /// <summary>
    /// Represents a Chief who oversees multiple villages.
    /// </summary>
    
    [Table("Chief", Schema = "MasterData")]
    public class Chief : IEntity
	{
		/// <summary>
		/// Gets or sets the unique identifier for the Chief.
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
        public List<Village> Villages { get; set; } = new List<Village>();

		/// <summary>
		/// Gets the total hectares of land managed by the Chief across all villages.
		/// </summary>
		public double TotalLandHectares => Villages.Sum(v => v.LandHectares);

		/// <summary>
		/// Gets the total population across all villages the Chief oversees.
		/// </summary>
		public int TotalPopulation => Villages.Sum(v => v.Population);

        public string Biography { get; set; }

        #region IEntity
        public string CreatedBy {  get; set; }
        public DateTime CreatedOn { get; set; }
        public string ModifiedBy { get; set; }
        public DateTime ModifiedOn { get; set; }
        public bool IsActive { get; set; }
        public string Version { get; set; }
        #endregion
    }

}
