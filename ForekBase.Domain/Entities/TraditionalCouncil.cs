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
    [Table("TraditionalCouncil", Schema = "MasterData")]
    public class TraditionalCouncil
    {
        public TraditionalCouncilOffice Office { get; set; }
        public eProvince Province { get; set; }
        public string? District { get; set; }
        public Guid MunicipalityId { get; set; }
        public Municipality Municipality { get; set; }
        public Guid ChiefId { get; set; }
        public Chief Chief { get; set; }
        public string Region { get; set; } //Ehlanzeni
        public string Area { get; set; }
        public DateTime EstablishedDate { get; set; }
        public ICollection<TraditionalCouncilMembers> CouncilMembers { get; set; }
        public ICollection<Village> Villages { get; set; }
        public string? Logo { get; set; }
        public Contact Contact { get; set; }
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
