// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Created By:      IF Oliphant (on IFOliphantPC)
// Created Date:    18/Jun/2025 19:40 PM
// Purpose:         Defines the INotificationService Interface

#region Usings
using ForekBase.Domain.Entities.Alerts;
using System.Collections.Generic;
using System.Threading.Tasks;
#endregion

namespace ForekBase.Application.Service.Alerts
{
    /// <summary>
    /// Defines methods for sending various types of notifications such as SMS, Email, and WhatsApp messages.
    /// </summary>
    public interface INotificationService
    {
        /// <summary>
        /// Sends or schedules a notification (Email/SMS/Both).
        /// </summary>
        /// <param name="request">The notification request.</param>
        /// <returns>A task representing the asynchronous operation.</returns>
        Task SendNotificationAsync(NotificationRequest request);
    }
}
