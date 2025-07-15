// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Created By:      IF Oliphant (on IFOliphantPC)
// Created Date:    13/Jul/2025 18:58 PM
// Purpose:         Defines the SmtpEmailSender implementation.

#region Usings
using ForekBase.Application.Common.GuardClauses;
using ForekBase.Domain.Entities.Alerts;
using ForekBase.Domain.Entities.Common;
using Microsoft.Extensions.Logging;
using System;
using System.IO;
using System.Net.Mail;
using System.Threading.Tasks;
#endregion

namespace ForekBase.Application.Service.Alerts.Email
{
    /// <summary>
    /// A class responsible for sending emails using an SMTP client.
    /// </summary>
    public class SmtpEmailSender : IEmailSender
    {
        private readonly SmtpClient _client;
        private readonly string _senderEmail;
        private readonly ILogger<SmtpEmailSender> _logger;

        /// <summary>
        /// Initializes a new instance of the <see cref="SmtpEmailSender"/> class.
        /// </summary>
        /// <param name="client">The SMTP client used to send emails. Must not be null.</param>
        /// <param name="senderEmail">The email address to use as the sender. Must not be null or empty.</param>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="client"/> or <paramref name="senderEmail"/> is null.</exception>
        /// <exception cref="ArgumentException">Thrown when <paramref name="senderEmail"/> is empty or whitespace.</exception>
        public SmtpEmailSender(SmtpClient client, string senderEmail, ILogger<SmtpEmailSender> logger)
        {
            _client = client ?? throw new ArgumentNullException(nameof(client));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));    

            if (string.IsNullOrWhiteSpace(senderEmail))
                throw new ArgumentException("Sender email cannot be null or empty.", nameof(senderEmail));
            _senderEmail = senderEmail;
        }

        /// <summary>
        /// Sends an email asynchronously based on the provided notification request and recipient details.
        /// </summary>
        /// <param name="request">The notification request containing the subject, message body, and optional attachments. Must not be null.</param>
        /// <param name="recipient">The recipient of the email, including their email address. Must not be null.</param>
        /// <returns>A <see cref="ValidationResponse"/> indicating whether the email was sent successfully. A successful response has no error message.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="request"/> or <paramref name="recipient"/> is null.</exception>
        /// <exception cref="ArgumentException">Thrown when <paramref name="recipient.EmailAddress"/> is null or empty.</exception>
        public async Task<ValidationResponse> SendEmailAsync(NotificationRequest request, NotificationRecipient recipient)
        {
            Guard.AgainstNull(request, nameof(request));
            Guard.AgainstNull(recipient, nameof(recipient));
            Guard.AgainstNullOrEmpty(recipient.EmailAddress, nameof(recipient.EmailAddress));
            Guard.AgainstInvalidEmail(recipient.EmailAddress, nameof(recipient.EmailAddress));

            try
            {
                using (var mail = new MailMessage(_senderEmail, recipient.EmailAddress)
                {
                    Subject = request.Subject,
                    Body = request.Message,
                    IsBodyHtml = true,
                })
                {
                    if (request.Attachments != null)
                    {
                        foreach (var attachment in request.Attachments)
                        {
                            mail.Attachments.Add(new Attachment(
                                new MemoryStream(attachment.Content),
                                attachment.FileName,
                                attachment.ContentType
                            ));
                        }
                    }

                    await _client.SendMailAsync(mail);
                }

                return new ValidationResponse();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex.Message);
                return new ValidationResponse(ex.Message);
            }
        }
    }
}
