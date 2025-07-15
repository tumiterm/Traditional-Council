// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Created By:      IF Oliphant (on IFOliphantPC)
// Created Date:    13/Jul/2025 05:50 AM
// Purpose:         Defines the NotificationAttachment Interface

namespace ForekBase.Domain.Entities.Alerts
{
    /// <summary>
    /// Represents an attachment to be included in a notification.
    /// </summary>
    public class NotificationAttachment
    {
        /// <summary>
        /// Gets or sets the name of the file attachment.
        /// </summary>
        public string FileName { get; set; }

        /// <summary>
        /// Gets or sets the binary content of the attachment file.
        /// </summary>
        public byte[] Content { get; set; }

        /// <summary>
        /// Gets or sets the MIME content type of the attachment (e.g., "application/pdf").
        /// </summary>
        public string ContentType { get; set; }
    }
}
