// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Created By:      IF Oliphant (on IFOliphantPC)
// Created Date:    13/Jul/2025 05:58 PM
// Purpose:         Defines the ISmsSender Interface

using ForekBase.Domain.Entities.Common;
using System.Threading.Tasks;

namespace ForekBase.Application.Service.Alerts.SMS
{
    /// <summary>
    /// Defines an interface for sending SMS messages.
    /// </summary>
    public interface ISmsSender
    {
        /// <summary>
        /// Sends an SMS message asynchronously to the specified phone number.
        /// </summary>
        /// <param name="phoneNumber">The recipient's phone number.</param>
        /// <param name="message">The content of the SMS message.</param>
        /// <returns>A task representing the asynchronous operation.</returns>
        Task<ValidationResponse> SendSmsAsync(string phoneNumber, string message);
    }
}
