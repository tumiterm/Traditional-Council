// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Created By:      IF Oliphant (on IFOliphantPC)
// Created Date:    21/04/2025 17:13 PM
// Purpose:         Defines the CommunityMemberViewModel Class

#region Usings
using ForekBase.Domain.Entities.Enums;
using System;
#endregion

namespace ForekBase.Domain.Entities.ViewModels.Community
{
    /// <summary>
    /// Represents a flattened view model for a community member, including contact and address details.
    /// </summary>
    public record CommunityMemberViewModel
    {
        /// <summary>
        /// Gets or sets the unique identifier for the community member.
        /// </summary>
        public Guid Id { get; set; }

        /// <summary>
        /// Gets or sets the full name of the community member.
        /// </summary>
        public string FullName { get; set; }

        /// <summary>
        /// Gets or sets the last name of the community member.
        /// </summary>
        public string LastName { get; set; }

        /// <summary>
        /// Gets or sets the gender of the community member.
        /// </summary>
        public eGender Gender { get; set; }

        /// <summary>
        /// Gets or sets the race of the community member.
        /// </summary>
        public eSouthAfricanRace Race { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the community member is a foreigner.
        /// </summary>
        public bool IsForeigner { get; set; }

        /// <summary>
        /// Gets or sets the date of birth of the community member.
        /// </summary>
        public DateTime DateOfBirth { get; set; }

        // ----- Contact Details -----

        /// <summary>
        /// Gets or sets the email address of the community member.
        /// </summary>
        public string Email { get; set; }

        /// <summary>
        /// Gets or sets the phone number of the community member.
        /// </summary>
        public string PhoneNumber { get; set; }

        // ----- Address Details -----

        /// <summary>
        /// Gets or sets the street line of the community member's address.
        /// </summary>
        public string StreetLine { get; set; }

        /// <summary>
        /// Gets or sets the suburb or town of the community member's address.
        /// </summary>
        public string Suburb { get; set; }

        /// <summary>
        /// Gets or sets the city of the community member's address.
        /// </summary>
        public string City { get; set; }

        /// <summary>
        /// Gets or sets the postal code of the community member's address.
        /// </summary>
        public int PostalCode { get; set; }

        /// <summary>
        /// Gets or sets the province of the community member's address.
        /// </summary>
        public eProvince Province { get; set; }

        /// <summary>
        /// Gets or sets the country of the community member's address.
        /// </summary>
        public string Country { get; set; }

        /// <summary>
        /// Gets or sets the identifier of the spouse of this community member, if any.
        /// </summary>
        public Guid? SpouseId { get; set; }

        /// <summary>
        /// Gets or sets the number of children linked to the community member.
        /// </summary>
        public int NumberOfChildren { get; set; }

        /// <summary>
        /// Gets or sets the identifier of the qualification of this community member.
        /// </summary>
        public Guid QualificationId { get; set; }

        /// <summary>
        /// Gets or sets the disability status community member's.
        /// </summary>
        public bool IsDisabled { get; set; }

        /// <summary>
        /// Gets or sets the title of the community member.
        /// </summary>
        public eTitle Title { get; set; }

        /// <summary>
        /// Gets or sets the ID/Passport Number of the community member.
        /// </summary>
        public string IDNumber { get; set; }

        /// <summary>
        /// Gets or sets the employment status of the community member.
        /// </summary>
        public bool IsEmployed { get; set; }

        /// <summary>
        /// Gets or sets the Year the member started staying in the village.
        /// </summary>
        public int YearOfOccupancy { get; set; }

        /// <summary>
        /// Gets or sets the occupation of the community member.
        /// </summary>
        public string? Occupation { get; set; }

        // ----- Qualification Details -----

        /// <summary>
        /// Gets or sets the QualificationName of the community member.
        /// </summary>
        public string QualificationName { get; set; }

        /// <summary>
        /// Gets or sets the Qualification Status of the community member.
        /// </summary>
        public eStatus Status { get; set; }

        /// <summary>
        /// Gets or sets the whether the member has a post matric qualification.
        /// </summary>
        public bool HasPostMatricQualification { get; set; }

        /// <summary>
        /// Gets or sets the highest grade passed of the community member.
        /// </summary>
        public eGrade HighestGradePassed { get; set; }

        /// <summary>
        /// Gets or sets the high school name of the community member.
        /// </summary>
        public string HighSchoolName { get; set; }
        public Guid WardId { get; set; }
        public Ward Ward { get; set; }
        public Guid VillageId { get; set; }
        public Entities.Village Village { get; set; }
        public Qualification Qualification { get; set; }

        /// <summary>
        /// Gets or sets the Ward Navigation Property of the Municipality.
        /// </summary>
        public Municipality Municipality { get; set; }

        /// <summary>
        /// Gets or sets the Addres Navigation Property of the Community Member.
        /// </summary>
        public Address Address { get; set; }

        /// <summary>
        /// Gets or sets the Navigation Property of the Community Member.
        /// </summary>
        public ContactDetails ContactDetails { get; set; }

        /// <summary>
        /// Indicates whether the community member is deceased.
        /// </summary>
        public bool IsDeceased { get; set; } = false;


    }

}
