// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Created By:      IF Oliphant (on IFOliphantPC)
// Created Date:    06/12/2024 21:33 PM
// Purpose:         Defines the CommunityMember Class

#region Usings
using ForekBase.Domain.Entities.Common;
using ForekBase.Domain.Entities.Enums;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
#endregion

namespace ForekBase.Domain.Entities
{
    /// <summary>
    /// Represents a member of the community living in a village.
    /// </summary>
    /// 
    [Table("Members", Schema = "MasterData")]
    // IDNumber is the natural key callers search on (GetCommunityMemberByIdNumberAsync)
    // and was previously unindexed nvarchar(max), so every lookup was a full table scan.
    //
    // Deliberately NOT unique: once tenancy lands an ID number is unique *per tenant*,
    // not globally, so a global unique index would have to be dropped again. Existing
    // data may also already hold duplicates. Uniqueness is enforced in the service.
    [Index(nameof(IDNumber))]
    public class CommunityMember : IEntity, IPerson
	{
		/// <summary>
		/// Gets or sets the unique identifier for the Community Member.
		/// </summary>
		public Guid Id { get; set; }

        /// <summary>
        /// Gets or sets the full name of the Community Member.
        /// </summary>
        [MaxLength(100)]
        public string FullName { get; set; }

        /// <summary>
        /// Gets or sets the last name of the Community Member.
        /// </summary>
        [MaxLength(100)]
        public string LastName { get; set; }

        /// <summary>
        /// Gets or sets the gender of the Community Member.
        /// </summary>
        public eGender Gender { get; set; }

        /// <summary>
        /// Gets or sets the title of the Community Member.
        /// </summary>
        public eTitle Title { get; set; }

        /// <summary>
        /// Gets or sets the RSA ID Number of the Community Member.
        /// </summary>
        [MaxLength(32)]
        public string IDNumber { get; set; }

        /// <summary>
        /// Gets or sets Nationality Status of the Community Member.
        /// </summary>
        public bool IsForeigner { get; set; }

        /// <summary>
        /// Gets or sets the Disability Status of the Community Member.
        /// </summary>
        public bool IsDisabled { get; set; }

        /// <summary>
        /// Gets or sets the FK of the Contact Details of the Community Member.
        /// </summary>
        public Guid ContactDetailsId { get; set; }

        /// <summary>
        /// Gets or sets the Navigation Property of the Community Member.
        /// </summary>
        public ContactDetails ContactDetails { get; set; }

        /// <summary>
        /// Gets or sets the FK of the qualification(s) of the Community Member.
        /// </summary>
        public Guid QualificationId { get; set; }

        /// <summary>
        /// Gets or sets the Qualification Navigation Property of the Community Member.
        /// </summary>
        public Qualification Qualification { get; set; }

        /// <summary>
        /// Gets or sets the FK of the Address the Community Member.
        /// </summary>
        public Guid AddressId { get; set; }

        /// <summary>
        /// Gets or sets the Year of Dwellership of the Community Member.
        /// </summary>
        public int YearOfDwellership { get; set; }

        /// <summary>
        /// Gets or sets the Race of the Community Member.
        /// </summary>
        public eSouthAfricanRace Race { get; set; }

        /// <summary>
        /// Gets or sets the Addres Navigation Property of the Community Member.
        /// </summary>
        public Address Address { get; set; }

        /// <summary>
        /// Gets or sets the FK of the Spouse of the Community Member.
        /// </summary>
        public Guid? SpouseId { get; set; }

        /// <summary>
        /// Gets or sets the Spouse Navigation Property of the Community Member.
        /// </summary>
        public CommunityMember Spouse { get; set; }

        /// <summary>
        /// Gets or sets the List of Children of the Community Member.
        /// </summary>
        public List<CommunityMember> Children { get; set; } = new();

        /// <summary>
        /// Gets or sets the Employment Status of the Community Member.
        /// </summary>
        public bool IsEmployed { get; set; }

        /// <summary>
        /// Gets or sets the Occupation of the Community Member.
        /// </summary>
        [MaxLength(100)]
        public string? Occupation { get; set; }

        /// <summary>
        /// Gets or sets the date of birth of the Community Member.
        /// </summary>
        public DateTime DateOfBirth { get; set; }

        /// <summary>
        /// Gets or sets the FK of the Ward of the Community Member.
        /// </summary>
        public Guid WardId { get; set; }

        /// <summary>
        /// Gets or sets the FK of the Municipality.
        /// </summary>
        public Guid? MunicipalityId { get; set; }

        /// <summary>
        /// Gets or sets the Ward Navigation Property of the Community Member.
        /// </summary>
        public Ward Ward { get; set; }

        /// <summary>
        /// Gets or sets the Ward Navigation Property of the Municipality.
        /// </summary>
        public Municipality Municipality { get; set; }

        /// <summary>
        /// Gets or sets the FK of the Village of the Community Member.
        /// </summary>
        public Guid VillageId { get; set; }

        /// <summary>
        /// Gets or sets the Village Navigation Property of the Community Member.
        /// </summary>
        public Village Village { get; set; }

        /// <summary>
        /// Indicates whether the community member is deceased.
        /// </summary>
        public bool IsDeceased { get; set; } = false;

        /// <summary>
        /// Gets or sets the beneficiaries associated with the community member.
        /// </summary>
        public ICollection<Beneficiary> GetBeneficiaries {  get; set; }

        #region IEntity

        /// Gets or sets the name of the member.
        /// </summary>
        [MaxLength(200)]
        public string Name { get; set; }

        /// <summary>
        /// The username or identifier of the user who created the record.
        /// </summary>
        public string CreatedBy { get; set; } = "System";

        /// <summary>
        /// The date and time when the record was created.
        /// </summary>
        public DateTime CreatedOn { get; set; } = DateTime.UtcNow;

        /// <summary>
        /// The username or identifier of the user who last modified the record.
        /// </summary>
        public string ModifiedBy { get; set; } = "System";

        /// <summary>
        /// The date and time when the record was last modified.
        /// </summary>

        public DateTime ModifiedOn { get; set; } = DateTime.UtcNow;

        /// <summary>
        /// Indicates whether the record is currently active.
        /// </summary>
        public bool IsActive { get; set; } = true;

        /// <summary>
        /// The version identifier for tracking changes or updates to the record.
        /// </summary>
        public string Version { get; set; } = "1.0.0";

        #endregion
    }

}
