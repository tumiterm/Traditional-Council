// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Created By:      IF Oliphant (on IFOliphantPC)
// Created Date:    28/05/2025 13:01 PM
// Purpose:         Defines the Ward Class

#region Usings
using ForekBase.Domain.Entities.Common;
using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations.Schema;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
#endregion

namespace ForekBase.Domain.Entities
{
    /// <summary>
    /// Defines the Ward Class
    /// </summary>
    /// <remarks>
    /// <b>A municipal electoral ward, not a traditional one.</b> Its boundaries are drawn by
    /// the municipality and need not agree with the customary structure; a headman's
    /// jurisdiction is a <see cref="VillageSection"/>, which is a different thing entirely.
    /// Like <see cref="Municipality"/>, this is public government geography and is exempt
    /// from tenant isolation.
    /// </remarks>
    [Table("Ward", Schema = "Location")]
    [Index(nameof(MunicipalityId), nameof(Number), IsUnique = true)]
    public class Ward : IEntity
    {
        /// <summary>
        /// Gets or sets the unique identifier for the Ward.
        /// </summary>
        public Guid Id { get; set; } = Guid.NewGuid();

        /// <summary>
        /// Gets or sets the ward number. Unique within its municipality.
        /// </summary>
        /// <remarks>
        /// The number is what identifies a ward; the service checked the description instead,
        /// so one municipality could hold two wards numbered 5.
        /// </remarks>
        [Range(1, 1000, ErrorMessage = "A ward number must be between 1 and 1000.")]
        public int Number { get; set; }

        /// <summary>
        /// Gets or sets the description of the ward.
        /// </summary>
        [MaxLength(250)]
        public string? Description { get; set; }

        /// <summary>
        /// Gets or sets the unique identifier of the municipality to which this ward belongs.
        /// </summary>
        public Guid MunicipalityId { get; set; }

        /// <summary>
        /// Gets or sets the municipality entity associated with this ward.
        /// </summary>
        public Municipality Municipality { get; set; }

        /// <summary>Councillors who represent this ward, past and present.</summary>
        public ICollection<CouncillorWard> CouncillorAssignments { get; set; } = new List<CouncillorWard>();

        /// <summary>Traditional councils whose communities fall within this ward.</summary>
        public ICollection<TraditionalCouncilMunicipalWard> TraditionalCouncils { get; set; } = new List<TraditionalCouncilMunicipalWard>();

        #region IEntity

        /// <summary>
        /// Gets or sets the username or identifier of the user who created this ward record.
        /// </summary>
        public string CreatedBy { get; set; } = "System";

        /// <summary>
        /// Gets or sets the date and time when this ward record was created.
        /// </summary>
        public DateTime CreatedOn { get; set; } = DateTime.UtcNow;

        /// <summary>
        /// Gets or sets the username or identifier of the user who last modified this ward record.
        /// </summary>
        public string ModifiedBy { get; set; } = "System";

        /// <summary>
        /// Gets or sets the date and time when this ward record was last modified.
        /// </summary>
        public DateTime ModifiedOn { get; set; } = DateTime.UtcNow;

        /// <summary>
        /// Gets or sets a value indicating whether this ward is active.
        /// </summary>
        public bool IsActive { get; set; } = true;

        /// <summary>
        /// Gets or sets the version identifier for concurrency control or versioning of the ward entity.
        /// </summary>
        public string Version { get; set; } = "1.0.0";

        #endregion

    }
}
