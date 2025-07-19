// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Created By:      IF Oliphant (on IFOliphantPC)
// Created Date:    19/Jul/2025 15:03 PM
// Purpose:         Defines the PayFastSettings Class

namespace ForekBase.Domain.Entities.Finance.Payfast
{
    /// <summary>
    /// Represents the configuration settings required to integrate with the PayFast payment gateway.
    /// </summary>
    public class PayFastSettings
    {
        /// <summary>
        /// The PayFast merchant ID assigned to your account.
        /// </summary>
        public string MerchantId { get; set; }

        /// <summary>
        /// The PayFast merchant key associated with your account.
        /// </summary>
        public string MerchantKey { get; set; }

        /// <summary>
        /// An optional passphrase used for additional security when generating PayFast signatures.
        /// </summary>
        public string Passphrase { get; set; }

        /// <summary>
        /// The URL to which PayFast will redirect the user after successful payment.
        /// </summary>
        public string ReturnUrl { get; set; }

        /// <summary>
        /// The URL to which PayFast will redirect the user if the payment is canceled.
        /// </summary>
        public string CancelUrl { get; set; }

        /// <summary>
        /// The URL to which PayFast will send payment notifications (ITN - Instant Transaction Notification).
        /// </summary>
        public string NotifyUrl { get; set; }

        /// <summary>
        /// A flag indicating whether sandbox (test) mode is enabled.
        /// </summary>
        public bool IsSandbox { get; set; }

        /// <summary>
        /// An optional base URL, typically not required unless overriding the default PayFast URLs.
        /// </summary>
        public string BaseUrl { get; set; }
    }

}
