// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Created By:      IF Oliphant (on IFOliphantPC)
// Created Date:    13/Jul/2025 22:12 PM
// Purpose:         Defines the SMSViewModel model.

using System.Collections.Generic;

namespace ForekBase.Domain.Entities.ViewModels
{
    /// <summary>
    /// Represents the model for sending an SMS message.
    /// </summary>
    public record SMSViewModel
    {
        /// <summary>
        /// Gets or sets the content of the SMS message.
        /// </summary>
        public string Message { get; set; }

        /// <summary>
        /// Gets or sets the list of recipients for the SMS message.
        /// </summary>
        public List<RecipientViewModel> Recipients { get; set; }

        /// <summary>
        /// Gets or sets the scheduled time for sending the SMS message (optional).
        /// </summary>
        public string? ScheduledTime { get; set; }

        /// <summary>
        /// Gets or sets the maximum number of message segments allowed (optional).
        /// </summary>
        public int? MaxSegments { get; set; }
    }
}
