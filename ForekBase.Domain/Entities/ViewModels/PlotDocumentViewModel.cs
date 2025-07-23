// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Created By:      IF Oliphant (on IFOliphantPC)
// Created Date:    23/Jul/2025 03:57 AM
// Purpose:         Defines the PlotDocumentViewModel Class

#region Usings
using ForekBase.Domain.Entities.Enums;
using System;
#endregion

namespace ForekBase.Domain.Entities.ViewModels
{
    /// <summary>
    /// Defines the plot document view-model
    /// </summary>
    public record PlotDocumentViewModel
    {
        /// <summary>
        /// Defines the Primary Key
        /// </summary>
        public Guid Id { get; set; }

        /// <summary>
        /// The plot this document is associated with.
        /// </summary>
        public Guid PlotId { get; set; }
        public Plot Plot { get; set; }

        /// <summary>
        /// Type of document (Affidavit, Sale Letter, ID Copy).
        /// </summary>
        public eDocumentType DocumentType { get; set; }

        /// <summary>
        /// File name or URL/path.
        /// </summary>
        public string FilePath { get; set; }

        /// <summary>
        /// Upload date.
        /// </summary>
        public DateTime UploadedAt { get; set; }
    }
}
