// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Created By:      IF Oliphant (on IFOliphantPC)
// Created Date:    06/Jul/2025 20:08 PM
// Purpose:         Defines the SelectViewModel Class

using System;

namespace ForekBase.Domain.Entities.ViewModels
{
    /// <summary>
    /// A lightweight DTO for dropdown/select list options.
    /// </summary>
    public record SelectViewModel
    {
        /// <summary>
        /// The Id of the selected component.
        /// </summary>
        public Guid Id { get; set; }

        /// <summary>
        /// Text that will be displayed in the UI dropdown.
        /// </summary>
        public string DisplayText { get; set; }
    }
}
