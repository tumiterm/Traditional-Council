// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Created By:      IF Oliphant (on IFOliphantPC)
// Created Date:    06/12/2024 21:33 PM
// Purpose:         Defines the Headsman Class

#region Usings
using ForekBase.Domain.Entities.Common;
using System.ComponentModel.DataAnnotations;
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
    public class Headsman : IEntity, IPerson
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
        [MaxLength(100)]
        public string FullName { get; set; }

        /// <summary>
        /// Gets or sets the last name or surname of the headsman.
        /// </summary>
        [MaxLength(100)]
        public string LastName { get; set; }

        /// <summary>
        /// Gets or sets the headman's ID or passport number.
        /// </summary>
        /// <remarks>
        /// Headsman captured no ID number at all, unlike every other person record, so a
        /// headman could not be identified or matched to a community member. Nullable, so
        /// existing rows stay valid and it can be filled in over time.
        /// </remarks>
        [MaxLength(32)]
        public string IDNumber { get; set; }

        /// <summary>
        /// Gets or sets the date the headsman was appointed.
        /// </summary>
        public DateTime AppointedDate { get; set; }

        /// <summary>
        /// Gets or sets the current appointment status of the headsman (e.g., Active, Retired).
        /// </summary>
        public eAppointmentStatus AppointmentStatus { get; set; }

        /// <summary>
        /// Gets or sets the areas this headman is responsible for: whole villages, sections,
        /// or a mixture of the two.
        /// </summary>
        public ICollection<HeadmanJurisdiction> Jurisdictions { get; set; } = new List<HeadmanJurisdiction>();

        /// <summary>Gets or sets how this headman's standing and jurisdictions got here.</summary>
        /// <remarks>Append-only. See <see cref="HeadsmanChange"/>.</remarks>
        public ICollection<HeadsmanChange> Changes { get; set; } = new List<HeadsmanChange>();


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
