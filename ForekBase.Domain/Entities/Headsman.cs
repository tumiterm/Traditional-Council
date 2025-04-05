// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Created By:      IF Oliphant (on IFOliphantPC)
// Created Date:    06/12/2024 21:33 PM
// Purpose:         Defines the Headsman Class

#region Usings
using ForekBase.Domain.Entities.Common;
using ForekBase.Domain.Entities.Enums;
using System;
using System.ComponentModel.DataAnnotations.Schema;
#endregion

namespace ForekBase.Domain.Entities
{
    /// <summary>
    /// Represents the Headsman appointed to manage a village.
    /// </summary>
    
    [Table("Headsman", Schema = "MasterData")]
    public class Headsman : IEntity
	{
		/// <summary>
		/// Gets or sets the unique identifier for the Headsman.
		/// </summary>
		public Guid Id { get; set; }
        public Guid VillageId { get; set; }
        public Village Village { get; set; }
        public Guid CommunityMemberId { get; set; }
        public CommunityMember CommunityMember { get; set; }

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
