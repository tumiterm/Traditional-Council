// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Purpose:         Defines the IPayfastService interface

#region Usings
using ForekBase.Domain.Entities.Finance.Payfast;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
#endregion

namespace ForekBase.Application.Service.Finance.Payfast
{
    /// <summary>
    /// Defines the contract for interacting with the PayFast payment gateway.
    /// </summary>
    public interface IPayfastService
    {
        /// <summary>
        /// Builds the complete, signed field set to post to PayFast.
        /// </summary>
        /// <param name="request">The payment details, including the buyer and callback URLs.</param>
        /// <returns>
        /// The fields to post, in signature order, **including** the <c>signature</c> entry.
        /// </returns>
        /// <remarks>
        /// Replaces <c>GeneratePaymentData(string itemName, decimal amount)</c>, which computed
        /// a signature and then discarded it — the returned dictionary never contained it, and
        /// the checkout view read a <c>ViewBag.Signature</c> that nothing ever set. Every
        /// request was therefore posted unsigned.
        /// </remarks>
        Dictionary<string, string> CreatePaymentRequest(PayfastPaymentRequest request);

        /// <summary>
        /// Gets the PayFast URL to post payment requests to, sandbox or live per configuration.
        /// </summary>
        string GetPayFastUrl();

        /// <summary>
        /// Recomputes the signature over a received instant transaction notification and
        /// compares it with the one supplied.
        /// </summary>
        /// <param name="notification">The posted ITN fields.</param>
        /// <returns><see langword="true"/> if the signature matches.</returns>
        bool IsValidNotificationSignature(IDictionary<string, string> notification);

        /// <summary>
        /// Asks PayFast to confirm that it really sent the notification.
        /// </summary>
        /// <param name="notification">The posted ITN fields.</param>
        /// <param name="cancellationToken">A token to observe while calling PayFast.</param>
        /// <returns><see langword="true"/> if PayFast confirms the notification.</returns>
        /// <remarks>
        /// A signature alone only proves the sender knows the passphrase. This server-to-server
        /// postback is what distinguishes a genuine PayFast notification from a replayed or
        /// forged one, so a payment must not be accepted without it.
        /// </remarks>
        Task<bool> ValidateNotificationWithPayfastAsync(
            IDictionary<string, string> notification,
            CancellationToken cancellationToken = default);
    }
}
