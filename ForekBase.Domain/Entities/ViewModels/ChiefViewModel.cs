// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Created By:      IF Oliphant (on IFOliphantPC)
// Created Date:    03/12/2025 09:13 PM
// Purpose:         Defines the ChiefViewModel Class


#region Usings
using ForekBase.Domain.Entities.Enums;
using System.ComponentModel.DataAnnotations;
using System;
using System.Collections.Generic;
using System.Linq;
#endregion

namespace ForekBase.Domain.Entities.ViewModels
{
    /// <summary>
    /// Represents a village senior traditional leader.
    /// </summary>
    public record ChiefViewModel : Common.IPerson
    {
        /// <summary>
        /// Gets or sets the Primary Key.
        /// </summary>
        public Guid Id { get; set; }

        /// <summary>
        /// Gets or sets the Title of the Chief.
        /// </summary>
        public eTitle Title { get; set; }

        /// <summary>
        /// Gets or sets the name of the Chief.
        /// </summary>
        /// <summary>
        /// Gets or sets the chief's given name.
        /// </summary>
        /// <remarks>
        /// Renamed from Name. The entity had no given-name field and reused IEntity.Name —
        /// the record label — for it, so the form, the view model and the display label were
        /// all the same string.
        /// </remarks>
        [Required(ErrorMessage = "First name is required.")]
        [StringLength(100)]
        public string FullName { get; set; }

        /// <summary>
        /// Gets or sets the LastName of the Chief.
        /// </summary>
        [Required(ErrorMessage = "Surname is required.")]
        [StringLength(100)]
        public string LastName { get; set; }

        /// <summary>
        /// Gets or sets the IDNumber of the Chief.
        /// </summary>
        [Required(ErrorMessage = "ID number is required.")]
        [StringLength(32)]
        public string IDNumber { get; set; }

        /// <summary>
        /// Gets or sets the Gender of the Chief.
        /// </summary>
        public eGender Gender { get; set; }

        /// <summary>
        /// Gets or sets the Tribe of the Chief.
        /// </summary>
        public eTribes Tribe { get; set; }

        /// <summary>
        /// Gets or sets the date the chief was installed.
        /// </summary>
        /// <remarks>
        /// The registration form never collected this, so every chief was saved with
        /// default(DateTime) — the year 0001.
        /// </remarks>
        [Required(ErrorMessage = "Installation date is required.")]
        [DataType(DataType.Date)]
        public DateTime InstalledDate { get; set; }
        public bool IsGovernmentRecognized { get; set; }
        public DateTime? RecognitionDate { get; set; }
        public string ClanName { get; set; }
        public string Lineage { get; set; }
        public eAppointmentStatus AppointmentStatus { get; set; }

        public Guid TribalAuthorityId { get; set; }
        public TraditionalCouncil TraditionalCouncil { get; set; }
        public List<Headsman> Headmen { get; set; } = new();

        /// <summary>
        /// Gets the biography of the Traditional Leader.
        /// </summary>
        public string Biography { get; set; }

        /// <summary>Gets or sets who captured the record. Read-only on screen.</summary>
        public string CreatedBy { get; set; }

        /// <summary>Gets or sets when the record was captured. Read-only on screen.</summary>
        public DateTime CreatedOn { get; set; }

        /// <summary>Gets or sets whether the record is active.</summary>
        public bool IsActive { get; set; } = true;
    }
}
