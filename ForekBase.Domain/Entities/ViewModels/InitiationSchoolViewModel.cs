// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Created By:      IF Oliphant (on IFOliphantPC)
// Created Date:    21/Jun/2025 03:57 PM
// Purpose:         Defines the InitiationSchoolViewModel Class

#region Usings
using ForekBase.Domain.Entities.Enums;
using Microsoft.AspNetCore.Http;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
#endregion

namespace ForekBase.Domain.Entities.ViewModels
{
    /// <summary>
    /// What the initiation schools register shows, and what its form posts.
    /// </summary>
    /// <remarks>
    /// The village, municipality, contact, initiates and permit documents were all carried here
    /// as entities, and the service mapped the whole record onto the stored row. That is how a
    /// school came to be able to approve itself: <c>Status</c>, <c>DateApproved</c>,
    /// <c>DateRegistered</c> and <c>ContactId</c> all arrived from the form and all were
    /// written. The entities are display values now, and approval is its own operation.
    /// </remarks>
    public record InitiationSchoolViewModel
    {
        /// <summary>The school.</summary>
        public Guid Id { get; set; }

        /// <summary>The municipality that issued the practice number, where one is recorded.</summary>
        public Guid? MunicipalityId { get; set; }

        /// <summary>The name of the school.</summary>
        public string Name { get; set; }

        /// <summary>
        /// The village the school stands in. Required: the council it operates under is derived
        /// from it.
        /// </summary>
        public Guid VillageId { get; set; }

        /// <summary>Who oversees initiation at the school.</summary>
        public string LeadInstructorName { get; set; }

        /// <summary>The start of the school's operating period.</summary>
        public DateTime? OperatingFrom { get; set; }

        /// <summary>The end of the school's operating period.</summary>
        public DateTime? OperatingTo { get; set; }

        /// <summary>The practice number issued by the municipality.</summary>
        public string PracticeNumber { get; set; }

        /// <summary>The school's registration fee.</summary>
        [DisplayFormat(DataFormatString = "{0:F2}", ApplyFormatInEditMode = true)]
        public decimal RegistrationFee { get; set; }

        /// <summary>When the school was registered. Set by the service, not the form.</summary>
        public DateTime DateRegistered { get; set; }

        /// <summary>
        /// When the school was approved. Set by the approval operation, not the form: a school
        /// that could post its own approval date could date it before it was registered.
        /// </summary>
        public DateTime? DateApproved { get; set; }

        /// <summary>The school's contact row. Assigned by the service.</summary>
        public Guid ContactId { get; set; }

        /// <summary>The school's telephone number.</summary>
        public string PhoneNumber { get; set; } = string.Empty;

        /// <summary>The school's email address.</summary>
        public string Email { get; set; } = string.Empty;

        /// <summary>Remarks added by an administrator during review.</summary>
        public string AdminRemarks { get; set; }

        /// <summary>
        /// Where the school's approval stands. Changed through its own operation, so that an
        /// edit to a telephone number cannot approve a school.
        /// </summary>
        public eInitiationStatus Status { get; set; }

        /// <summary>The uploaded permit.</summary>
        public IFormFile? PermitFile { get; set; }

        /// <summary>
        /// The stored name of the uploaded permit. Set by the controller from the file itself
        /// and never from the form: it names a file on disk.
        /// </summary>
        public string? FilePath { get; set; }

        /// <summary>The village's name, for display only.</summary>
        public string? VillageName { get; set; }

        /// <summary>The municipality's name, for display only.</summary>
        public string? MunicipalityName { get; set; }

        /// <summary>The province the municipality is in, for display only.</summary>
        public string? MunicipalityProvince { get; set; }

        /// <summary>The initiates placed at this school, for display only.</summary>
        public ICollection<CircumcisionInitiateViewModel> Initiates { get; set; }

        /// <summary>The permits held for this school, for display only.</summary>
        public ICollection<InitiationSchoolPermitDocumentViewModel> PermitDocuments { get; set; }
    }
}
