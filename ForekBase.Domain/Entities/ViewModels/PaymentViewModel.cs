// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Created By:      IF Oliphant (on IFOliphantPC)
// Created Date:    21/Jun/2025 04:18 AM
// Purpose:         Defines the PaymentViewModel Class

#region Usings
using ForekBase.Domain.Entities.Enums;
using ForekBase.Domain.Entities.Finance;
using System;
#endregion

namespace ForekBase.Domain.Entities.ViewModels
{
    /// <summary>
    /// Represents a financial transaction made by a community member to settle a levy or other fee.
    /// </summary>
    public record PaymentViewModel
    {
        /// <summary>
        /// The unique identifier of the payment transaction.
        /// </summary>
        public Guid Id { get; set; }

        /// <summary>
        /// The identifier of the community member who made the payment.
        /// </summary>
        public Guid CommunityMemberId { get; set; }

        /// <summary>
        /// The identifier of the specific levy instance being paid for, if applicable.
        /// Nullable to support general or unmatched payments.
        /// </summary>
        public Guid? CommunityMemberLevyId { get; set; }

        /// <summary>
        /// The identifier of the levy paid.
        /// </summary>
        public Guid? LevyId { get; set; }

        /// <summary>
        /// The amount that was paid.
        /// </summary>
        public decimal Amount { get; set; }

        /// <summary>
        /// The date and time the payment was made.
        /// </summary>
        public DateTime PaymentDate { get; set; } = DateTime.UtcNow;

        /// <summary>
        /// The unique transaction number of the payment.
        /// </summary>
        public string TransactionNumber { get; set; }

        /// <summary>
        /// The method of payment used (e.g., Cash, EFT, Mobile Money).
        /// </summary>
        public ePaymentType PaymentMethod { get; set; }

        /// <summary>
        /// Gets or sets where the payment sits in its lifecycle. Only a completed payment
        /// settles a levy; a gateway payment stays pending until PayFast confirms it.
        /// </summary>
        public ePaymentStatus Status { get; set; }

        /// <summary>Gets or sets the payment gateway own reference, once confirmed.</summary>
        public string GatewayReference { get; set; }

        /// <summary>Gets or sets the moment the payment was confirmed, if it has been.</summary>
        public DateTime? ConfirmedOn { get; set; }

        /// <summary>
        /// The payment reference number or proof of payment identifier.
        /// </summary>
        public string ReferenceNumber { get; set; }

        /// <summary>
        /// Any additional notes or remarks related to the payment.
        /// </summary>
        public string Notes { get; set; }

        /// <summary>
        /// Navigation property to the related community member.
        /// </summary>
        public CommunityMember CommunityMember { get; set; }

        /// <summary>
        /// Navigation property to the specific levy instance being paid.
        /// </summary>
        public CommunityMemberLevy CommunityMemberLevy { get; set; }

        /// <summary>
        /// Navigation property to the specific levy being paid.
        /// </summary>
        public Levy Levy { get; set; }

        /// <summary>
        /// The levy name.
        /// </summary>
        public string LevyName { get; set; } 


    }
}
