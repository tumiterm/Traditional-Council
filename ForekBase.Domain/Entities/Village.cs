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
     
    [Table("Village", Schema = "MasterData")]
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
		/// Gets or sets the amount of land (in hectares) for the Village.
		/// </summary>
		public double LandHectares { get; set; }

		/// <summary>
		/// Gets or sets the population of the Village.
		/// </summary>
		public int Population { get; set; }

        /// <summary>
        /// Gets or sets the Chief appointed to the Village.
        /// </summary>
        public Chief Chief { get; set; }

        [ForeignKey(nameof(Chief))]
        public Guid ChiefId { get; set; }

        /// <summary>
        /// Gets or sets the Headsman appointed to the Village.
        /// </summary>
        public Headsman Headsman { get; set; }

		[ForeignKey(nameof(Headsman))]
        public Guid HeadsmanId { get; set; }


        /// <summary>
        /// Gets or sets the list of community members within the Village.
        /// </summary>
        public List<CommunityMember> CommunityMembers { get; set; } = new List<CommunityMember>();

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
