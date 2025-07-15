// <copyright file="PaymentService.cs" company="Forek ICT Services">
//     Copyright © Forek ICT Services.
// </copyright>
// Created By:      Itumeleng Oliphant - (on DESKTOP-72504AI)
// Created Date:    23/06/2025 02:04 AM
// Purpose:         Defines the PaymentService.

#region Usings
using AutoMapper;
using ForekBase.Application.Common.GuardClauses;
using ForekBase.Application.Common.Interfaces;
using ForekBase.Application.Service.Community;
using ForekBase.Domain;
using ForekBase.Domain.Entities;
using ForekBase.Domain.Entities.Common;
using ForekBase.Domain.Entities.Finance;
using ForekBase.Domain.Entities.ViewModels;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
#endregion

namespace ForekBase.Application.Service.Finance
{
    public class PaymentService : IPaymentService
    {
        #region Private Fields
        private readonly IUnitOfWork _context;
        private readonly ILogger<PaymentService> _logger;
        private readonly ICommunityMembersService _communityMembersService;
        private readonly ICommunityMemberLevyService _communityMemberLevyService;
        private readonly IMapper _mapper;
        #endregion

        /// <summary>
        /// Initializes a new instance of the <see cref="PaymentService"/> class.
        /// </summary>
        /// <param name="context">The database context.</param>
        /// <param name="logger">The logger instance.</param>
        /// <param name="mapper">The auto mapper instance.</param>
        public PaymentService(IUnitOfWork context, ILogger<PaymentService> logger, IMapper mapper, ICommunityMembersService communityMembersService, ICommunityMemberLevyService communityMemberLevyService)
        {
            _context = context ?? throw new ArgumentNullException(nameof(context));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
            _mapper = mapper ?? throw new ArgumentNullException(nameof(mapper));
            _communityMembersService = communityMembersService ?? throw new ArgumentNullException(nameof(communityMembersService));
            _communityMemberLevyService = communityMemberLevyService ?? throw new ArgumentException(nameof(communityMemberLevyService));
        }

        /// <summary>
        /// Adds a new payment and updates the associated community member levy.
        /// Ensures atomicity between payment creation and levy update.
        /// </summary>
        /// <param name="paymentViewModel">The view model representing payment details.</param>
        /// <returns>Validation response indicating success or failure.</returns>
        public async Task<ValidationResponse> AddPaymentAsync(PaymentViewModel paymentViewModel)
        {
            Guard.AgainstNull(paymentViewModel, nameof(paymentViewModel));

            var validationResult = await ValidatePaymentAmountAsync(paymentViewModel.CommunityMemberLevyId.Value, paymentViewModel.Amount);

            if (validationResult.IsError)
            {
                return new ValidationResponse(validationResult.ErrorDescription);
            }

            try
            {
                paymentViewModel.TransactionNumber = new Random().NextInt64(0001, 00099).ToString();

                var payment = _mapper.Map<Payment>(paymentViewModel);

                var memberLevyPayment = await _communityMemberLevyService.GetCommunityMemberLevyByIdAsync(payment.CommunityMemberLevyId.Value);

                if (memberLevyPayment == null)
                {
                    return new ValidationResponse("Associated levy record not found.");
                }

                memberLevyPayment.IsPaid = true;
                memberLevyPayment.PaidDate = DateTime.UtcNow;

                await _communityMemberLevyService.UpdateCommunityMemberLevyAsync(memberLevyPayment);

                await _context.Payment.CreateEntityAsync(payment);

                var saveResult = await _context.SaveChangesAsync();

                if (saveResult.IsError)
                {
                    const string errorMessage = "Failed to save the Payment or update levy.";
                    _logger.LogError(errorMessage);
                    return new ValidationResponse(errorMessage);
                }

                return new ValidationResponse();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "An error occurred while adding the Payment.");
                return new ValidationResponse("An unexpected error occurred while processing the request.");
            }
        }

        /// <summary>
        /// Asynchronously deletes an Payment from the database.
        /// </summary>
        /// <param name="paymentViewModel">The view model containing the Payment details, including the ID of the Payment to delete.</param>
        /// <returns>A <see cref="ValidationResponse"/> indicating success or containing an error message if the operation fails.</returns>
        /// <exception cref="Exception">Thrown if an unexpected error occurs during the operation.</exception>
        public async Task<ValidationResponse> DeletePaymentAsync(PaymentViewModel paymentViewModel)
        {
            Guard.AgainstNull(paymentViewModel, nameof(paymentViewModel));

            Guard.AgainstEmptyGuid(paymentViewModel.Id, nameof(paymentViewModel.Id));

            try
            {
                var payment = await _context.Payment.GetEntityAsync<Payment>(p => p.Id == paymentViewModel.Id);

                if (payment == null)
                {
                    string errorMessage = "Payment not found";
                    _logger.LogError(errorMessage);
                    return new ValidationResponse(errorMessage);
                }

                await _context.Payment.DeleteEntityAsync(payment);
                var saveResult = await _context.SaveChangesAsync();

                if (!saveResult.IsError)
                {
                    return new ValidationResponse();
                }
                else
                {
                    string errorMessage = "Failed to delete the Payment";
                    _logger.LogError(errorMessage);
                    return new ValidationResponse(errorMessage);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "An error occurred while deleting the Payment");
                return new ValidationResponse("An error occurred while deleting the Payment");
            }
        }

