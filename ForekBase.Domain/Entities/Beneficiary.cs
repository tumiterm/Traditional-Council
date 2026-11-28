// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Created By:      IF Oliphant (on IFOliphantPC)
// Created Date:    10/08/2025 19:11 PM
// Purpose:         Defines the Beneficiary Class

#region Usings
using ForekBase.Domain.Entities.Common;
using ForekBase.Domain.Entities.Enums;
using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
#endregion

namespace ForekBase.Domain.Entities
{
    #nullable enable

    /// <summary>
    /// Represents a person who is designated as a beneficiary for a Community Member.
    /// </summary>
    /// <remarks>
    /// A Beneficiary record typically denotes someone who will receive benefits, payments,
    /// or inherit rights related to a CommunityMember (for example: next-of-kin, dependent, nominee).
    /// This entity is intentionally designed to be flexible and include contact details,
    /// relationship type, share percentage, and basic audit fields.
    /// </remarks>
    [Table("Beneficiaries", Schema = "MasterData")]
    public class Beneficiary : IEntity
    {
        /// <summary>
        /// Primary key for the Beneficiary record.
        /// </summary>
        public Guid Id { get; set; } = Guid.NewGuid();  

        /// <summary>
        /// Foreign key referencing the <see cref="CommunityMember"/> that this beneficiary belongs to.
        /// </summary>
        /// <remarks>
        /// This must point to an existing CommunityMember.Id. Configure cascade or restrict behavior
        /// in the DbContext / migration as appropriate for your business rules.
        /// </remarks>
        [Required]
        public Guid CommunityMemberId { get; set; }

        /// <summary>
        /// Navigation property to the related <see cref="CommunityMember"/>.
        /// </summary>
        /// <remarks>
        /// This property is populated when using eager / lazy loading via EF Core.
        /// </remarks>
        [ForeignKey(nameof(CommunityMemberId))]
        public virtual CommunityMember? CommunityMember { get; set; }

        /// <summary>
        /// Beneficiary's first name.
        /// </summary>
        [Required]
        [MaxLength(100)]
        public string FirstName { get; set; } = string.Empty;

        /// <summary>
        /// Beneficiary's last name / family name.
        /// </summary>
        [Required]
        [MaxLength(100)]
        public string LastName { get; set; } = string.Empty;

        /// <summary>
        /// Optional other names or middle names.
        /// </summary>
        [MaxLength(100)]
        public string? OtherNames { get; set; }

        /// <summary>
        /// The beneficiary's gender.
        /// </summary>
        public eGender? Gender { get; set; }

        /// <summary>
        /// Beneficiary's date of birth. Use <c>null</c> if unknown.
        /// </summary>
        /// <remarks>
        /// Helpful for age checks and eligibility rules.
        /// </remarks>
        public DateTime? DateOfBirth { get; set; }

        /// <summary>
        /// Relationship between the CommunityMember and this Beneficiary (e.g., Spouse, Child).
        /// </summary>
        [Required]
        public eRelationshipType Relationship { get; set; } = eRelationshipType.Other;

        /// <summary>
        /// Percent share for this beneficiary (0–100). Use when multiple beneficiaries share benefits.
        /// </summary>
        /// <remarks>
        /// Nullable to indicate 'not applicable' in contexts where percentage sharing is not used.
        /// </remarks>
        [Range(0, 100)]
        // EF leaves an unconfigured decimal at decimal(18,2) and warns that values may be
        // silently truncated. A share is 0-100 with two decimals.
        [Column(TypeName = "decimal(5,2)")]
        public decimal? PercentageShare { get; set; }

        /// <summary>
        /// Gets or sets the address of the beneficiary
        /// </summary>
        // AddressId and ContactId are both nullable, so these navigations are too. They
        // were declared non-nullable, which misrepresented a beneficiary captured without
        // an address or contact details.
        public Address? Address { get; set; }

        /// <summary>
        /// Gets or sets the contact details of the beneficiary
        /// </summary>
        public Contact? Contact { get; set; }

        /// <summary>
        /// Gets or sets the unique identifier of the associated contact.
        /// This links the beneficiary to a person or organization record.
        /// </summary>
        public Guid? ContactId { get; set; }

        /// <summary>
        /// Gets or sets the unique identifier of the associated address.
        /// This links the beneficiary to a specific address record.
        /// </summary>
        public Guid? AddressId { get; set; }

        /// <summary>
        /// Optional national id or passport number for identity verification.
        /// </summary>
        [MaxLength(50)]
        public string? IdNumber { get; set; }

        /// <summary>
        /// Indicates whether this beneficiary is the primary beneficiary.
        /// Only one beneficiary per CommunityMember should typically be primary — enforce via business logic.
        /// </summary>
        public bool IsPrimary { get; set; } = false;

        /// <summary>
        /// Any additional notes or comments regarding the beneficiary (medical, legal, special instructions).
        /// </summary>
        [MaxLength(2000)]
        public string? Notes { get; set; }

        #region IEntity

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
