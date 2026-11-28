// <copyright file="PaymentService.cs" company="Forek ICT Services">
//     Copyright © Forek ICT Services.
// </copyright>
// Created By:      Itumeleng Oliphant - (on DESKTOP-72504AI)
// Created Date:    23/06/2025 02:04 AM
// Purpose:         Defines the PaymentService.

#region Usings
using AutoMapper;
using ForekBase.Application.Common.Interfaces;
using ForekBase.Domain.Entities.Common;
using ForekBase.Domain.Entities.Enums;
using ForekBase.Domain.Entities.Finance;
using ForekBase.Domain.Entities.ViewModels;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Security.Cryptography;
using System.Threading;
using System.Threading.Tasks;
#endregion

namespace ForekBase.Application.Service.Finance
{
    /// <summary>
    /// Records and settles payments against community member levies.
    /// </summary>
    public class PaymentService : IPaymentService
    {
        #region Fields

        /// <summary>Audit actor used when no user is attached to the request.</summary>
        private const string SystemActor = "System";

        /// <summary>Prefix for generated transaction numbers.</summary>
        private const string TransactionPrefix = "PAY";

        /// <summary>Attempts allowed when a generated transaction number collides.</summary>
        private const int TransactionNumberAttempts = 5;

        private readonly IUnitOfWork _unitOfWork;
        private readonly ILogger<PaymentService> _logger;
        private readonly IMapper _mapper;
        private readonly ICurrentUserContext _currentUser;

        #endregion

        /// <summary>
        /// Initializes a new instance of the <see cref="PaymentService"/> class.
        /// </summary>
        /// <param name="unitOfWork">The unit of work for data access and persistence.</param>
        /// <param name="logger">The logger used for logging operations.</param>
        /// <param name="mapper">The mapper used to build view models.</param>
        /// <param name="currentUser">Supplies the acting user for audit fields.</param>
        /// <exception cref="ArgumentNullException">Thrown if any argument is null.</exception>
        public PaymentService(
            IUnitOfWork unitOfWork,
            ILogger<PaymentService> logger,
            IMapper mapper,
            ICurrentUserContext currentUser)
        {
            _unitOfWork = unitOfWork ?? throw new ArgumentNullException(nameof(unitOfWork));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
            _mapper = mapper ?? throw new ArgumentNullException(nameof(mapper));
            _currentUser = currentUser ?? throw new ArgumentNullException(nameof(currentUser));
        }

