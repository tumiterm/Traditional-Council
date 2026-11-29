// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Created By:      IF Oliphant (on IFOliphantPC)
// Created Date:    30/05/2025 03:39 AM
// Purpose:         Defines the HeadsmenViewModel

#region Usings
using ForekBase.Domain.Entities.Enums;
using System.ComponentModel.DataAnnotations;
using System;
using System.Collections.Generic;
#endregion

namespace ForekBase.Domain.Entities.ViewModels.TraditionalLeaders
{
    public record HeadsmenViewModel : Common.IPerson
    {
        public Guid Id { get; set; }
        public eTitle Title { get; set; }
        [Required(ErrorMessage = "First name is required.")]
        [StringLength(100)]
        public string FullName { get; set; }
        [Required(ErrorMessage = "Surname is required.")]
        [StringLength(100)]
        public string LastName { get; set; }

        /// <summary>
        /// Gets or sets the headman's ID or passport number.
        /// </summary>
        /// <remarks>
        /// The entity gained this column in the Chief slice, but nothing collected it, so
        /// every headman was stored without one and could not be identified or matched to a
        /// community member. Optional, so existing records stay valid.
        /// </remarks>
        [StringLength(32)]
        public string IDNumber { get; set; }
        [Required(ErrorMessage = "Appointment date is required.")]
        [DataType(DataType.Date)]
        public DateTime AppointedDate { get; set; }
        public eAppointmentStatus AppointmentStatus { get; set; }
        /// <summary>
        /// The areas this headman is responsible for, each either a whole village or a
        /// section within one. Replaces a list of Village entities, which could not say
        /// whether the jurisdiction was the village or part of it.
        /// </summary>
        public IReadOnlyList<string> Jurisdictions { get; set; } = new List<string>();
        public Guid ChiefId { get; set; }
        public Chief Chief { get; set; }
    }
}
