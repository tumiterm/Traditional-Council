// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Purpose:         Defines the PayfastPaymentRequest class

#region Usings
using System;
#endregion

namespace ForekBase.Domain.Entities.Finance.Payfast
{
    /// <summary>
    /// Everything needed to build a signed PayFast payment request.
    /// </summary>
    /// <remarks>
    /// The buyer's name and email are supplied here, from the member's own record, rather
    /// than collected on the checkout page. PayFast signs the posted field set, so a form
    /// that adds buyer fields after the signature was computed produces a payload whose
    /// signature can never match.
    /// </remarks>
    public sealed class PayfastPaymentRequest
    {
        /// <summary>
        /// Gets or sets this application's own identifier for the payment, echoed back by
        /// PayFast as <c>m_payment_id</c> so the notification can be correlated.
        /// </summary>
        public Guid PaymentId { get; set; }

        /// <summary>Gets or sets the description shown to the payer.</summary>
        public string ItemName { get; set; }

        /// <summary>Gets or sets the amount due.</summary>
        public decimal Amount { get; set; }

        /// <summary>Gets or sets the payer's first name.</summary>
        public string BuyerFirstName { get; set; }

        /// <summary>Gets or sets the payer's surname.</summary>
        public string BuyerLastName { get; set; }

        /// <summary>Gets or sets the payer's email address.</summary>
        public string BuyerEmail { get; set; }

        /// <summary>
        /// Gets or sets the absolute URL PayFast returns the payer to after success.
        /// </summary>
        public string ReturnUrl { get; set; }

        /// <summary>
        /// Gets or sets the absolute URL PayFast returns the payer to after cancellation.
        /// </summary>
        public string CancelUrl { get; set; }

        /// <summary>
        /// Gets or sets the absolute URL PayFast posts the instant transaction
        /// notification to, server to server.
        /// </summary>
        public string NotifyUrl { get; set; }
    }
}
