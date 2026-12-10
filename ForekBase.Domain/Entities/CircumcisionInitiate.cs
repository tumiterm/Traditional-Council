// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Created By:      IF Oliphant (on IFOliphantPC)
// Created Date:    20/Jun/2025 13:27 PM
// Purpose:         Defines the CircumcisionInitiate Class

#region Usings
using ForekBase.Domain.Entities.Common;
using ForekBase.Domain.Entities.Enums;
using System;
using System.ComponentModel.DataAnnotations.Schema;
#endregion

namespace ForekBase.Domain.Entities
{
    /// <summary>
    /// Represents an individual who is undergoing or has undergone the circumcision initiation process.
    /// </summary>
    [Table("CircumcisionInitiate", Schema = "Tribal")]
    public class CircumcisionInitiate : IEntity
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
        /// The traditional council the initiate belongs to, derived from the community member
        /// being initiated.
        /// </summary>
        /// <remarks>
        /// It follows the man and not the school. A young man from this council may be
        /// initiated at a school in the next one, and he stays this council's concern while he
        /// is there - which is the whole point of the register, since a fatality recorded
        /// against him has to reach the council he comes from. Stamped centrally by
        /// <c>ApplicationDbContext.StampCouncilFromOwner</c>, never by a caller.
        /// </remarks>
        public Guid TraditionalCouncilId { get; set; }

        /// <summary>
        /// The date the initiate was registered for the circumcision process.
        /// </summary>
        public DateTime DateRegistered { get; set; }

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
