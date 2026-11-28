// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Created By:      IF Oliphant (on IFOliphantPC)
// Created Date:    20/Jun/2025 15:06 PM
// Purpose:         Defines the Payment Class

#region Usings
using ForekBase.Domain.Entities.Common;
using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;
using ForekBase.Domain.Entities.Enums;
using System;
using System.ComponentModel.DataAnnotations.Schema;
#endregion

namespace ForekBase.Domain.Entities.Finance
{
    /// <summary>
    /// Represents a financial transaction made by a community member to settle a levy or other fee.
    /// </summary>
    [Table("Payment", Schema = "Finance")]
    // TransactionNumber is the receipt reference and must be unique. It was generated as
    // a random integer between 1 and 98, so collisions were near-certain.
    [Index(nameof(TransactionNumber), IsUnique = true)]
    // The two lookups this table actually serves.
    [Index(nameof(CommunityMemberId))]
    [Index(nameof(CommunityMemberLevyId))]
    public class Payment : IEntity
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
        /// The identifier of the levy paid.
        /// </summary>
        public Guid? LevyId { get; set; }

        /// <summary>
        /// The identifier of the specific levy instance being paid for, if applicable.
        /// Nullable to support general or unmatched payments.
        /// </summary>
        public Guid? CommunityMemberLevyId { get; set; }

        /// <summary>
        /// The amount that was paid.
        /// </summary>
        [Column(TypeName = "decimal(18,2)")]
        public decimal Amount { get; set; }

        /// <summary>
        /// The date and time the payment was made.
        /// </summary>
        public DateTime PaymentDate { get; set; } = DateTime.UtcNow;

        /// <summary>
        /// The method of payment used (e.g., Cash, EFT, Mobile Money).
        /// </summary>
        public ePaymentType PaymentMethod { get; set; }

        /// <summary>
        /// Where this payment sits in its lifecycle. Only <see cref="ePaymentStatus.Completed"/>
        /// payments count towards settling a levy.
        /// </summary>
        public ePaymentStatus Status { get; set; } = ePaymentStatus.Pending;

        /// <summary>
        /// The payment gateway's own reference, recorded when a payment is confirmed, so a
        /// ledger entry can be traced back to the gateway.
        /// </summary>
        [MaxLength(128)]
        public string GatewayReference { get; set; }

        /// <summary>The moment the payment was confirmed, if it has been.</summary>
        public DateTime? ConfirmedOn { get; set; }

        /// <summary>
        /// The payment reference number or proof of payment identifier.
        /// </summary>
        [MaxLength(64)]
        public string ReferenceNumber { get; set; }

        /// <summary>
        /// The unique transaction number of the payment.
        /// </summary>
        [MaxLength(64)]
        public string TransactionNumber { get; set; }

        /// <summary>
        /// Any additional notes or remarks related to the payment.
        /// </summary>
        [MaxLength(500)]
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

        #region IEntity

        /// <summary>
        /// The username or identifier of the user who created the village record.
        /// </summary>
        public string CreatedBy { get; set; } = "System";

        /// <summary>
        /// The date and time when the village record was created.
        /// </summary>
        public DateTime CreatedOn { get; set; } = DateTime.UtcNow;

        /// <summary>
        /// The username or identifier of the user who last modified the village record.
        /// </summary>
        public string ModifiedBy { get; set; } = "System";

        /// <summary>
        /// The date and time when the village record was last modified.
        /// </summary>

        public DateTime ModifiedOn { get; set; } = DateTime.UtcNow;

        /// <summary>
        /// Indicates whether the village record is currently active.
        /// </summary>
        public bool IsActive { get; set; } = true;

        /// <summary>
        /// The version identifier for tracking changes or updates to the village record.
        /// </summary>
        public string Version { get; set; } = "1.0.0";
        #endregion
    }
}
