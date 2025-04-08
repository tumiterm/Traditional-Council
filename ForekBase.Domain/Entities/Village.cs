// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Created By:      IF Oliphant (on IFOliphantPC)
// Created Date:    06/12/2024 21:33 PM
// Purpose:         Defines the Village Class

#region Usings
using ForekBase.Domain.Entities.Common;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations.Schema;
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
		/// Gets or sets the unique identifier for the Village.
		/// </summary>
		public Guid Id { get; set; }

		/// <summary>
		/// Gets or sets the name of the Village.
		/// </summary>
		public string Name { get; set; }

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

        #region IEntity
        public string CreatedBy { get; set; }
        public DateTime CreatedOn { get; set; }
        public string ModifiedBy { get; set; }
        public DateTime ModifiedOn { get; set; }
        public bool IsActive { get; set; }
        public string Version { get; set; }

        #endregion
    }

}