        /// <inheritdoc />
        public async Task<PaymentResult> AddPaymentAsync(
            PaymentViewModel paymentViewModel,
            CancellationToken cancellationToken = default)
        {
            if (paymentViewModel == null)
            {
                return PaymentResult.Failed("No payment details were supplied.");
            }

            if (paymentViewModel.Amount <= 0)
            {
                return PaymentResult.Failed("The payment amount must be greater than zero.");
            }

            // Previously dereferenced as paymentViewModel.CommunityMemberLevyId.Value before
            // any check, so a payment not tied to a levy threw instead of being rejected.
            if (!paymentViewModel.CommunityMemberLevyId.HasValue ||
                paymentViewModel.CommunityMemberLevyId.Value == Guid.Empty)
            {
                return PaymentResult.Failed("A levy must be selected for this payment.");
            }

            var memberLevyId = paymentViewModel.CommunityMemberLevyId.Value;

            try
            {
                var memberLevy = await _unitOfWork.CommunityMemberLevy.GetEntityAsync<CommunityMemberLevy>(
                    cml => cml.Id == memberLevyId,
                    includes: "Levy",
                    asNoTracking: false);

                if (memberLevy?.Levy == null)
                {
                    return PaymentResult.Failed("The selected levy could not be found.");
                }

                if (memberLevy.IsPaid)
                {
                    return PaymentResult.Failed("That levy has already been settled.");
                }

                // Outstanding balance is the levy amount less everything already completed
                // against it. The previous check compared the payment to the full levy amount
                // and ignored prior payments entirely.
                var alreadyPaid = await GetCompletedTotalAsync(memberLevyId, cancellationToken)
                    .ConfigureAwait(false);
                var outstanding = memberLevy.Levy.Amount - alreadyPaid;

                if (outstanding <= 0)
                {
                    return PaymentResult.Failed("That levy has already been settled in full.");
                }

                if (paymentViewModel.Amount > outstanding)
                {
                    return PaymentResult.Failed(
                        $"Payment of {Money(paymentViewModel.Amount)} exceeds the outstanding balance of {Money(outstanding)}.");
                }

                var actor = GetActor();
                var timestamp = DateTime.UtcNow;

                // Cash is in hand, so it is complete on capture. Gateway methods are not
                // settled until the gateway confirms them.
                var isCash = paymentViewModel.PaymentMethod == ePaymentType.Cash;

                var payment = new Payment
                {
                    Id = Guid.NewGuid(),
                    CommunityMemberId = memberLevy.CommunityMemberId,
                    CommunityMemberLevyId = memberLevyId,
                    LevyId = memberLevy.LevyId,
                    Amount = paymentViewModel.Amount,
                    PaymentDate = timestamp,
                    PaymentMethod = paymentViewModel.PaymentMethod,
                    ReferenceNumber = paymentViewModel.ReferenceNumber?.Trim(),
                    Notes = paymentViewModel.Notes?.Trim(),
                    TransactionNumber = await GenerateTransactionNumberAsync(cancellationToken).ConfigureAwait(false),
                    Status = isCash ? ePaymentStatus.Completed : ePaymentStatus.Pending,
                    ConfirmedOn = isCash ? timestamp : null,
                    CreatedBy = actor,
                    CreatedOn = timestamp,
                    ModifiedBy = actor,
                    ModifiedOn = timestamp,
                };

                await _unitOfWork.Payment.CreateEntityAsync(payment, cancellationToken: cancellationToken)
                    .ConfigureAwait(false);

                if (isCash)
                {
                    SettleIfCovered(memberLevy, alreadyPaid + payment.Amount, actor, timestamp);
                }

                // One commit for the payment and any levy change together. The previous
                // implementation updated the levy through another service that saved on its
                // own, so the levy could be marked paid even if the payment insert failed —
                // despite the method claiming to be atomic.
                await _unitOfWork.SaveChangesAsync().ConfigureAwait(false);

                _logger.LogInformation(
                    "Recorded {Status} payment {TransactionNumber} of {Amount} for levy {MemberLevyId}.",
                    payment.Status, payment.TransactionNumber, payment.Amount, memberLevyId);

                return new PaymentResult
                {
                    Response = new ValidationResponse { Message = "Payment recorded." },
                    PaymentId = payment.Id,
                    TransactionNumber = payment.TransactionNumber,
                    RequiresGatewayRedirect = !isCash,
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to record a payment for levy {MemberLevyId}.", memberLevyId);
                return PaymentResult.Failed("An unexpected error occurred while recording the payment.");
            }
        }

        /// <inheritdoc />
        public async Task<ValidationResponse> ConfirmPaymentAsync(
            Guid paymentId,
            decimal amountConfirmedByGateway,
            string gatewayReference,
            CancellationToken cancellationToken = default)
        {
            if (paymentId == Guid.Empty)
            {
                return new ValidationResponse("A payment identifier is required.");
            }

            try
            {
                var payment = await _unitOfWork.Payment.GetEntityAsync<Payment>(
                    p => p.Id == paymentId, asNoTracking: false).ConfigureAwait(false);

                if (payment == null)
                {
                    _logger.LogWarning("Confirmation received for unknown payment {PaymentId}.", paymentId);
                    return new ValidationResponse("Payment not found.");
                }

                // Gateways retry notifications, so this must be safe to run repeatedly.
                if (payment.Status == ePaymentStatus.Completed)
                {
                    _logger.LogInformation(
                        "Payment {TransactionNumber} was already confirmed; ignoring duplicate notification.",
                        payment.TransactionNumber);
                    return new ValidationResponse { Message = "Payment already confirmed." };
                }

                if (payment.Status != ePaymentStatus.Pending)
                {
                    _logger.LogWarning(
                        "Refusing to confirm payment {TransactionNumber} in status {Status}.",
                        payment.TransactionNumber, payment.Status);
                    return new ValidationResponse($"Payment is {payment.Status} and cannot be confirmed.");
                }

                // The amount the gateway collected must match what was recorded, or the
                // notification is not for this payment as captured.
                if (amountConfirmedByGateway != payment.Amount)
                {
                    _logger.LogError(
                        "Gateway confirmed {GatewayAmount} for payment {TransactionNumber}, which was recorded as {RecordedAmount}. Not settling.",
                        amountConfirmedByGateway, payment.TransactionNumber, payment.Amount);
                    return new ValidationResponse("The confirmed amount does not match the recorded payment.");
                }

                var actor = GetActor();
                var timestamp = DateTime.UtcNow;

                payment.Status = ePaymentStatus.Completed;
                payment.ConfirmedOn = timestamp;
                payment.GatewayReference = Truncate(gatewayReference?.Trim(), 128);
                payment.ModifiedBy = actor;
                payment.ModifiedOn = timestamp;

                if (payment.CommunityMemberLevyId.HasValue)
                {
                    var memberLevyId = payment.CommunityMemberLevyId.Value;

                    var memberLevy = await _unitOfWork.CommunityMemberLevy.GetEntityAsync<CommunityMemberLevy>(
                        cml => cml.Id == memberLevyId,
                        includes: "Levy",
                        asNoTracking: false).ConfigureAwait(false);

                    if (memberLevy?.Levy != null)
                    {
                        // This payment is still Pending in the database, so include it.
                        var completed = await GetCompletedTotalAsync(memberLevyId, cancellationToken)
                            .ConfigureAwait(false);

                        SettleIfCovered(memberLevy, completed + payment.Amount, actor, timestamp);
                    }
                }

                await _unitOfWork.SaveChangesAsync().ConfigureAwait(false);

                _logger.LogInformation(
                    "Confirmed payment {TransactionNumber} of {Amount} (gateway reference {GatewayReference}).",
                    payment.TransactionNumber, payment.Amount, payment.GatewayReference);

                return new ValidationResponse { Message = "Payment confirmed." };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to confirm payment {PaymentId}.", paymentId);
                return new ValidationResponse("An unexpected error occurred while confirming the payment.");
            }
        }

        /// <inheritdoc />
        public async Task<ValidationResponse> CloseUnsuccessfulPaymentAsync(
            Guid paymentId,
            ePaymentStatus status,
            string reason,
            CancellationToken cancellationToken = default)
        {
            if (status is not (ePaymentStatus.Failed or ePaymentStatus.Cancelled))
            {
                return new ValidationResponse("Only a failed or cancelled status may be applied here.");
            }

            return await ApplyTerminalStatusAsync(paymentId, status, reason, cancellationToken)
                .ConfigureAwait(false);
        }

        /// <inheritdoc />
        public async Task<ValidationResponse> VoidPaymentAsync(
            Guid paymentId,
            string reason,
            CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(reason))
            {
                return new ValidationResponse("A reason is required when voiding a payment.");
            }

            return await ApplyTerminalStatusAsync(paymentId, ePaymentStatus.Voided, reason, cancellationToken)
                .ConfigureAwait(false);
        }

