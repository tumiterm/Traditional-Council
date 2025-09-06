// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Created By:      IF Oliphant (on IFOliphantPC)
// Created Date:    28/05/2025 13:06 PM
// Purpose:         Defines the ContactViewModel Class

using System;

namespace ForekBase.Domain.Entities.ViewModels
{
    /// <summary>
    /// Represents Contact Details.
    /// </summary>
    public record ContactViewModel
    {
        /// <summary>
        /// Defines the PK
        /// </summary>
        public Guid Id { get; set; } = Guid.NewGuid();

        /// <summary>
        /// Gets or Sets the Email
        /// </summary>
        public string Email { get; set; }

        /// <summary>
        /// Gets or Sets the Cellphone
        /// </summary>
        public string CellphoneNumber { get; set; }
    }
}
