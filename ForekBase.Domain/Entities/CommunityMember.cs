// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Created By:      IF Oliphant (on IFOliphantPC)
// Created Date:    06/12/2024 21:33 PM
// Purpose:         Defines the CommunityMember Class

using ForekBase.Domain.Entities.Common;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations.Schema;

namespace ForekBase.Domain.Entities
{
    /// <summary>
    /// Represents a member of the community living in a village.
    /// </summary>
    /// 
    [Table("Members", Schema = "MasterData")]
    public class CommunityMember : IEntity
	{
		/// <summary>
		/// Gets or sets the unique identifier for the Community Member.
		/// </summary>
		public Guid Id { get; set; }

        /// <summary>
        /// Gets or sets the Foreign key for Household.
        /// </summary>
        public Guid HouseholdId { get; set; }

        /// <summary>
        /// Gets or sets the full name of the Community Member.
        /// </summary>
        public string FullName { get; set; }
        public string LastName { get; set; }

        public Guid ContactDetailsId { get; set; }
        public ContactDetails ContactDetails { get; set; }

        public Guid AddressId { get; set; }
        public Address Address { get; set; }

        public Guid FamilyId { get; set; }
        public Family Family { get; set; }
        public Guid? SpouseId { get; set; }
        public CommunityMember Spouse { get; set; }
        public List<CommunityMember> Children { get; set; } = new();

        /// <summary>
        /// Gets or sets the date of birth of the Community Member.
        /// </summary>
        public DateTime DateOfBirth { get; set; }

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
