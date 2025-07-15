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
    /// Represents a recognized and approved initiation school where circumcision rites take place.
    /// </summary>
    public record InitiationSchoolViewModel
    {
        /// <summary>
        /// The unique identifier of the initiation school.
        /// </summary>
        public Guid Id { get; set; }

        /// <summary>
        /// The municipality details navigation property of the initiation school.
        /// </summary>
        public Guid? MunicipalityId { get; set; }

        /// <summary>
        /// The municipality details administering initiation school.
        /// </summary>
        public Municipality Municipality { get; set; }

        /// <summary>
        /// The name of the initiation school.
        /// </summary>
        public string Name { get; set; }

        /// <summary>
        /// The identifier of the village where the initiation school is located.
        /// </summary>
        public Guid VillageId { get; set; }

        /// <summary>
        /// The name of the person responsible for overseeing initiation activities at the school.
        /// </summary>
        public string LeadInstructorName { get; set; }

        /// <summary>
        /// The starting date of the initiation school's operational period.
        /// </summary>
        public DateTime? OperatingFrom { get; set; }

        /// <summary>
        /// The ending date of the initiation school's operational period.
        /// </summary>
        public DateTime? OperatingTo { get; set; }

        /// <summary>
        /// The ending contact details of the initiation school.
        /// </summary>
        public Contact Contact { get; set; }

        /// <summary>
        /// The practice number issued by the municipality.
        /// </summary>
        public string PracticeNumber { get; set; }

        /// <summary>
        /// The current fee of the school.
        /// </summary>
        [DisplayFormat(DataFormatString = "{0:F2}", ApplyFormatInEditMode = true)]
        public decimal RegistrationFee { get; set; }

        /// <summary>
        /// The date the school was registered in the system.
        /// </summary>
        public DateTime DateRegistered { get; set; }

        /// <summary>
        /// The date the school was approved, if applicable.
        /// </summary>
        public DateTime? DateApproved { get; set; }

        /// <summary>
        /// The ending contact details navigation property of the initiation school.
        /// </summary>
        public Guid ContactId { get; set; }

        /// <summary>
        /// Gets or sets the primary phone number of the municipality.
        /// </summary>
        public string PhoneNumber { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the email address of the municipality.
        /// </summary>
        public string Email { get; set; } = string.Empty;

        /// <summary>
        /// The village details of the initiation school.
        /// </summary>
        public Entities.Village Village { get; set; }

        /// <summary>
        /// The list of initiates enrolled in the initiation school.
        /// </summary>
        public ICollection<CircumcisionInitiate> Initiates { get; set; }

        /// <summary>
        /// Any remarks added by the admin during review or approval.
        /// </summary>
        public string AdminRemarks { get; set; }

        /// <summary>
        /// The current approval status of the school.
        /// </summary>
        public eInitiationStatus Status { get; set; }

        /// <summary>
        /// Navigation property to uploaded permit documents.
        /// </summary>
        public ICollection<InitiationSchoolPermitDocument> PermitDocuments { get; set; }
        public IFormFile? PermitFile { get; set; }
        public string? FilePath { get; set; }

    }
}
