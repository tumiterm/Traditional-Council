// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Created By:      IF Oliphant (on IFOliphantPC)
// Created Date:    21/Jun/2025 04:11 AM
// Purpose:         Defines the LevyViewModel Class

#region Usings
using ForekBase.Domain.Entities.Enums;
using System;
#endregion

namespace ForekBase.Domain.Entities.ViewModels
{
    /// <summary>
    /// Represents a fee or charge imposed by the Traditional Council or a module (e.g., annual levy, cemetery fee, circumcision fee).
    /// </summary>
    public record LevyViewModel
    {
        /// <summary>
        /// The unique identifier of the levy.
        /// </summary>
        public Guid Id { get; set; } = Guid.NewGuid();

        /// <summary>
        /// The descriptive name of the levy.
        /// </summary>
        public eLevy Name { get; set; }

        /// <summary>
        /// The standard amount required for this levy.
        /// </summary>
        public decimal Amount { get; set; }

        /// <summary>
        /// Indicates whether this levy is recurring (e.g., annually).
        /// </summary>
        public bool IsRecurring { get; set; }

        /// <summary>
        /// The frequency of the levy, such as "Annual", "Once-Off", or "Monthly".
        /// </summary>
        public eFrequency Frequency { get; set; }

    }
}
