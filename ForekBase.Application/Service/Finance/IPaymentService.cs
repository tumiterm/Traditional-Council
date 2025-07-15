// <copyright file="IPaymentService.cs" company="Forek ICT Services">
//     Copyright © Forek ICT Services.
// </copyright>
// Created By:      Itumeleng Oliphant - (on DESKTOP-72504AI)
// Created Date:    21/06/2025 04:21 AM
// Purpose:         Defines the IPaymentService interface

#region Usings
using ForekBase.Domain.Entities.Common;
using ForekBase.Domain.Entities.ViewModels;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
#endregion

namespace ForekBase.Application.Service.Finance
{
    /// <summary>
    /// Defines the contract for the Payment related business logic operations.
    /// </summary>
    public interface IPaymentService
    {
        /// <summary>
        /// Adds a new Payment record asynchronously.
        /// </summary>
        /// <param name="paymentViewModel">The Payment view model containing Payment details to add.</param>
        /// <returns>
        /// A <see cref="ValidationResponse"/> indicating the result of the operation, including any validation errors.
        /// </returns>
        Task<ValidationResponse> AddPaymentAsync(PaymentViewModel paymentViewModel);

        /// <summary>
        /// Updates an existing Payment asynchronously.
        /// </summary>
        /// <param name="paymentViewModel">The Payment view model containing updated Payment details.</param>
        /// <returns>
        /// A <see cref="ValidationResponse"/> indicating the result of the operation, including any validation errors.
        /// </returns>
        Task<ValidationResponse> UpdatePaymentAsync(PaymentViewModel paymentViewModel);

        /// <summary>
        /// Deletes an existing Payment asynchronously.
        /// </summary>
        /// <param name="paymentViewModel">The Payment view model representing the Payment to delete.</param>
        /// <returns>
        /// A <see cref="ValidationResponse"/> indicating the result of the operation, including any validation errors.
        /// </returns>
        Task<ValidationResponse> DeletePaymentAsync(PaymentViewModel paymentViewModel);

        /// <summary>
        /// Retrieves all Payments asynchronously.
        /// </summary>
        /// <returns>
        /// A task that represents the asynchronous operation. The task result contains a collection of <see cref="PaymentViewModel"/>.
        /// </returns>
        Task<IEnumerable<PaymentViewModel>> GetAllPaymentsAsync();

        /// <summary>
        /// Retrieves a specific Payment by its unique identifier asynchronously.
        /// </summary>
        /// <param name="Id">The unique identifier of the Payment.</param>
        /// <returns>
        /// A task that represents the asynchronous operation. The task result contains the matching <see cref="PaymentViewModel"/>, if found.
        /// </returns>
        Task<PaymentViewModel> GetPaymentByIdAsync(Guid Id);

        /// <summary>
        /// Retrieves specific Payment(s) by the unique identifier of the member asynchronously.
        /// </summary>
        /// <param name="communityMemberId">The unique community member identifier.</param>
        /// <returns>
        /// A task that represents the asynchronous operation. The task result contains the matching <see cref="PaymentViewModel"/>, if found.
        /// </returns>
        Task<IEnumerable<PaymentViewModel>> GetCommunityMemberPaymentsByIdAsync(Guid communityMemberId);
    }
}
