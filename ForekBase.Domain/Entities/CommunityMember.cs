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
        /// Gets or sets the traditional council this resident lives under, derived from
        /// <see cref="VillageId"/>.
        /// </summary>
        /// <remarks>
        /// <para>
        /// Phase H. A resident's council is a fact about their village, not about them, so this
        /// column is a <b>denormalisation and nothing else</b>: it is never set by a service, a
        /// controller or a form. <c>ApplicationDbContext.StampCouncilFromVillage</c> derives it
        /// from the village on every insert and on every change of village, which is the same
        /// reasoning the shadow tenant column is stamped centrally for — a column no caller can
        /// set is a column no caller can get wrong or forget.
        /// </para>
        /// <para>
        /// It exists because a query filter has to read a column <i>on the row</i>. The obvious
        /// alternative, comparing <c>Village.TraditionalCouncilId</c> through the navigation,
        /// is the trap Phase H already fell into once: EF Core inner-joins a required
        /// navigation, so the scoping would be a side effect of the join's shape rather than a
        /// property of the data, and it would silently drop rows wherever the join was not
        /// there to be made. A security property that holds because of a join's shape is not a
        /// security property.
        /// </para>
        /// <para>
        /// Residents were readable across every council within a tenant until this: nothing in
        /// <c>CommunityMembersService</c> mentioned a council at all, so a confined clerk
        /// browsing the residents' register saw every resident the installation held. That is
        /// Module 03's requirements 73 and 75, and it is the register the member registration
        /// picker had to be patched for in its own right.
        /// </para>
        /// </remarks>
        public Guid TraditionalCouncilId { get; set; }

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