        /// <summary>
        /// Asynchronously retrieves all Payments from the database.
        /// </summary>
        /// <returns>An <see cref="IEnumerable{PaymentViewModel}"/> containing all Payment, or an empty collection if none are found.</returns>
        /// <exception cref="Exception">Thrown if an unexpected error occurs during the retrieval process.</exception>
        public async Task<IEnumerable<PaymentViewModel>> GetAllPaymentsAsync()
        {
            try
            {
                var payments = await _context.Payment.GetAllAsync<Payment>();

                if (payments == null || !payments.Any())
                {
                    _logger.LogInformation("No Payment found");
                    return Enumerable.Empty<PaymentViewModel>();
                }

                return _mapper.Map<IEnumerable<PaymentViewModel>>(payments);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "An error occurred while retrieving Payment...");
                throw;
            }
        }

        /// <summary>
        /// Asynchronously retrieves all Payment(s) by the unique identifier of the community member.
        /// </summary>
        /// <param name="communityMemberId">The unique identifier of the  community member to retrieve.</param>
        /// <returns>A <see cref="PaymentViewModel"/> representing the Payment, or null if not found.</returns>
        /// <exception cref="Exception">Thrown if an unexpected error occurs during the retrieval process.</exception>
        public async Task<IEnumerable<PaymentViewModel>> GetCommunityMemberPaymentsByIdAsync(Guid communityMemberId)
        {
            Guard.AgainstEmptyGuid(communityMemberId, nameof(communityMemberId));   

            var payments = await _context.Payment.GetAllAsync<Payment>(p => p.CommunityMemberId == communityMemberId, includes: "CommunityMemberLevy,CommunityMember");

            var paymentVMs = _mapper.Map<IEnumerable<PaymentViewModel>>(payments);

            return paymentVMs;
        }

        /// <summary>
        /// Asynchronously retrieves a Payment by its unique identifier.
        /// </summary>
        /// <param name="Id">The unique identifier of the Payment to retrieve.</param>
        /// <returns>A <see cref="PaymentViewModel"/> representing the Payment, or null if not found.</returns>
        /// <exception cref="Exception">Thrown if an unexpected error occurs during the retrieval process.</exception>
        public async Task<PaymentViewModel> GetPaymentByIdAsync(Guid Id)
        {
            Guard.AgainstEmptyGuid(Id, nameof(Id));

            try
            {
                var payment = await _context.Payment.GetEntityAsync<Payment>(p => p.Id == Id);

                Guard.AgainstNull(payment, nameof(payment));

                return _mapper.Map<PaymentViewModel>(payment);

            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "An error occurred while retrieving the payment");
                throw;
            }
        }

        /// <summary>
        /// Asynchronously updates an existing Payment in the database.
        /// </summary>
        /// <param name="paymentViewModel">The view model containing the updated Payment details.</param>
        /// <returns>A <see cref="ValidationResponse"/> indicating success or containing an error message if the operation fails.</returns>
        /// <exception cref="Exception">Thrown if an unexpected error occurs during the operation.</exception>
        public async Task<ValidationResponse> UpdatePaymentAsync(PaymentViewModel paymentViewModel)
        {
            Guard.AgainstNull(paymentViewModel, nameof(paymentViewModel));

            Guard.AgainstEmptyGuid(paymentViewModel.Id, nameof(paymentViewModel.Id));

            try
            {
                var existingLevy = await _context.Payment.GetEntityAsync<Payment>(p => p.Id == p.Id);

                Guard.AgainstNull(paymentViewModel, nameof(existingLevy));

                _mapper.Map(paymentViewModel, existingLevy);
                await _context.ServiceProvider.UpdateEntityAsync(existingLevy);
                var saveResult = await _context.SaveChangesAsync();

                if (!saveResult.IsError)
                {
                    return new ValidationResponse();
                }
                else
                {
                    string errorMessage = "Failed to update the Payment";
                    _logger.LogError(errorMessage);
                    return new ValidationResponse(errorMessage);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "An error occurred while updating the Payment");
                return new ValidationResponse("An error occurred while updating the Payment");
            }
        }

        #region Private

        /// <summary>
        /// Validates the payment amount against the associated levy requirement.
        /// Ensures that the amount is not zero, negative, or greater than the required levy amount.
        /// </summary>
        /// <param name="communityMemberLevyId">The ID of the community member's levy.</param>
        /// <param name="paymentAmount">The amount being paid.</param>
        /// <returns>A ValidationResponse indicating success or error with a descriptive message.</returns>
        private async Task<ValidationResponse> ValidatePaymentAmountAsync(Guid communityMemberLevyId, decimal paymentAmount)
        {
            if (paymentAmount <= 0)
            {
                return new ValidationResponse("Invalid payment amount. Amount must be greater than zero.");
            }

            var memberLevy = await _communityMemberLevyService.GetCommunityMemberLevyByIdAsync(communityMemberLevyId);

            if (memberLevy == null)
            {
                return new ValidationResponse("Associated levy not found for the community member.");
            }

            if (paymentAmount > memberLevy.Levy.Amount)
            {
                return new ValidationResponse($"Payment amount (R{paymentAmount}) exceeds required levy amount (R{memberLevy.Levy.Amount}).");
            }

            return new ValidationResponse(); 
        }

        #endregion


    }
}
