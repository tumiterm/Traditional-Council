// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Created By:      IF Oliphant (on IFOliphantPC)
// Created Date:    03/Jul/2025 03:45 AM
// Purpose:         Defines the BusinessHour Class

#region Usings
using System;
using System.ComponentModel.DataAnnotations.Schema;
#endregion

namespace ForekBase.Domain.Entities.Trading
{
    /// <summary>
    /// Represents the business hours for a specific day of the week.
    /// </summary>
    [Table("BusinessHour", Schema = "Trading")]
    public class BusinessHour
    {
        /// <summary>
        /// The unique identifier (PK)
        /// </summary>
        public Guid Id { get; set; } = Guid.NewGuid();

        /// <summary>
        /// Gets or sets the day of the week this business hour entry applies to.
        /// </summary>
        public DayOfWeek Day { get; set; }

        /// <summary>
        /// Gets or sets the time the business opens on the specified day.
        /// </summary>
        public TimeSpan OpenTime { get; set; }

        /// <summary>
        /// Gets or sets the time the business closes on the specified day.
        /// </summary>
        public TimeSpan CloseTime { get; set; }

        /// <summary>
        /// Gets a value indicating whether the business is closed on the specified day.
        /// Returns <c>true</c> if the open and close times are the same; otherwise, <c>false</c>.
        /// </summary>
        public bool IsClosed => OpenTime == CloseTime;
    }

}
