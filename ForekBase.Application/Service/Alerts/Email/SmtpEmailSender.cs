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
using Microsoft.Extensions.Options;
using System;
using System.IO;
using System.Net;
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
        #region Fields
        private readonly ILogger<SmtpEmailSender> _logger;
        private readonly EmailSettings _settings;
        #endregion

        /// <summary>
        /// Initializes a new instance of the <see cref="SmtpEmailSender"/> class with the specified email settings and logger.
        /// </summary>
        /// <param name="options">
        /// The email settings provided through dependency injection from configuration.
        /// </param>
        /// <param name="logger">
        /// The logger used for logging email sending operations and errors.
        /// </param>
        /// <exception cref="ArgumentNullException">
        /// Thrown when the <paramref name="logger"/> is <c>null</c>.
        /// </exception>
        public SmtpEmailSender(IOptions<EmailSettings> options, ILogger<SmtpEmailSender> logger, IEmailTemplateService emailTemplateService)
        {
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
            _settings = options.Value;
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
                using var client = new SmtpClient
                {
                    Host = _settings.SmtpHost,
                    Port = _settings.Port,
                    EnableSsl = _settings.EnableSsl,
                    Credentials = new NetworkCredential(_settings.From, _settings.Password)
                };

                using var mail = new MailMessage
                {
                    From = new MailAddress(_settings.From),
                    Subject = request.Subject,
                    Body = request.Message,
                    IsBodyHtml = true
                };

                mail.To.Add(recipient.EmailAddress);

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

                await client.SendMailAsync(mail);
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
