// <copyright file="IPayfastService.cs" company="Forek ICT Services">
//     Copyright © Forek ICT Services.
// </copyright>
// Created By:      Itumeleng Oliphant - (on DESKTOP-72504AI)
// Created Date:    19/Jul/2025 15:01 PM
// Purpose:         Defines the IPayfastService contract.

using System.Collections.Generic;

namespace ForekBase.Application.Service.Finance.Payfast
{
    /// <summary>
    /// Defines the contract for interacting with the PayFast payment gateway.
    /// </summary>
    public interface IPayfastService
    {
        /// <summary>
        /// Generates the payment data dictionary required for submitting a payment request to PayFast.
        /// </summary>
        /// <param name="itemName">The name of the item being purchased.</param>
        /// <param name="amount">The payment amount.</param>
        /// <returns>
        /// A dictionary containing key-value pairs of required PayFast payment parameters.
        /// </returns>
        Dictionary<string, string> GeneratePaymentData(string itemName, decimal amount);

        /// <summary>
        /// Gets the PayFast payment URL, returning either the sandbox (test) or live environment URL depending on configuration.
        /// </summary>
        /// <returns>The PayFast URL to which payment data should be posted.</returns>
        string GetPayFastUrl();
    }

}