        /// <inheritdoc />
        public async Task<ValidationResponse> UpdatePaymentDetailsAsync(
            Guid paymentId,
            string referenceNumber,
            string notes,
            CancellationToken cancellationToken = default)
        {
            if (paymentId == Guid.Empty)
            {
                return new ValidationResponse("A payment identifier is required.");
            }

            try
            {
                // Previously filtered on `p => p.Id == p.Id`, which is always true, so this
                // loaded and overwrote whichever payment the database returned first.
                var payment = await _unitOfWork.Payment.GetEntityAsync<Payment>(
                    p => p.Id == paymentId, asNoTracking: false).ConfigureAwait(false);

                if (payment == null)
                {
                    return new ValidationResponse("Payment not found.");
                }

                if (referenceNumber != null)
                {
                    payment.ReferenceNumber = Truncate(referenceNumber.Trim(), 64);
                }

                if (notes != null)
                {
                    payment.Notes = Truncate(notes.Trim(), 500);
                }

                payment.ModifiedBy = GetActor();
                payment.ModifiedOn = DateTime.UtcNow;

                await _unitOfWork.SaveChangesAsync().ConfigureAwait(false);

                return new ValidationResponse { Message = "Payment updated." };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to update payment {PaymentId}.", paymentId);
                return new ValidationResponse("An error occurred while updating the payment.");
            }
        }

