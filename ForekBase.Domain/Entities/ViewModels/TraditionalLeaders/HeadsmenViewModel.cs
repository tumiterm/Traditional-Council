// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Created By:      IF Oliphant (on IFOliphantPC)
// Created Date:    30/05/2025 03:39 AM
// Purpose:         Defines the HeadsmenViewModel

#region Usings
using ForekBase.Domain.Entities.Enums;
using Microsoft.AspNetCore.Mvc.ModelBinding;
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
        [BindNever]
        public IReadOnlyList<string> Jurisdictions { get; set; } = new List<string>();
        public Guid ChiefId { get; set; }

        /// <summary>
        /// Gets or sets the senior traditional leader, for display only.
        /// </summary>
        /// <remarks>
        /// An <b>entity</b> on a model that two POST actions bind, which is the over-posting
        /// vector found on three other view models. The service has only ever assigned
        /// <see cref="ChiefId"/>, so nothing was exploitable, but the property was still
        /// bindable - a crafted post could put a whole chief graph into the model. Marked
        /// <c>[BindNever]</c> so the binder leaves it alone, the same way
        /// <c>TraditionalCouncilMemberViewModel</c> was dealt with.
        /// </remarks>
        [BindNever]
        public Chief Chief { get; set; }

        /// <summary>
        /// Gets or sets whether the headman is currently serving.
        /// </summary>
        /// <remarks>
        /// Server-derived: it follows <see cref="AppointmentStatus"/> and is never posted.
        /// The register listed every headman with no way to tell a serving one from a
        /// departed one, because this was not projected at all.
        /// </remarks>
        [BindNever]
        public bool IsActive { get; set; }
    }
}
