// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Created By:      IF Oliphant (on IFOliphantPC)
// Created Date:    13/Jul/2025 05:58 PM
// Purpose:         Defines the IEmailSender Interface

#region Usings
using ForekBase.Domain.Entities.Alerts;
using ForekBase.Domain.Entities.Common;
using System.Threading.Tasks;
#endregion

namespace ForekBase.Application.Service.Alerts.Email
{
    /// <summary>
    /// Defines an interface for sending email notifications.
    /// </summary>
    public interface IEmailSender
    {
        /// <summary>
        /// Sends an email asynchronously to the specified recipient based on the given notification request.
        /// </summary>
        /// <param name="request">The notification request containing email content and metadata.</param>
        /// <param name="recipient">The recipient to whom the email should be sent.</param>
        /// <returns>A task representing the asynchronous operation.</returns>
        Task<ValidationResponse> SendEmailAsync(NotificationRequest request, NotificationRecipient recipient);
    }
}
