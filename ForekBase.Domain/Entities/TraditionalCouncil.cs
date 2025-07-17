// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Created By:      IF Oliphant (on IFOliphantPC)
// Created Date:    20/04/2025 12:24 PM
// Purpose:         Defines the TraditionalCouncil Class

#region Usings
using ForekBase.Domain.Entities.Enums;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations.Schema;
#endregion

namespace ForekBase.Domain.Entities
{
    /// <summary>
    /// Defines the TraditionalCouncil class
    /// </summary>
    [Table("TraditionalCouncil", Schema = "MasterData")]
    public class TraditionalCouncil
    {
        /// <summary>
        /// Gets or sets the office associated with the Traditional Council.
        /// </summary>
        public TraditionalCouncilOffice Office { get; set; }

        /// <summary>
        /// Gets or sets the province in which the Traditional Council is located.
        /// </summary>
        public eProvince Province { get; set; }

        /// <summary>
        /// Gets or sets the district where the Traditional Council operates. This property is optional.
        /// </summary>
        public string? District { get; set; }

        /// <summary>
        /// Gets or sets the unique identifier of the associated municipality.
        /// </summary>
        public Guid MunicipalityId { get; set; }

        /// <summary>
        /// Gets or sets the municipality entity related to the Traditional Council.
        /// </summary>
        public Municipality Municipality { get; set; }

        /// <summary>
        /// Gets or sets the unique identifier of the associated chief.
        /// </summary>
        public Guid ChiefId { get; set; }

        /// <summary>
        /// Gets or sets the chief associated with the Traditional Council.
        /// </summary>
        public Chief Chief { get; set; }

        /// <summary>
        /// Gets or sets the specific region within the province where the Traditional Council operates (e.g., Ehlanzeni).
        /// </summary>
        public string Region { get; set; }

        /// <summary>
        /// Gets or sets the area covered by the Traditional Council.
        /// </summary>
        public string Area { get; set; }

        /// <summary>
        /// Gets or sets the date on which the Traditional Council was established.
        /// </summary>
        public DateTime EstablishedDate { get; set; }

        /// <summary>
        /// Gets or sets the collection of council members belonging to the Traditional Council.
        /// </summary>
        public ICollection<TraditionalCouncilMembers> CouncilMembers { get; set; }

        /// <summary>
        /// Gets or sets the collection of villages under the jurisdiction of the Traditional Council.
        /// </summary>
        public ICollection<Village> Villages { get; set; }

        /// <summary>
        /// Gets or sets the path or URL to the Traditional Council's logo. This property is optional.
        /// </summary>
        public string? Logo { get; set; }

        /// <summary>
        /// Gets or sets the contact details associated with the Traditional Council.
        /// </summary>
        public Contact Contact { get; set; }

        /// <summary>
        /// Gets or sets the unique identifier of the associated contact details. This property is optional.
        /// </summary>
        public Guid? ContactId { get; set; }

        #region IEntity

        /// <summary>
        /// Gets or sets the unique identifier for the Village.
        /// </summary>
        public Guid Id { get; set; } = Guid.NewGuid();

        /// <summary>
        /// Gets or sets the name of the Village.
        /// </summary>
        public string Name { get; set; }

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
