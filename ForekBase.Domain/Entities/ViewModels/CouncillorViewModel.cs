// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Created By:      IF Oliphant (on IFOliphantPC)
// Created Date:    28/05/2025 13:06 PM
// Purpose:         Defines the Councillor Class

#region Usings
using ForekBase.Domain.Entities.Enums;
using System;
#endregion

namespace ForekBase.Domain.Entities.ViewModels
{
    /// <summary>
    /// Represents a village nominated and elected councillor.
    /// </summary>
    public record CouncillorViewModel
    {
        /// <summary>
        /// Gets or sets the title of the councillor
        /// </summary>
        public eTitle Title { get; set; }

        /// <summary>
        /// Gets or sets the councillor's last name.
        /// </summary>
        public string LastName { get; set; }

        /// <summary>
        /// Gets or sets the councillor's full name.
        /// </summary>
        public string FullName { get; set; }

        /// <summary>
        /// Gets or sets the councillor's identification number.
        /// </summary>
        public string IdNumber { get; set; }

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
        /// Gets or sets the councillor's political party affiliation.
        /// </summary>
        public string PartyAffiliation { get; set; }

        /// <summary>
        /// Gets or sets the councillor's contact phone number.
        /// </summary>
        public string ContactNumber { get; set; }

        /// <summary>
        /// Gets or sets the foreign key identifier for the ward the councillor is associated with.
        /// </summary>
        public Guid ForcedWardFK { get; set; }

        /// <summary>
        /// Gets or sets the councillor's email address.
        /// </summary>
        public string Email { get; set; }

        /// <summary>
        /// Gets or sets the unique identifier for the municipality the councillor is associated with.
        /// </summary>
        public Guid MunicipalityId { get; set; }

        /// <summary>
        /// Gets or sets the municipality object associated with the councillor.
        /// </summary>
        public Municipality Municipality { get; set; }

        /// <summary>
        /// Gets or sets the start date of the councillor's term.
        /// </summary>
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
