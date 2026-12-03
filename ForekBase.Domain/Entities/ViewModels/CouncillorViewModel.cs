// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Created By:      IF Oliphant (on IFOliphantPC)
// Created Date:    28/05/2025 13:06 PM
// Purpose:         Defines the Councillor Class

#region Usings
using ForekBase.Domain.Entities.Enums;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using System;
using System.ComponentModel.DataAnnotations;
#endregion

namespace ForekBase.Domain.Entities.ViewModels
{
    /// <summary>
    /// Represents a village nominated and elected councillor.
    /// </summary>
    public record CouncillorViewModel : Common.IPerson
    {
        /// <summary>
        /// Gets or sets the councillor's unique identifier.
        /// </summary>
        /// <remarks>
        /// The model had no identifier at all, so there was nothing an update could be
        /// addressed to - which is part of why no update existed.
        /// </remarks>
        public Guid Id { get; set; }

        /// <summary>
        /// Gets or sets the title of the councillor
        /// </summary>
        public eTitle Title { get; set; }

        /// <summary>
        /// Gets or sets the councillor's last name.
        /// </summary>
        [Required(ErrorMessage = "A surname is required.")]
        [StringLength(100, ErrorMessage = "A surname may be at most 100 characters.")]
        public string LastName { get; set; }

        /// <summary>
        /// Gets or sets the councillor's full name.
        /// </summary>
        [Required(ErrorMessage = "A given name is required.")]
        [StringLength(100, ErrorMessage = "A given name may be at most 100 characters.")]
        public string FullName { get; set; }

        /// <summary>
        /// Gets or sets the councillor's identification number.
        /// </summary>
        [StringLength(32, ErrorMessage = "An ID or passport number may be at most 32 characters.")]
        public string IdNumber { get; set; }

        /// <summary>
        /// The ID number under the name <see cref="Common.IPerson"/> uses, so the councillor
        /// is held to the same identity rules as every other person record.
        /// </summary>
        /// <remarks>
        /// Councillor spells the column <c>IdNumber</c> while the rest of the system uses
        /// <c>IDNumber</c>; this maps one onto the other rather than renaming anything.
        /// </remarks>
        [BindNever]
        public string IDNumber
        {
            get => IdNumber;
            set => IdNumber = value;
        }

        /// <summary>
        /// Gets or sets whether the ID number is a foreign passport rather than a South
        /// African identity number, which skips the structural check.
        /// </summary>
        public bool IsForeignNational { get; set; }

        /// <summary>
        /// Gets or sets the councillor's gender.
        /// </summary>
        public eGender Gender { get; set; }

        /// <summary>
        /// Gets or sets the councillor's race as per South African classification.
        /// </summary>
        public eSouthAfricanRace Race { get; set; }

        /// <summary>
        /// Gets or sets the type of councillor (e.g., Ward, Proportional Representation).
        /// </summary>
        public eCouncillorType CouncillorType { get; set; }

        /// <summary>
        /// Gets or sets the councillor's political party, or blank for an independent.
        /// </summary>
        [StringLength(150, ErrorMessage = "A party affiliation may be at most 150 characters.")]
        public string? PartyAffiliation { get; set; }

        /// <summary>
        /// Gets or sets the councillor's contact phone number.
        /// </summary>
        [StringLength(30, ErrorMessage = "A contact number may be at most 30 characters.")]
        [Phone(ErrorMessage = "That does not look like a phone number.")]
        public string? ContactNumber { get; set; }

        /// <summary>
        /// The municipal electoral ward this councillor holds, where they hold one.
        /// </summary>
        /// <remarks>
        /// Replaces <c>ForcedWardFK</c>, a non-nullable Guid with no foreign key behind it.
        /// Nullable, because a PR councillor is elected across the whole municipality and
        /// holds no ward - which the old column made impossible to express.
        /// </remarks>
        public Guid? WardId { get; set; }

        /// <summary>The ward number, for display.</summary>
        [BindNever]
        public int? WardNumber { get; set; }

        /// <summary>
        /// Gets or sets the councillor's email address.
        /// </summary>
        [StringLength(256, ErrorMessage = "An email address may be at most 256 characters.")]
        [EmailAddress(ErrorMessage = "That does not look like an email address.")]
        public string? Email { get; set; }

        /// <summary>
        /// Gets or sets the unique identifier for the municipality the councillor is associated with.
        /// </summary>
        [Required(ErrorMessage = "A municipality must be selected.")]
        public Guid MunicipalityId { get; set; }

        /// <summary>
        /// The municipality the councillor serves. Filled on the way out; never bound.
        /// </summary>
        /// <remarks>
        /// The service assigned this straight onto the new councillor from the posted model.
        /// Municipalities are shared by every council in the system, so a bare mapper profile
        /// made that a path from one council's form into everyone's data - the same defect
        /// the ward service had.
        /// </remarks>
        [BindNever]
        public Municipality? Municipality { get; set; }

        /// <summary>
        /// The municipality's name, for display, without exposing the entity.
        /// </summary>
        [BindNever]
        public string? MunicipalityName { get; set; }

        /// <summary>
        /// Whether this is a current councillor record.
        /// </summary>
        [BindNever]
        public bool IsActive { get; set; } = true;

        /// <summary>
        /// Gets or sets the start date of the councillor's term.
        /// </summary>
        /// <summary>
        /// Gets or sets the date the councillor was elected or appointed. Optional.
        /// </summary>
        /// <remarks>
        /// Separate from the term start: a councillor elected in November commonly takes
        /// office in December, and only the second was being recorded.
        /// </remarks>
        [DataType(DataType.Date)]
        public DateTime? ElectionDate { get; set; }

        public DateTime TermStartDate { get; set; }

        /// <summary>
        /// Gets or sets the end date of the councillor's term, if applicable.
        /// </summary>
        public DateTime? TermEndDate { get; set; }

        /// <summary>
        /// Gets or sets the appointment status of the councillor (e.g., Active, Inactive).
        /// </summary>
        public eAppointmentStatus AppointmentStatus { get; set; }
    }
}
