// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Created By:      IF Oliphant (on IFOliphantPC)
// Created Date:    20/Jun/2025 13:31 PM
// Purpose:         Defines the InitiationSchool Class

#region Usings
using ForekBase.Domain.Entities;
using ForekBase.Domain.Entities.Common;
using ForekBase.Domain.Entities.Enums;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
#endregion

namespace ForekBase.Domain
{
    /// <summary>
    /// Represents a recognized and approved initiation school where circumcision rites take place.
    /// </summary>
    [Table("InitiationSchool", Schema = "Tribal")]
    public class InitiationSchool : IEntity
    {
        /// <summary>
        /// The unique identifier of the initiation school.
        /// </summary>
        public Guid Id { get; set; }

        /// <summary>
        /// The name of the initiation school.
        /// </summary>
        public string Name { get; set; }

        /// <summary>
        /// The identifier of the village where the initiation school is located.
        /// </summary>
        public Guid VillageId { get; set; }

        /// <summary>
        /// The traditional council the school operates under, derived from
        /// <see cref="VillageId"/>.
        /// </summary>
        /// <remarks>
        /// Denormalised so the council query filter has something on the row to read, and
        /// stamped centrally by <c>ApplicationDbContext.StampCouncilFromOwner</c> rather than
        /// by any caller. The register records a practice number, a permit and an approval, so
        /// a form able to assert this could have one council approving another's school.
        /// </remarks>
        public Guid TraditionalCouncilId { get; set; }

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
        /// The municipality details navigation property of the initiation school.
        /// </summary>
        public Guid? MunicipalityId { get; set; }

        /// <summary>
        /// The village details of the initiation school.
        /// </summary>
        public Village Village { get; set; }

        /// <summary>
        /// The municipality details administering initiation school.
        /// </summary>
        public Municipality Municipality { get; set; }

        /// <summary>
        /// The list of initiates enrolled in the initiation school.
        /// </summary>
        public ICollection<CircumcisionInitiate> Initiates { get; set; }

        /// <summary>
        /// Any remarks added by the admin during review or approval.
        /// </summary>
        public string AdminRemarks { get; set; }

        /// <summary>
        /// The practice number issued by the municipality.
        /// </summary>
        public string PracticeNumber { get; set; }

        /// <summary>
        /// The current approval status of the school.
        /// </summary>
        public eInitiationStatus Status { get; set; }

        /// <summary>
        /// The current fee of the school.
        /// </summary>
        [DisplayFormat(DataFormatString = "{0:F2}", ApplyFormatInEditMode = true)]
        public decimal RegistrationFee { get; set; }

        /// <summary>
        /// Navigation property to uploaded permit documents.
        /// </summary>
        public ICollection<InitiationSchoolPermitDocument> PermitDocuments { get; set; }

        #region IEntity

        /// <summary>
        /// The username or identifier of the user who created the village record.
        /// </summary>
        public string CreatedBy { get; set; } = "System";

        /// <summary>
        /// The date and time when the village record was created.
        /// </summary>
        public DateTime CreatedOn { get; set; } = DateTime.UtcNow;

        /// <summary>
        /// The username or identifier of the user who last modified the village record.
        /// </summary>
        public string ModifiedBy { get; set; } = "System";

        /// <summary>
        /// The date and time when the village record was last modified.
        /// </summary>

        public DateTime ModifiedOn { get; set; } = DateTime.UtcNow;

        /// <summary>
        /// Indicates whether the village record is currently active.
        /// </summary>
        public bool IsActive { get; set; } = true;

        /// <summary>
        /// The version identifier for tracking changes or updates to the village record.
        /// </summary>
        public string Version { get; set; } = "1.0.0";
        #endregion
    }
}
