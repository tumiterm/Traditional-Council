// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Created By:      IF Oliphant (on IFOliphantPC)
// Created Date:    13/Jul/2025 18:58 PM
// Purpose:         Defines the SmtpEmailSender implementation.

#region Usings
using ForekBase.Domain.Entities.Alerts;
using ForekBase.Domain.Entities.Common;
using System.IO;
using System.Net.Mail;
using System.Threading.Tasks;
#endregion

namespace ForekBase.Application.Service.Alerts.Email
{
    public class SmtpEmailSender : IEmailSender
    {
        private readonly SmtpClient _client;
        public SmtpEmailSender(SmtpClient client)
        {
            _client = client;
        }
        public async Task<ValidationResponse> SendEmailAsync(NotificationRequest request, NotificationRecipient recipient)
        {
            var mail = new MailMessage("no-reply@yourdomain.com", recipient.EmailAddress)
            {
                Subject = request.Subject,
                Body = request.Message,
                IsBodyHtml = true
            };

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
    }
}
