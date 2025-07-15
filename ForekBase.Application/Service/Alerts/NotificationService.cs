// <copyright file="NotificationService.cs" company="Forek ICT Services">
//     Copyright © Forek ICT Services.
// </copyright>
// Created By:      Itumeleng Oliphant - (on DESKTOP-72504AI)
// Created Date:    30/06/2025 01:43 AM
// Purpose:         Defines the NotificationService.

#region Usings
using AutoMapper;
using ForekBase.Application.Common.Interfaces;
using ForekBase.Application.Service.Alerts.Email;
using ForekBase.Application.Service.Alerts.SMS;
using ForekBase.Application.Service.Community;
using ForekBase.Application.Service.Finance;
using ForekBase.Domain.Entities.Alerts;
using ForekBase.Domain.Entities.Enums;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
#endregion

namespace ForekBase.Application.Service.Alerts
{
    /// <summary>
    /// Defines the notification implementation pattern.
    /// </summary>
    public class NotificationService : INotificationService
    {
        #region Private Fields

        /// <summary>
        /// The email sender service used to send email notifications.
        /// </summary>
        private readonly IEmailSender _emailSender;

        /// <summary>
        /// The SMS sender service used to send SMS notifications.
        /// </summary>
        private readonly ISmsSender _smsSender;
        //private readonly IBackgroundJobQueue _jobQueue;
        #endregion

        /// <summary>
        /// Initializes a new instance of the <see cref="NotificationService"/> class with the specified email and SMS senders.
        /// </summary>
        /// <param name="emailSender">The email sender service implementation.</param>
        /// <param name="smsSender">The SMS sender service implementation.</param>
        /// <exception cref="ArgumentNullException">
        /// Thrown if <paramref name="emailSender"/> or <paramref name="smsSender"/> is <c>null</c>.
        /// </exception>
        public NotificationService(IEmailSender emailSender, ISmsSender smsSender)
        {
            _emailSender = emailSender ?? throw new ArgumentNullException(nameof(emailSender));
            _smsSender = smsSender ?? throw new ArgumentNullException(nameof(smsSender));
        }

        /// <summary>
        /// Sends a notification asynchronously to one or more recipients using the specified channel(s).
        /// </summary>
        /// <param name="request">The notification request containing recipients, message content, and delivery options.</param>
        /// <returns>A task representing the asynchronous operation.</returns>
        /// <exception cref="ArgumentNullException">
        /// Thrown if the <paramref name="request"/> is <c>null</c>.
        /// </exception>
        /// <exception cref="InvalidOperationException">
        /// Thrown if no recipients are specified in the request.
        /// </exception>
        /// <exception cref="NotSupportedException">
        /// Thrown if the specified notification channel is not supported.
        /// </exception>
        public async Task SendNotificationAsync(NotificationRequest request)
        {
            if (request == null)
                throw new ArgumentNullException(nameof(request));

            if (request.Recipients == null || !request.Recipients.Any())
                throw new InvalidOperationException("No recipients specified.");

            if (request.ScheduledTime.HasValue && request.ScheduledTime > DateTime.UtcNow)
            {
                // Schedule it for later
                //await _jobQueue.EnqueueAsync(request); // handled by a background job dispatcher
                return;
            }

            foreach (var recipient in request.Recipients)
            {
                switch (request.Channel)
                {
                    case eNotificationChannel.Email:
                        await SendEmailAsync(request, recipient);
                        break;
                    case eNotificationChannel.SMS:
                        await SendSmsAsync(request, recipient);
                        break;
                    case eNotificationChannel.Both:
                        await SendEmailAsync(request, recipient);
                        await SendSmsAsync(request, recipient);
                        break;
                    default:
                        throw new NotSupportedException($"Channel {request.Channel} is not supported.");
                }
            }
        }

        /// <summary>
        /// Sends an SMS notification to a specified recipient asynchronously.
        /// </summary>
        /// <param name="request">The notification request containing the message to be sent.</param>
        /// <param name="recipient">The recipient details, including the phone number and name.</param>
        /// <exception cref="InvalidOperationException">Thrown when the recipient's phone number is null, empty, or whitespace.</exception>
        /// <returns>A task representing the asynchronous operation of sending the SMS.</returns>
        private async Task SendEmailAsync(NotificationRequest request, NotificationRecipient recipient)
        {
            if (string.IsNullOrWhiteSpace(recipient.EmailAddress))
                throw new InvalidOperationException($"Missing email for recipient {recipient.Name}");

            await _emailSender.SendEmailAsync(request, recipient);
        }

        /// <summary>
        /// Asynchronously sends an SMS notification to the specified recipient.
        /// </summary>
        /// <param name="request">The notification request containing the message content.</param>
        /// <param name="recipient">The recipient information, including their phone number and name.</param>
        /// <exception cref="InvalidOperationException">Thrown if the recipient's phone number is null, empty, or consists only of whitespace.</exception>
        /// <returns>A task that represents the asynchronous SMS sending operation.</returns>
        private async Task SendSmsAsync(NotificationRequest request, NotificationRecipient recipient)
        {
            if (string.IsNullOrWhiteSpace(recipient.PhoneNumber))
                throw new InvalidOperationException($"Missing phone number for recipient {recipient.Name}");

            await _smsSender.SendSmsAsync(recipient.PhoneNumber, request.Message);
        }
    }
}
