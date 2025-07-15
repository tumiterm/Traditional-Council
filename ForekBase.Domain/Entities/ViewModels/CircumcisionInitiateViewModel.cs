// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Created By:      IF Oliphant (on IFOliphantPC)
// Created Date:    21/Jun/2025 03:47 PM
// Purpose:         Defines the CircumcisionInitiate Class

#region Usings
using ForekBase.Domain.Entities.Enums;
using Microsoft.AspNetCore.Http;
using System;
#endregion

namespace ForekBase.Domain.Entities.ViewModels
{
    /// <summary>
    /// Represents an individual who is undergoing or has undergone the circumcision initiation process.
    /// </summary>
    public record CircumcisionInitiateViewModel
    {
        /// <summary>
        /// The unique identifier of the circumcision initiate.
        /// </summary>
        public Guid Id { get; set; }

        /// <summary>
        /// The identifier of the community member undergoing initiation.
        /// </summary>
        public Guid CommunityMemberId { get; set; }

        /// <summary>
        /// The date the initiate was registered for the circumcision process.
        /// </summary>
        public DateTime DateRegistered { get; set; } = DateTime.UtcNow;

        /// <summary>
        /// The start date of the initiate’s initiation process.
        /// </summary>
        public DateTime? InitiationStartDate { get; set; }

        /// <summary>
        /// The expected or actual end date of the initiation process.
        /// </summary>
        public DateTime? InitiationEndDate { get; set; }

        /// <summary>
        /// The current status of the initiate (e.g., Pending, Initiated, Completed).
        /// </summary>
        public eInitiationOutcomes Status { get; set; }

        /// <summary>
        /// The identifier of the initiation school the initiate is assigned to.
        /// </summary>
        public Guid? InitiationSchoolId { get; set; }

        /// <summary>
        /// The associated community member.
        /// </summary>
        public CommunityMember CommunityMember { get; set; }

        /// <summary>
        /// The initiation school assigned to the initiate.
        /// </summary>
        public InitiationSchool InitiationSchool { get; set; }

        /// <summary>
        /// The parental-consent acknowledgement
        /// </summary>
        public bool IsParentalConsentGranted { get; set; }

        /// <summary>
        /// The fatality details if there's any.
        /// </summary>
        public string? FatalityDetail { get; set; }
        public bool HasPaidInitiationFee { get; set; }
        public string? MedicalExaminationFilePath { get; set; }
        public IFormFile MedicalExaminationFile { get; set; }

    }
}
