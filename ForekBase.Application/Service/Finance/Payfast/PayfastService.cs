// <copyright file="PayfastService.cs" company="Forek ICT Services">
//     Copyright © Forek ICT Services.
// </copyright>
// Created By:      Itumeleng Oliphant - (on DESKTOP-72504AI)
// Created Date:    19/Jul/2025 14:59 PM
// Purpose:         Defines the PayfastService.

#region Usings
using ForekBase.Domain.Entities.Finance.Payfast;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Net.Http;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
#endregion

namespace ForekBase.Application.Service.Finance.Payfast
{
    /// <summary>
    /// Service implementation for interacting with the PayFast payment gateway.
    /// </summary>
    public class PayfastService : IPayfastService
    {
        #region Fields

        /// <summary>Field name PayFast uses for the signature.</summary>
        private const string SignatureField = "signature";

        /// <summary>Sandbox endpoint for posting payment requests.</summary>
        private const string SandboxProcessUrl = "https://sandbox.payfast.co.za/eng/process";

        /// <summary>Live endpoint for posting payment requests.</summary>
        private const string LiveProcessUrl = "https://www.payfast.co.za/eng/process";

        /// <summary>Sandbox endpoint for validating a received notification.</summary>
        private const string SandboxValidateUrl = "https://sandbox.payfast.co.za/eng/query/validate";

        /// <summary>Live endpoint for validating a received notification.</summary>
        private const string LiveValidateUrl = "https://www.payfast.co.za/eng/query/validate";

        private readonly PayFastSettings _settings;
        private readonly HttpClient _httpClient;
        private readonly ILogger<PayfastService> _logger;

        #endregion

        /// <summary>
        /// Initializes a new instance of the <see cref="PayfastService"/> class.
        /// </summary>
        /// <param name="options">The PayFast configuration settings.</param>
        /// <param name="httpClient">Client used for the notification validation postback.</param>
        /// <param name="logger">Logger for signature and validation outcomes.</param>
        /// <exception cref="ArgumentNullException">Thrown if any argument is null.</exception>
        public PayfastService(
            IOptions<PayFastSettings> options,
            HttpClient httpClient,
            ILogger<PayfastService> logger)
        {
            _settings = options?.Value ?? throw new ArgumentNullException(nameof(options));
            _httpClient = httpClient ?? throw new ArgumentNullException(nameof(httpClient));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        }

        /// <inheritdoc />
        public Dictionary<string, string> CreatePaymentRequest(PayfastPaymentRequest request)
        {
            ArgumentNullException.ThrowIfNull(request);

            // Order matters: PayFast builds the signature string from the fields in this
            // exact sequence, so the dictionary must preserve insertion order.
            var fields = new Dictionary<string, string>
            {
                ["merchant_id"] = _settings.MerchantId,
                ["merchant_key"] = _settings.MerchantKey,
                ["return_url"] = request.ReturnUrl,
                ["cancel_url"] = request.CancelUrl,
                ["notify_url"] = request.NotifyUrl,
                ["name_first"] = request.BuyerFirstName,
                ["name_last"] = request.BuyerLastName,
                ["email_address"] = request.BuyerEmail,
                // Echoed back on the notification, which is how a payment is correlated
                // to its record here. Previously absent, so a notification could not be
                // matched to anything.
                ["m_payment_id"] = request.PaymentId.ToString(),
                // Invariant culture with two decimals. amount.ToString() previously used the
                // current culture, so on an af-ZA or similar server it emitted "500,00" and
                // PayFast rejected the amount.
                ["amount"] = request.Amount.ToString("F2", CultureInfo.InvariantCulture),
                ["item_name"] = request.ItemName,
            };

            // Drop empties before signing: PayFast excludes blank fields from the signature,
            // and posting a field that was not signed invalidates the signature.
            var payload = fields
                .Where(kvp => !string.IsNullOrWhiteSpace(kvp.Value))
                .ToDictionary(kvp => kvp.Key, kvp => kvp.Value);

            payload[SignatureField] = ComputeSignature(payload, _settings.Passphrase);

            return payload;
        }

        /// <inheritdoc />
        public string GetPayFastUrl() => _settings.IsSandbox ? SandboxProcessUrl : LiveProcessUrl;

