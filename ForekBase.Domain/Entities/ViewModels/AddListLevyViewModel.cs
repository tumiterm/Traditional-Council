// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Created By:      IF Oliphant (on IFOliphantPC)
// Created Date:    21/Jun/2025 22:13 PM
// Purpose:         Defines the AddListLevyViewModel Class

using System.Collections.Generic;

namespace ForekBase.Domain.Entities.ViewModels
{
    /// <summary>
    /// View model used for adding a new levy and displaying a list of existing levies on the same page.
    /// </summary>
    public record AddListLevyViewModel
    {
        /// <summary>
        /// Gets or sets the new levy to be added.
        /// </summary>
        public LevyViewModel Levy { get; set; }

        /// <summary>
        /// Gets or sets the list of existing levies.
        /// </summary>
        public List<LevyViewModel> Levies { get; set; } = new();
    }

}
