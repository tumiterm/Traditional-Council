// <copyright file="IPaymentService.cs" company="Forek ICT Services">
//     Copyright © Forek ICT Services.
// </copyright>
// Purpose:         Defines the IPaymentService contract.

#region Usings
using ForekBase.Domain.Entities.Common;
using ForekBase.Domain.Entities.ViewModels;
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
#endregion

namespace ForekBase.Application.Service.Finance
{
    /// <summary>
    /// Records and settles payments against community member levies.
    /// </summary>
    public interface IPaymentService
    {
        /// <summary>
        /// Records a payment.
        /// </summary>
        /// <param name="paymentViewModel">The payment details.</param>
        /// <param name="cancellationToken">A token to observe while saving.</param>
        /// <returns>
        /// The recorded payment on success, carrying its generated identifier and
        /// transaction number, or a failed response describing the problem.
        /// </returns>
        /// <remarks>
        /// Cash is recorded as completed and settles the levy immediately. Gateway methods
        /// (EFT, card, mobile) are recorded as <c>Pending</c> and settle nothing until
        /// <see cref="ConfirmPaymentAsync"/> is called from a verified gateway notification.
        /// </remarks>
        Task<PaymentResult> AddPaymentAsync(
            PaymentViewModel paymentViewModel,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Marks a pending payment as completed and settles its levy if it is now covered.
        /// </summary>
        /// <param name="paymentId">The payment to confirm.</param>
        /// <param name="amountConfirmedByGateway">The amount the gateway says it collected.</param>
        /// <param name="gatewayReference">The gateway's own reference for the transaction.</param>
        /// <param name="cancellationToken">A token to observe while saving.</param>
        /// <returns>A response describing the outcome.</returns>
        /// <remarks>
        /// Idempotent: confirming an already-completed payment succeeds without double
        /// counting, because a gateway may deliver the same notification more than once.
        /// </remarks>
        Task<ValidationResponse> ConfirmPaymentAsync(
            Guid paymentId,
            decimal amountConfirmedByGateway,
            string gatewayReference,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Marks a pending payment as failed or cancelled.
        /// </summary>
        /// <param name="paymentId">The payment to close off.</param>
        /// <param name="status">The terminal status to apply.</param>
        /// <param name="reason">A short reason, appended to the payment notes.</param>
        /// <param name="cancellationToken">A token to observe while saving.</param>
        /// <returns>A response describing the outcome.</returns>
        Task<ValidationResponse> CloseUnsuccessfulPaymentAsync(
            Guid paymentId,
            Domain.Entities.Enums.ePaymentStatus status,
            string reason,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Reverses a payment, leaving the record in place for audit and recalculating
        /// whether its levy is still settled.
        /// </summary>
        /// <param name="paymentId">The payment to void.</param>
        /// <param name="reason">Why it is being voided.</param>
        /// <param name="cancellationToken">A token to observe while saving.</param>
        /// <returns>A response describing the outcome.</returns>
        /// <remarks>
        /// Replaces <c>DeletePaymentAsync</c>. Deleting was both wrong for a financial record
        /// and ineffective: the repository's soft delete had its only mutation commented out,
        /// so deleting a payment silently did nothing while reporting success.
        /// </remarks>
        Task<ValidationResponse> VoidPaymentAsync(
            Guid paymentId,
            string reason,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Updates the editable metadata on a payment. Amounts, methods and links are fixed
        /// once recorded; correct a mistake by voiding and re-capturing.
        /// </summary>
        /// <param name="paymentId">The payment to amend.</param>
        /// <param name="referenceNumber">The payer's reference, if it is being corrected.</param>
        /// <param name="notes">Replacement notes.</param>
        /// <param name="cancellationToken">A token to observe while saving.</param>
        /// <returns>A response describing the outcome.</returns>
        Task<ValidationResponse> UpdatePaymentDetailsAsync(
            Guid paymentId,
            string referenceNumber,
            string notes,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Retrieves one page of payments, newest first.
        /// </summary>
        /// <param name="pageNumber">The 1-based page number.</param>
        /// <param name="pageSize">The page size; clamped to a sane maximum.</param>
        /// <param name="cancellationToken">A token to observe while querying.</param>
        Task<PagedResult<PaymentViewModel>> GetPaymentsPagedAsync(
            int pageNumber = 1,
            int pageSize = PagedResult<PaymentViewModel>.DefaultPageSize,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Retrieves every payment recorded for a community member, newest first.
        /// </summary>
        /// <param name="communityMemberId">The member whose payments to return.</param>
        /// <param name="cancellationToken">A token to observe while querying.</param>
        Task<IEnumerable<PaymentViewModel>> GetCommunityMemberPaymentsByIdAsync(
            Guid communityMemberId,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Retrieves a payment by its identifier.
        /// </summary>
        /// <param name="id">The payment identifier.</param>
        /// <param name="cancellationToken">A token to observe while querying.</param>
        /// <returns>The payment, or <see langword="null"/> if no such payment exists.</returns>
        Task<PaymentViewModel> GetPaymentByIdAsync(Guid id, CancellationToken cancellationToken = default);
    }

    /// <summary>
    /// The outcome of recording a payment.
    /// </summary>
    public sealed class PaymentResult
    {
        /// <summary>Gets or sets the validation outcome.</summary>
        public ValidationResponse Response { get; set; } = new();

        /// <summary>Gets or sets the identifier assigned to the recorded payment.</summary>
        public Guid PaymentId { get; set; }

        /// <summary>Gets or sets the generated transaction number.</summary>
        public string TransactionNumber { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the payment still needs to be taken
        /// through the gateway before it settles anything.
        /// </summary>
        public bool RequiresGatewayRedirect { get; set; }

        /// <summary>Gets a value indicating whether recording the payment failed.</summary>
        public bool IsError => Response?.IsError == true;

        /// <summary>Builds a failed result.</summary>
        /// <param name="message">The reason for failure.</param>
        public static PaymentResult Failed(string message)
            => new() { Response = new ValidationResponse(message) };
    }
}