        /// <inheritdoc />
        public bool IsValidNotificationSignature(IDictionary<string, string> notification)
        {
            ArgumentNullException.ThrowIfNull(notification);

            if (!notification.TryGetValue(SignatureField, out var supplied) || string.IsNullOrWhiteSpace(supplied))
            {
                _logger.LogWarning("PayFast notification carried no signature.");
                return false;
            }

            // Signed over every field except the signature itself, in the order received.
            var signed = notification
                .Where(kvp => !string.Equals(kvp.Key, SignatureField, StringComparison.OrdinalIgnoreCase))
                .ToDictionary(kvp => kvp.Key, kvp => kvp.Value);

            var expected = ComputeSignature(signed, _settings.Passphrase);

            // Fixed-time comparison: a byte-by-byte early exit would leak how much of a
            // guessed signature was correct.
            var matches = CryptographicOperations.FixedTimeEquals(
                Encoding.ASCII.GetBytes(expected),
                Encoding.ASCII.GetBytes(supplied.Trim().ToLowerInvariant()));

            if (!matches)
            {
                _logger.LogWarning("PayFast notification signature did not match.");
            }

            return matches;
        }

        /// <inheritdoc />
        public async Task<bool> ValidateNotificationWithPayfastAsync(
            IDictionary<string, string> notification,
            CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(notification);

            var validateUrl = _settings.IsSandbox ? SandboxValidateUrl : LiveValidateUrl;

            try
            {
                // Posted back verbatim, signature included: PayFast answers VALID only for a
                // notification it actually sent.
                using var content = new FormUrlEncodedContent(notification);
                using var response = await _httpClient
                    .PostAsync(validateUrl, content, cancellationToken)
                    .ConfigureAwait(false);

                if (!response.IsSuccessStatusCode)
                {
                    _logger.LogWarning(
                        "PayFast validation postback returned {StatusCode}.", (int)response.StatusCode);
                    return false;
                }

                var body = (await response.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false))
                           ?.Trim();

                var valid = body?.StartsWith("VALID", StringComparison.OrdinalIgnoreCase) == true;

                if (!valid)
                {
                    _logger.LogWarning("PayFast did not confirm the notification. Response: {Response}", body);
                }

                return valid;
            }
            catch (Exception ex)
            {
                // Fail closed. An unreachable gateway must not be treated as confirmation.
                _logger.LogError(ex, "Calling the PayFast validation endpoint failed.");
                return false;
            }
        }

        #region Private Methods

        /// <summary>
        /// Builds the PayFast MD5 signature over the supplied fields.
        /// </summary>
        /// <param name="fields">The fields to sign, in order.</param>
        /// <param name="passphrase">The merchant passphrase, if one is configured.</param>
        /// <returns>The lowercase hexadecimal signature.</returns>
        /// <remarks>
        /// MD5 is not a choice: PayFast specifies it. It is a shared-secret integrity check
        /// over a payload, not a password hash, and the server-to-server validation postback
        /// is what actually authenticates the notification.
        /// </remarks>
        private static string ComputeSignature(IDictionary<string, string> fields, string passphrase)
        {
            var builder = new StringBuilder();

            foreach (var kvp in fields)
            {
                if (string.IsNullOrWhiteSpace(kvp.Value))
                {
                    continue;
                }

                builder
                    .Append(kvp.Key)
                    .Append('=')
                    .Append(UrlEncodeForPayfast(kvp.Value.Trim()))
                    .Append('&');
            }

            if (builder.Length > 0)
            {
                builder.Length--; // drop the trailing '&'
            }

            if (!string.IsNullOrWhiteSpace(passphrase))
            {
                builder.Append("&passphrase=").Append(UrlEncodeForPayfast(passphrase.Trim()));
            }

            // Deliberately not logged. The previous implementation wrote this string to the
            // console, which disclosed the merchant passphrase in plain text.
            var bytes = MD5.HashData(Encoding.UTF8.GetBytes(builder.ToString()));

            return Convert.ToHexString(bytes).ToLowerInvariant();
        }

        /// <summary>
        /// Encodes a value the way PayFast expects for signature input.
        /// </summary>
        /// <remarks>
        /// PayFast expects spaces as <c>+</c> and the percent-escapes in upper case — but only
        /// the escapes, not the value itself. The previous implementation called
        /// <c>.ToUpper()</c> on the whole encoded string, which also upper-cased the data, so
        /// any field containing letters produced a signature PayFast could never reproduce.
        /// </remarks>
        private static string UrlEncodeForPayfast(string value)
        {
            var encoded = Uri.EscapeDataString(value).Replace("%20", "+");

            // Upper-case only the two hex digits of each percent-escape.
            var builder = new StringBuilder(encoded.Length);
            for (var i = 0; i < encoded.Length; i++)
            {
                if (encoded[i] == '%' && i + 2 < encoded.Length)
                {
                    builder.Append('%')
                           .Append(char.ToUpperInvariant(encoded[i + 1]))
                           .Append(char.ToUpperInvariant(encoded[i + 2]));
                    i += 2;
                    continue;
                }

                builder.Append(encoded[i]);
            }

            return builder.ToString();
        }

        #endregion
    }
}
