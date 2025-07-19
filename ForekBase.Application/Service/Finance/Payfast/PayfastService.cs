// <copyright file="PayfastService.cs" company="Forek ICT Services">
//     Copyright © Forek ICT Services.
// </copyright>
// Created By:      Itumeleng Oliphant - (on DESKTOP-72504AI)
// Created Date:    19/Jul/2025 14:59 PM
// Purpose:         Defines the PayfastService.

#region Usings
using ForekBase.Domain.Entities.Finance.Payfast;
using Microsoft.Extensions.Options;
using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;
#endregion

namespace ForekBase.Application.Service.Finance.Payfast
{
    /// <summary>
    /// Service implementation for interacting with PayFast payment gateway.
    /// </summary>
    public class PayfastService : IPayfastService
    {
        private readonly PayFastSettings _settings;

        /// <summary>
        /// Initializes a new instance of the <see cref="PayfastService"/> class with the specified PayFast settings.
        /// </summary>
        /// <param name="options">The PayFast configuration settings wrapped in <see cref="IOptions{T}"/>.</param>
        public PayfastService(IOptions<PayFastSettings> options)
        {
            _settings = options.Value;
        }

        /// <summary>
        /// Generates the payment data dictionary required by the PayFast payment gateway.
        /// </summary>
        /// <param name="itemName">The name of the item being purchased.</param>
        /// <param name="amount">The amount to be paid.</param>
        /// <returns>
        /// A dictionary containing the necessary key-value pairs required for submitting a payment request to PayFast.
        /// </returns>
        public Dictionary<string, string> GeneratePaymentData(string itemName, decimal amount)
        {
                    var orderedData = new Dictionary<string, string>
                    {
                        { "merchant_id", _settings.MerchantId },
                        { "merchant_key", _settings.MerchantKey },
                        { "return_url", _settings.ReturnUrl },
                        { "cancel_url", _settings.CancelUrl},
                        { "notify_url", _settings.NotifyUrl},
                        { "amount", amount.ToString() },
                        { "item_name", itemName }
                    };

            var signature = GeneratePayFastSignature(orderedData, _settings.Passphrase);

            return orderedData;
        }

        /// <summary>
        /// Gets the appropriate PayFast URL for processing payments, depending on whether sandbox mode is enabled.
        /// </summary>
        /// <returns>
        /// A string containing the URL to which payment data should be submitted.
        /// </returns>
        public string GetPayFastUrl()
        {
            return _settings.IsSandbox
            ? "https://sandbox.payfast.co.za/eng/process"
            : "https://www.payfast.co.za/eng/process";
        }

        /// <summary>
        /// Generates a PayFast signature string using the provided payment data and passphrase.
        /// </summary>
        /// <param name="orderedData">
        /// A dictionary containing the ordered payment data key-value pairs required for signature generation.
        /// </param>
        /// <param name="passphrase">
        /// An optional passphrase used to further secure the signature.
        /// </param>
        /// <returns>
        /// A lowercase hexadecimal MD5 hash string representing the PayFast signature.
        /// </returns>
        /// <remarks>
        /// This method URL-encodes the values, replaces spaces with '+', and converts them to uppercase as per PayFast's signature requirements.
        /// The final signature string is hashed using MD5 to produce the signature.
        /// </remarks>
        private static string GeneratePayFastSignature(Dictionary<string, string> orderedData, string passphrase)
        {
            var sb = new StringBuilder();

            foreach (var kvp in orderedData)
            {
                if (!string.IsNullOrWhiteSpace(kvp.Value))
                {
                    string encoded = Uri.EscapeDataString(kvp.Value.Trim())
                        .Replace("%20", "+")
                        .ToUpper();

                    sb.Append($"{kvp.Key}={encoded}&");
                }
            }

            var signatureString = sb.ToString().TrimEnd('&');

            if (!string.IsNullOrWhiteSpace(passphrase))
            {
                string encodedPass = Uri.EscapeDataString(passphrase.Trim())
                    .Replace("%20", "+")
                    .ToUpper();

                signatureString += $"&passphrase={encodedPass}";
            }

            Console.WriteLine("Signature String: " + signatureString);

            using var md5 = MD5.Create();
            var hashBytes = md5.ComputeHash(Encoding.UTF8.GetBytes(signatureString));
            return BitConverter.ToString(hashBytes).Replace("-", "").ToLowerInvariant();
        }


    }
}
