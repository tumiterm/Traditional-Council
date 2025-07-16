// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Created By:      IF Oliphant (on IFOliphantPC)
// Created Date:    16/Jul/2025 02:05 AM
// Purpose:         Defines the EmailSettings model.

namespace ForekBase.Domain.Entities.Alerts
{
    /// <summary>
    /// Represents the configuration settings used for sending emails.
    /// </summary>
    public class EmailSettings
    {
        /// <summary>
        /// Gets or sets the SMTP server host address.
        /// </summary>
        public string SmtpHost { get; set; }

        /// <summary>
        /// Gets or sets the port number used to connect to the SMTP server.
        /// </summary>
        public int Port { get; set; }

        /// <summary>
        /// Gets or sets the username for authenticating with the SMTP server.
        /// </summary>
        public string Username { get; set; }

        /// <summary>
        /// Gets or sets the password for authenticating with the SMTP server.
        /// </summary>
        public string Password { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether SSL should be enabled for the SMTP connection.
        /// </summary>
        public bool EnableSsl { get; set; }

        /// <summary>
        /// Gets or sets the email address that appears in the "From" field of the sent email.
        /// </summary>
        public string From { get; set; }
    }

}
