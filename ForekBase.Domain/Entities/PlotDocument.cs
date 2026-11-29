// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Created By:      IF Oliphant (on IFOliphantPC)
// Created Date:    22/Jul/2025 21:59 PM
// Purpose:         Defines the PlotDocument Class

#region Usings
using ForekBase.Domain.Entities.Common;
using ForekBase.Domain.Entities.Enums;
using System;
using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
#endregion

namespace ForekBase.Domain.Entities
{
    /// <summary>
    /// Represents a document related to a plot or transaction.
    /// </summary>
    [Index(nameof(PlotId), nameof(DocumentType))]
    [Table("PlotDocument", Schema = "VillagePlot")]
    public class PlotDocument : IEntity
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
        [Required]
        [StringLength(400)]
        public string FilePath { get; set; }

        /// <summary>
        /// Upload date.
        /// </summary>
        public DateTime UploadedAt { get; set; }

        #region IEntity

        /// <summary>
        /// Gets or sets the name of the Plot.
        /// </summary>
        [StringLength(100)]
        public string Name { get; set; }

        /// <summary>
        /// The username or identifier of the user who created the Plot record.
        /// </summary>
        [StringLength(100)]
        public string CreatedBy { get; set; } = "System";

        /// <summary>
        /// The date and time when the Plot record was created.
        /// </summary>
        public DateTime CreatedOn { get; set; } = DateTime.UtcNow;

        /// <summary>
        /// The username or identifier of the user who last modified the Plot record.
        /// </summary>
        [StringLength(100)]
        public string ModifiedBy { get; set; } = "System";

        /// <summary>
        /// The date and time when the Plot record was last modified.
        /// </summary>

        public DateTime ModifiedOn { get; set; } = DateTime.UtcNow;

        /// <summary>
        /// Indicates whether the Plot record is currently active.
        /// </summary>
        public bool IsActive { get; set; } = true;

        /// <summary>
        /// The version identifier for tracking changes or updates to the Plot record.
        /// </summary>
        [StringLength(20)]
        public string Version { get; set; } = "1.0.0";
        #endregion
    }
}
