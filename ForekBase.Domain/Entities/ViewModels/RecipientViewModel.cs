// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Created By:      IF Oliphant (on IFOliphantPC)
// Created Date:    13/Jul/2025 22:12 PM
// Purpose:         Defines the RecipientViewModel model.


namespace ForekBase.Domain.Entities.ViewModels
{
    /// <summary>
    /// Represents the view model for a message recipient.
    /// </summary>
    public record RecipientViewModel
    {
        /// <summary>
        /// Gets or sets the recipient's mobile number.
        /// </summary>
        public string MobileNumber { get; set; }

        /// <summary>
        /// Gets or sets the client message ID, if available.
        /// </summary>
        public string? ClientMessageId { get; set; }
    }
}
