// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Created By:      IF Oliphant (on IFOliphantPC)
// Created Date:    13/Jul/2025 05:50 AM
// Purpose:         Defines the NotificationRequest Interface

#region Usings
using ForekBase.Domain.Entities.Enums;
using System;
using System.Collections.Generic;
#endregion

namespace ForekBase.Domain.Entities.Alerts
{
    /// <summary>
    /// Represents a request to send a notification, including message content, recipients, and delivery details.
    /// </summary>
    public class NotificationRequest
    {
        /// <summary>
        /// Gets or sets the subject of the notification (used for emails).
        /// </summary>
        public string Subject { get; set; }

        /// <summary>
        /// Gets or sets the message content of the notification (used for both SMS and email).
        /// </summary>
        public string Message { get; set; }

        /// <summary>
        /// Gets or sets the list of recipients who will receive the notification.
        /// </summary>
        public List<NotificationRecipient> Recipients { get; set; } = new();

        /// <summary>
        /// Gets or sets the communication channel used to send the notification (e.g., Email, SMS).
        /// </summary>
        public eNotificationChannel Channel { get; set; }

        /// <summary>
        /// Gets or sets the list of attachments to include with the notification (optional).
        /// </summary>
        public List<NotificationAttachment>? Attachments { get; set; } = new();

        /// <summary>
        /// Gets or sets the scheduled time to send the notification. If null, the notification is sent immediately.
        /// </summary>
        public DateTime? ScheduledTime { get; set; }
    }
}
