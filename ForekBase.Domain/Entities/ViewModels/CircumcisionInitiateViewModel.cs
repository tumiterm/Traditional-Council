// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Created By:      IF Oliphant (on IFOliphantPC)
// Created Date:    22/Jun/2025 13:22 PM
// Purpose:         Defines the CircumcisionInitiateViewModel Class

#region Usings
using ForekBase.Domain.Entities.Enums;
using Microsoft.AspNetCore.Http;
using System;
#endregion

namespace ForekBase.Domain.Entities.ViewModels
{
    /// <summary>
    /// What the initiates register shows, and what its form posts.
    /// </summary>
    /// <remarks>
    /// The community member and the school were carried here as whole entities, which a form
    /// can post into and a two-way AutoMapper profile will write - so registering an initiate
    /// could reach the resident's own record and change it. The names are what the screens
    /// need; the service assigns the entity's columns by hand.
    /// </remarks>
    public record CircumcisionInitiateViewModel
    {
        /// <summary>The initiate record.</summary>
        public Guid Id { get; set; }

        /// <summary>The resident being initiated. Required: his council is this record's.</summary>
        public Guid CommunityMemberId { get; set; }

        /// <summary>When he was registered. Set by the service, not the form.</summary>
        public DateTime DateRegistered { get; set; } = DateTime.UtcNow;

        /// <summary>When his initiation began.</summary>
        public DateTime? InitiationStartDate { get; set; }

        /// <summary>When his initiation ended, or is expected to.</summary>
        public DateTime? InitiationEndDate { get; set; }

        /// <summary>
        /// The outcome. Changed through its own operation rather than on the edit form, because
        /// recording a fatality is not a detail correction.
        /// </summary>
        public eInitiationOutcomes Status { get; set; }

        /// <summary>The school he has been placed at, once he has been placed.</summary>
        public Guid? InitiationSchoolId { get; set; }

        /// <summary>
        /// Whether a parent or guardian has consented in writing. Required below 18 and
        /// meaningless at or above it - see <c>CircumcisionInitiateService</c> for the rule.
        /// </summary>
        public bool IsParentalConsentGranted { get; set; }

        /// <summary>What happened, where the outcome was a fatality.</summary>
        public string? FatalityDetail { get; set; }

        /// <summary>Whether the initiation fee has been paid.</summary>
        public bool HasPaidInitiationFee { get; set; }

        /// <summary>
        /// The stored name of the medical examination certificate. Set by the controller from
        /// the uploaded file and never from the form: it names a file on disk.
        /// </summary>
        public string? MedicalExaminationFilePath { get; set; }

        /// <summary>The uploaded medical examination certificate.</summary>
        public IFormFile MedicalExaminationFile { get; set; }

        /// <summary>The initiate's name, for display only.</summary>
        public string? CommunityMemberName { get; set; }

        /// <summary>His identity number, for display only.</summary>
        public string? IdNumber { get; set; }

        /// <summary>His occupation, for display only.</summary>
        public string? Occupation { get; set; }

        /// <summary>
        /// His date of birth, for display only. The register shows his age beside the age rule
        /// that admitted him, so a clerk can see why consent was or was not needed.
        /// </summary>
        public DateTime? DateOfBirth { get; set; }

        /// <summary>His village, for display only.</summary>
        public string? VillageName { get; set; }

        /// <summary>The school he is placed at, for display only.</summary>
        public string? InitiationSchoolName { get; set; }

        /// <summary>Whether a medical certificate is held, for display only.</summary>
        public bool HasMedicalExamination { get; set; }
    }
}
