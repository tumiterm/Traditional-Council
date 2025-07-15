// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Created By:      IF Oliphant (on IFOliphantPC)
// Created Date:    06/12/2024 21:33 PM
// Purpose:         Defines the Chief Class

#region Using Directive
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations.Schema;
using System.Linq;
using ForekBase.Domain.Entities.Common;
using ForekBase.Domain.Entities.Enums;
#endregion

namespace ForekBase.Domain.Entities
{
    /// <summary>
    /// Represents a Chief who oversees multiple villages.
    /// </summary>
    
    [Table("Chief", Schema = "MasterData")]
    public class Chief : IEntity
	{
        /// <summary>
        /// Gets or sets the Title of the Chief.
        /// </summary>
        public eTitle Title { get; set; }

        /// <summary>
        /// Gets or sets the LastName of the Chief.
        /// </summary>
        public string LastName { get; set; }

        /// <summary>
        /// Gets or sets the IDNumber of the Chief.
        /// </summary>
        public string IDNumber { get; set; }

        /// <summary>
        /// Gets or sets the Gender of the Chief.
        /// </summary>
        public eGender Gender { get; set; }
        public DateTime InstalledDate { get; set; }
        public bool IsGovernmentRecognized { get; set; }
        public DateTime? RecognitionDate { get; set; }
        public string ClanName { get; set; }
        public string Lineage { get; set; }
        public eAppointmentStatus AppointmentStatus { get; set; }
        public List<Headsman> Headmen { get; set; } = new();

        /// <summary>
        /// Gets or sets the Tribe of the Chief.
        /// </summary>
        public eTribes Tribe { get; set; }
        public string Biography { get; set; }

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
