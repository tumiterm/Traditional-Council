// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Created By:      IF Oliphant (on IFOliphantPC)
// Created Date:    13/Jul/2025 18:57 PM
// Purpose:         Defines the WinSmsMessageSender implementation.

#region Usings
using ForekBase.Application.Common.GuardClauses;
using ForekBase.Application.Common.Utility;
using ForekBase.Domain.Entities.Common;
using ForekBase.Domain.Entities.ViewModels;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
#endregion

namespace ForekBase.Application.Service.Alerts.SMS
{
    /// <summary>
    /// Implements SMS sending using the WinSMS service.
    /// </summary>
    public class WinSmsMessageSender : ISmsSender
    {
        #region Fields
        private readonly IConfiguration _configuration;
        private ILogger<WinSmsMessageSender> _logger;
        private readonly HttpClient _httpClient;
        private string _smsAPIUrl;
        private string _smsApiKey;
        #endregion

        /// <summary>
        /// Initializes a new instance of the <see cref="WinSmsMessageSender"/> class.
        /// </summary>
        /// <param name="configuration">The configuration provider for retrieving settings.</param>
        /// <param name="logger">The logger for logging information and errors.</param>
        /// <param name="httpClient">The HTTP client for sending requests to the WinSMS API.</param>
        /// <exception cref="ArgumentNullException">Thrown when any parameter is null.</exception>
        /// <exception cref="InvalidOperationException">Thrown when required configuration settings are missing or invalid.</exception>
        public WinSmsMessageSender(IConfiguration configuration, ILogger<WinSmsMessageSender> logger, HttpClient httpClient)
        {
            _configuration = configuration ?? throw new ArgumentNullException(nameof(configuration));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
            _httpClient = httpClient ?? throw new ArgumentNullException(nameof(httpClient));

            _smsAPIUrl = _configuration["SMSSettings:SendSMS"];
            _smsApiKey = _configuration["SMSSettings:SmsApiKey"];

            if (string.IsNullOrEmpty(_smsAPIUrl))
            {
                throw new InvalidOperationException("SMS API URL is not configured.");
            }
            if (string.IsNullOrEmpty(_smsApiKey))
            {
                throw new InvalidOperationException("SMS API key is not configured.");
            }
            if (!_smsAPIUrl.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidOperationException("SMS API URL must use HTTPS.");
            }
        }

        /// <summary>
        /// Sends an SMS message asynchronously using the WinSMS service.
        /// </summary>
        /// <param name="phoneNumber">The phone number to send the SMS to.</param>
        /// <param name="message">The message content to send.</param>
        /// <returns>A <see cref="Task{ValidationResponse}"/> representing the asynchronous operation, containing the result of the SMS sending attempt.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="phoneNumber"/> or <paramref name="message"/> is null or empty.</exception>
        public async Task<ValidationResponse> SendSmsAsync(string phoneNumber, string message)
        {
            Guard.AgainstNullOrEmpty(phoneNumber, nameof(phoneNumber));
            Guard.AgainstNullOrEmpty(message, nameof(message));

            if (!ValidationHelper.IsValidPhoneNumber(phoneNumber))
            {
                const string errorMessage = "Error: Invalid cellphone numbers supplied";
                _logger.LogWarning(errorMessage);
                return new ValidationResponse(errorMessage);
            }

            var smsPayLoad = new SMSViewModel
            {
                message = message,
                recipients = new List<RecipientViewModel>
                {
                    new RecipientViewModel
                    {
                        mobileNumber = phoneNumber,
                    }
                }
            };

            var requestJson = JsonSerializer.Serialize(smsPayLoad);

            var content = new StringContent(requestJson, Encoding.UTF8, "application/json");

            var request = new HttpRequestMessage(HttpMethod.Post, _smsAPIUrl)
            {
                Content = content
            };

            request.Headers.Add("Authorization", _smsApiKey);

            try
            {
                var response = await _httpClient.SendAsync(request);

                if (!response.IsSuccessStatusCode)
                {
                    var errorDetails = await response.Content.ReadAsStringAsync();
                    _logger.LogError("Failed to send SMS: {ErrorDetails}", errorDetails);
                    return new ValidationResponse("Failed to send SMS");
                }
                return new ValidationResponse();
            }
            catch (HttpRequestException ex)
            {
                _logger.LogError(ex, "Error sending SMS");
                return new ValidationResponse("Error sending SMS");
            }
        }

    }
}
