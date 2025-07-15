// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Created By:      IF Oliphant (on IFOliphantPC)
// Created Date:    21/Jun/2025 11:10 AM
// Purpose:         Defines the InitiationSchoolPermitDocument Class

#region Usings
using ForekBase.Domain.Entities.Common;
using System;
using System.ComponentModel.DataAnnotations.Schema;
#endregion

namespace ForekBase.Domain.Entities
{
    /// <summary>
    /// Represents an uploaded permit or supporting document for an initiation school.
    /// </summary>
    [Table("InitiationSchoolPermitDocument", Schema = "Tribal")]
    public class InitiationSchoolPermitDocument : IEntity
    {
        /// <summary>
        /// The unique identifier of the document.
        /// </summary>
        public Guid Id { get; set; }

        /// <summary>
        /// The ID of the initiation school the document is related to.
        /// </summary>
        public Guid InitiationSchoolId { get; set; }

        /// <summary>
        /// The filename or path of the uploaded document.
        /// </summary>
        public string FilePath { get; set; }

        /// <summary>
        /// The date the document was uploaded.
        /// </summary>
        public DateTime UploadedOn { get; set; }

        /// <summary>
        /// Any notes or description about the document (e.g., "Proof of Approval from Department").
        /// </summary>
        public string Description { get; set; }

        /// <summary>
        /// Navigation property to the related initiation school.
        /// </summary>
        public InitiationSchool InitiationSchool { get; set; }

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
