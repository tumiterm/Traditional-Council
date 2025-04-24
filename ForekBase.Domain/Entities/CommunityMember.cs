// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Created By:      IF Oliphant (on IFOliphantPC)
// Created Date:    06/12/2024 21:33 PM
// Purpose:         Defines the CommunityMember Class

#region Usings
using ForekBase.Domain.Entities.Common;
using ForekBase.Domain.Entities.Enums;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations.Schema;
#endregion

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
        /// Gets or sets the full name of the Community Member.
        /// </summary>
        public string FullName { get; set; }
        public string LastName { get; set; }
        public eGender Gender { get; set; }
        public eTitle Title { get; set; }
        public string IDNumber { get; set; }
        public bool IsForeigner { get; set; }
        public bool IsDisabled { get; set; }
        public Guid ContactDetailsId { get; set; }
        public ContactDetails ContactDetails { get; set; }
        public Guid QualificationId { get; set; }
        public Qualification Qualification { get; set; }
        public Guid AddressId { get; set; }
        public int YearOfDwellership { get; set; }
        public eSouthAfricanRace Race { get; set; }

        public Address Address { get; set; }
        public Guid FamilyId { get; set; }
        public Family Family { get; set; }
        public Guid? SpouseId { get; set; }
        public CommunityMember Spouse { get; set; }
        public List<CommunityMember> Children { get; set; } = new();
        public bool IsEmployed { get; set; }
        public string? Occupation { get; set; }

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
