// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Created By:      IF Oliphant (on IFOliphantPC)
// Created Date:    13/Jul/2025 05:51 AM
// Purpose:         Defines the NotificationRecipient Interface

namespace ForekBase.Domain.Entities.Alerts
{
    /// <summary>
    /// Represents a recipient of a notification, including name, email, and phone number.
    /// </summary>
    public class NotificationRecipient
    {
        /// <summary>
        /// Gets or sets the name of the recipient.
        /// </summary>
        public string Name { get; set; }

        /// <summary>
        /// Gets or sets the email address of the recipient.
        /// </summary>
        public string EmailAddress { get; set; }

        /// <summary>
        /// Gets or sets the phone number of the recipient.
        /// </summary>
        public string PhoneNumber { get; set; }
    }
}
