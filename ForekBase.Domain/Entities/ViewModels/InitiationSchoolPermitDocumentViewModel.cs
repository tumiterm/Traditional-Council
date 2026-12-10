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
    /// A permit held for an initiation school.
    /// </summary>
    /// <remarks>
    /// <see cref="FilePath"/> is the stored name of a file on disk, and it is not something a
    /// screen should be handed. Permits are asked for by <see cref="Id"/> instead, so the
    /// council filter on the school decides whether the request is answered.
    /// </remarks>
    public record InitiationSchoolPermitDocumentViewModel
    {
        /// <summary>The permit document.</summary>
        public Guid Id { get; set; }

        /// <summary>The school the permit belongs to.</summary>
        public Guid InitiationSchoolId { get; set; }

        /// <summary>When the permit was uploaded.</summary>
        public DateTime UploadedOn { get; set; }

        /// <summary>What the permit is.</summary>
        public string Description { get; set; }

        /// <summary>The uploaded file.</summary>
        public IFormFile? PermitFile { get; set; }
    }
}
