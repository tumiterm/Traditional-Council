// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Created By:      IF Oliphant (on IFOliphantPC)
// Created Date:    06/12/2024 21:33 PM
// Purpose:         Defines the Headsman Class

#region Usings
using ForekBase.Domain.Entities.Common;
using ForekBase.Domain.Entities.Enums;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations.Schema;
#endregion

namespace ForekBase.Domain.Entities
{
    /// <summary>
    /// Represents the Headsman appointed to manage a village.
    /// </summary>
    
    [Table("Headsman", Schema = "MasterData")]
    public class Headsman : IEntity
	{
        /// <summary>
        /// Gets or sets the unique identifier for the Headsman.
        /// </summary>
        public Guid Id { get; set; }
        /// <summary>
        /// Gets or sets the title of the headsman (e.g., Mr, Ms, Chief).
        /// </summary>
        public eTitle Title { get; set; }

        /// <summary>
        /// Gets or sets the full name of the headsman.
        /// </summary>
        public string FullName { get; set; }

        /// <summary>
        /// Gets or sets the last name or surname of the headsman.
        /// </summary>
        public string LastName { get; set; }

        /// <summary>
        /// Gets or sets the date the headsman was appointed.
        /// </summary>
        public DateTime AppointedDate { get; set; }

        /// <summary>
        /// Gets or sets the current appointment status of the headsman (e.g., Active, Retired).
        /// </summary>
        public eAppointmentStatus AppointmentStatus { get; set; }

        /// <summary>
        /// Gets or sets the list of villages the headsman is responsible for.
        /// </summary>
        public List<Village> Villages { get; set; }

        /// <summary>
        /// Gets or sets the unique identifier of the chief who appointed the headsman.
        /// </summary>
        public Guid ChiefId { get; set; }

        /// <summary>
        /// Gets or sets the chief entity associated with the headsman.
        /// </summary>
        public Chief Chief { get; set; }

        #region IEntity
        public string CreatedBy { get; set; }
        public DateTime CreatedOn { get; set; }
        public string ModifiedBy { get; set; }
        public DateTime ModifiedOn { get; set; }
        public bool IsActive { get; set; }
        public string Version { get; set; }

        #endregion
    }

}