        /// <inheritdoc />
        public async Task<PagedResult<PaymentViewModel>> GetPaymentsPagedAsync(
            int pageNumber = 1,
            int pageSize = PagedResult<PaymentViewModel>.DefaultPageSize,
            CancellationToken cancellationToken = default)
        {
            var effectiveSize = PagedResult<PaymentViewModel>.ClampPageSize(pageSize);
            var effectivePage = pageNumber < 1 ? 1 : pageNumber;

            try
            {
                var (items, total) = await _unitOfWork.Payment
                    .GetPagedAsync(effectivePage, effectiveSize, cancellationToken)
                    .ConfigureAwait(false);

                return new PagedResult<PaymentViewModel>(
                    _mapper.Map<List<PaymentViewModel>>(items), total, effectivePage, effectiveSize);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to retrieve page {PageNumber} of payments.", effectivePage);
                return PagedResult<PaymentViewModel>.Empty(effectivePage, effectiveSize);
            }
        }

        /// <inheritdoc />
        public async Task<IEnumerable<PaymentViewModel>> GetCommunityMemberPaymentsByIdAsync(
            Guid communityMemberId,
            CancellationToken cancellationToken = default)
        {
            if (communityMemberId == Guid.Empty)
            {
                return Enumerable.Empty<PaymentViewModel>();
            }

            try
            {
                var payments = await _unitOfWork.Payment.GetAllAsync<Payment>(
                    filter: p => p.CommunityMemberId == communityMemberId,
                    sort: q => q.OrderByDescending(p => p.PaymentDate),
                    includes: "CommunityMemberLevy.Levy,CommunityMember,Levy",
                    cancellationToken: cancellationToken).ConfigureAwait(false);

                return payments == null
                    ? Enumerable.Empty<PaymentViewModel>()
                    : _mapper.Map<List<PaymentViewModel>>(payments);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to retrieve payments for member {MemberId}.", communityMemberId);
                return Enumerable.Empty<PaymentViewModel>();
            }
        }

        /// <inheritdoc />
        public async Task<PaymentViewModel> GetPaymentByIdAsync(Guid id, CancellationToken cancellationToken = default)
        {
            if (id == Guid.Empty)
            {
                return null;
            }

            try
            {
                var payment = await _unitOfWork.Payment.GetEntityAsync<Payment>(
                    p => p.Id == id,
                    includes: "CommunityMemberLevy.Levy,CommunityMember,Levy",
                    cancellationToken: cancellationToken).ConfigureAwait(false);

                // Returns null rather than throwing a guard-clause exception, which used to
                // surface an unknown payment id as a 500.
                return payment == null ? null : _mapper.Map<PaymentViewModel>(payment);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to retrieve payment {PaymentId}.", id);
                return null;
            }
        }

        #region Private Methods

        /// <summary>
        /// Applies a terminal status to a payment and recalculates its levy.
        /// </summary>
        private async Task<ValidationResponse> ApplyTerminalStatusAsync(
            Guid paymentId,
            ePaymentStatus status,
            string reason,
            CancellationToken cancellationToken)
        {
            if (paymentId == Guid.Empty)
            {
                return new ValidationResponse("A payment identifier is required.");
            }

            try
            {
                var payment = await _unitOfWork.Payment.GetEntityAsync<Payment>(
                    p => p.Id == paymentId, asNoTracking: false).ConfigureAwait(false);

                if (payment == null)
                {
                    return new ValidationResponse("Payment not found.");
                }

                if (payment.Status == status)
                {
                    return new ValidationResponse { Message = $"Payment is already {status}." };
                }

                var actor = GetActor();
                var timestamp = DateTime.UtcNow;
                var wasCompleted = payment.Status == ePaymentStatus.Completed;

                payment.Status = status;
                payment.ModifiedBy = actor;
                payment.ModifiedOn = timestamp;
                payment.Notes = Truncate(
                    string.IsNullOrWhiteSpace(payment.Notes)
                        ? $"[{status}] {reason}"
                        : $"{payment.Notes} | [{status}] {reason}",
                    500);

                // A completed payment that is being reversed may leave its levy unsettled.
                if (wasCompleted && payment.CommunityMemberLevyId.HasValue)
                {
                    var memberLevyId = payment.CommunityMemberLevyId.Value;

                    var memberLevy = await _unitOfWork.CommunityMemberLevy.GetEntityAsync<CommunityMemberLevy>(
                        cml => cml.Id == memberLevyId,
                        includes: "Levy",
                        asNoTracking: false).ConfigureAwait(false);

                    if (memberLevy?.Levy != null)
                    {
                        var completed = await GetCompletedTotalAsync(memberLevyId, cancellationToken)
                            .ConfigureAwait(false);

                        // This payment is still Completed in the database, so take it out.
                        var remaining = completed - payment.Amount;

                        if (remaining < memberLevy.Levy.Amount && memberLevy.IsPaid)
                        {
                            memberLevy.IsPaid = false;
                            memberLevy.PaidDate = null;
                            memberLevy.ModifiedBy = actor;
                            memberLevy.ModifiedOn = timestamp;

                            _logger.LogInformation(
                                "Levy {MemberLevyId} is no longer settled after voiding payment {TransactionNumber}.",
                                memberLevyId, payment.TransactionNumber);
                        }
                    }
                }

                await _unitOfWork.SaveChangesAsync().ConfigureAwait(false);

                _logger.LogInformation(
                    "Payment {TransactionNumber} set to {Status}. Reason: {Reason}",
                    payment.TransactionNumber, status, reason);

                return new ValidationResponse { Message = $"Payment {status}." };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to set payment {PaymentId} to {Status}.", paymentId, status);
                return new ValidationResponse("An error occurred while updating the payment.");
            }
        }

