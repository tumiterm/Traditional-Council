// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Created By:      IF Oliphant (on IFOliphantPC)
// Created Date:    10/08/2025 19:35 PM
// Purpose:         Defines the BeneficiaryViewModel

#region Usings
using ForekBase.Domain.Entities.Enums;
using System;
using System.ComponentModel.DataAnnotations;
#endregion

namespace ForekBase.Domain.Entities.ViewModels
{
    /// <summary>
    /// ViewModel used for creating, editing, and displaying <see cref="Beneficiary"/> data in the UI.
    /// </summary>
    /// <remarks>
    /// The ViewModel omits navigation objects to keep the payload light for UI binding
    /// and includes additional UI-friendly properties such as <see cref="FullName"/>.
    /// </remarks>
    public record BeneficiaryViewModel
    {
        /// <summary>
        /// Unique identifier for the beneficiary (for updates/edits).
        /// </summary>
        public Guid Id { get; set; }

        /// <summary>
        /// The ID of the <see cref="CommunityMember"/> this beneficiary is linked to.
        /// </summary>
        [Required(ErrorMessage = "Community Member is required.")]
        public Guid CommunityMemberId { get; set; }

        /// <summary>
        /// First name of the beneficiary.
        /// </summary>
        [Required(ErrorMessage = "First Name is required.")]
        [MaxLength(100, ErrorMessage = "First Name cannot exceed 100 characters.")]
        public string FirstName { get; set; } = string.Empty;

        /// <summary>
        /// Last name of the beneficiary.
        /// </summary>
        [Required(ErrorMessage = "Last Name is required.")]
        [MaxLength(100, ErrorMessage = "Last Name cannot exceed 100 characters.")]
        public string LastName { get; set; } = string.Empty;

        /// <summary>
        /// Optional middle or other names.
        /// </summary>
        [MaxLength(100, ErrorMessage = "Other Names cannot exceed 100 characters.")]
        public string? OtherNames { get; set; }

        /// <summary>
        /// Gender of the beneficiary.
        /// </summary>
        public eGender? Gender { get; set; }

        /// <summary>
        /// Date of birth of the beneficiary.
        /// </summary>
        [DataType(DataType.Date)]
        public DateTime? DateOfBirth { get; set; }

        /// <summary>
        /// Relationship type between the beneficiary and the community member.
        /// </summary>
        [Required(ErrorMessage = "Relationship is required.")]
        public eRelationshipType Relationship { get; set; }

        /// <summary>
        /// Share percentage assigned to the beneficiary (0–100).
        /// </summary>
        [Range(0, 100, ErrorMessage = "Percentage Share must be between 0 and 100.")]
        public decimal? PercentageShare { get; set; }

        /// <summary>
        /// Contact phone number for the beneficiary.
        /// </summary>
        [MaxLength(30, ErrorMessage = "Contact Number cannot exceed 30 characters.")]
        public string? ContactNumber { get; set; }

        /// <summary>
        /// Email address of the beneficiary.
        /// </summary>
        [MaxLength(254)]
        [EmailAddress(ErrorMessage = "Invalid Email Address.")]
        public string? Email { get; set; }

        /// <summary>
        /// Physical or postal address of the beneficiary.
        /// </summary>
        [MaxLength(500, ErrorMessage = "Address cannot exceed 500 characters.")]
        public string? Address { get; set; }

        /// <summary>
        /// National ID or passport number of the beneficiary.
        /// </summary>
        [MaxLength(50, ErrorMessage = "ID Number cannot exceed 50 characters.")]
        public string? IdNumber { get; set; }

        /// <summary>
        /// Indicates if the beneficiary is the primary beneficiary.
        /// </summary>
        public bool IsPrimary { get; set; }

        /// <summary>
        /// Additional notes or comments about the beneficiary.
        /// </summary>
        [MaxLength(2000, ErrorMessage = "Notes cannot exceed 2000 characters.")]
        public string? Notes { get; set; }

    }
}
