// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Created By:      IF Oliphant (on IFOliphantPC)
// Created Date:    21/Jun/2025 11:13 AM
// Purpose:         Defines the InitiationSchoolPermitDocumentViewModel Class

#region Usings
using Microsoft.AspNetCore.Http;
using System;
#endregion

namespace ForekBase.Domain.Entities.ViewModels
{
    /// <summary>
    /// Represents an uploaded permit or supporting document for an initiation school.
    /// </summary>
    public record InitiationSchoolPermitDocumentViewModel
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
        public IFormFile? PermitFile { get; set; }
    }
}