        /// <summary>
        /// Sums the completed payments recorded against a community member levy.
        /// </summary>
        private async Task<decimal> GetCompletedTotalAsync(Guid memberLevyId, CancellationToken cancellationToken)
        {
            var amounts = await _unitOfWork.Payment.GetAllByAsync<Payment, decimal>(
                filter: p => p.CommunityMemberLevyId == memberLevyId && p.Status == ePaymentStatus.Completed,
                selector: p => p.Amount,
                cancellationToken: cancellationToken).ConfigureAwait(false);

            return amounts?.Sum() ?? 0m;
        }

        /// <summary>
        /// Marks a levy settled once the completed total covers its amount.
        /// </summary>
        /// <remarks>
        /// The previous implementation set <c>IsPaid = true</c> unconditionally on any
        /// payment, so a single rand against a five-hundred rand levy marked it fully paid.
        /// </remarks>
        private void SettleIfCovered(CommunityMemberLevy memberLevy, decimal completedTotal, string actor, DateTime timestamp)
        {
            if (completedTotal < memberLevy.Levy.Amount)
            {
                _logger.LogInformation(
                    "Levy {MemberLevyId} part-paid: {Paid} of {Due}.",
                    memberLevy.Id, completedTotal, memberLevy.Levy.Amount);
                return;
            }

            memberLevy.IsPaid = true;
            memberLevy.PaidDate = timestamp;
            memberLevy.ModifiedBy = actor;
            memberLevy.ModifiedOn = timestamp;
        }

        /// <summary>
        /// Generates a unique, human-readable transaction number.
        /// </summary>
        /// <remarks>
        /// Replaces <c>new Random().NextInt64(0001, 00099).ToString()</c>, which produced a
        /// number between 1 and 98 — so receipts collided almost immediately and a
        /// transaction number identified nothing.
        /// </remarks>
        private async Task<string> GenerateTransactionNumberAsync(CancellationToken cancellationToken)
        {
            for (var attempt = 0; attempt < TransactionNumberAttempts; attempt++)
            {
                var candidate =
                    $"{TransactionPrefix}-{DateTime.UtcNow:yyyyMMdd}-{RandomNumberGenerator.GetHexString(10, lowercase: false)}";

                var exists = await _unitOfWork.Payment
                    .DoesEntityExistAsync<Payment>(p => p.TransactionNumber == candidate)
                    .ConfigureAwait(false);

                if (!exists)
                {
                    return candidate;
                }
            }

            // 10 hex characters give about 1.1e12 values per day; exhausting the attempts
            // means something is wrong rather than unlucky.
            throw new InvalidOperationException(
                "Could not generate a unique transaction number after several attempts.");
        }

        /// <summary>Formats an amount for a user-facing message.</summary>
        private static string Money(decimal amount) => amount.ToString("C", new CultureInfo("en-ZA"));

        /// <summary>Trims a value to fit its column.</summary>
        private static string Truncate(string value, int maxLength)
            => string.IsNullOrEmpty(value) || value.Length <= maxLength ? value : value[..maxLength];

        /// <summary>Returns the acting user for audit fields.</summary>
        private string GetActor()
        {
            var name = _currentUser.Principal?.Identity?.Name;
            return string.IsNullOrWhiteSpace(name) ? SystemActor : name;
        }

        #endregion
    }
}
