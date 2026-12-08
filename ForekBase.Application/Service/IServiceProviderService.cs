// <copyright file="IServiceProviderService.cs" company="Forek ICT Services">
//     Copyright © Forek ICT Services.
// </copyright>
// Created By:      Itumeleng Oliphant - (on DESKTOP-72504AI)
// Created Date:    06/05/2025 12:21 PM
// Purpose:         Defines the IServiceProviderService interface

#region Usings
using ForekBase.Domain.Entities.Common;
using ForekBase.Domain.Entities.Enums;
using ForekBase.Domain.Entities.ViewModels;
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
#endregion

namespace ForekBase.Application.Service
{
    /// <summary>
    /// Defines the contract for service provider-related business logic operations.
    /// </summary>
    public interface IServiceProviderService
    {
        /// <summary>
        /// Adds a new ServiceProvider asynchronously.
        /// </summary>
        /// <param name="ServiceProviderViewModel">The ServiceProvider view model containing ServiceProvider details to add.</param>
        /// <returns>
        /// A <see cref="ValidationResponse"/> indicating the result of the operation, including any validation errors.
        /// </returns>
        Task<ValidationResponse> AddServiceProviderAsync(ServiceProviderViewModel ServiceProviderViewModel);

        /// <summary>
        /// Updates an existing ServiceProvider asynchronously.
        /// </summary>
        /// <param name="ServiceProviderViewModel">The ServiceProvider view model containing updated ServiceProvider details.</param>
        /// <returns>
        /// A <see cref="ValidationResponse"/> indicating the result of the operation, including any validation errors.
        /// </returns>
        Task<ValidationResponse> UpdateServiceProviderAsync(ServiceProviderViewModel ServiceProviderViewModel);

        /// <summary>
        /// Deletes an existing ServiceProvider asynchronously.
        /// </summary>
        /// <param name="ServiceProviderViewModel">The ServiceProvider view model representing the ServiceProvider to delete.</param>
        /// <returns>
        /// A <see cref="ValidationResponse"/> indicating the result of the operation, including any validation errors.
        /// </returns>
        Task<ValidationResponse> DeleteServiceProviderAsync(ServiceProviderViewModel ServiceProviderViewModel);

        /// <summary>
        /// Retrieves all ServiceProviders asynchronously.
        /// </summary>
        /// <returns>
        /// A task that represents the asynchronous operation. The task result contains a collection of <see cref="ServiceProviderViewModel"/>.
        /// </returns>
        Task<IEnumerable<ServiceProviderViewModel>> GetAllServiceProvidersAsync();

        /// <summary>
        /// Retrieves a specific ServiceProvider by its unique identifier asynchronously.
        /// </summary>
        /// <param name="Id">The unique identifier of the ServiceProvider.</param>
        /// <returns>
        /// A task that represents the asynchronous operation. The task result contains the matching <see cref="ServiceProviderViewModel"/>, if found.
        /// </returns>
        Task<ServiceProviderViewModel> GetServiceProviderByIdAsync(Guid Id);

        /// <summary>
        /// Sets a provider's operational status, and changes nothing else.
        /// </summary>
        /// <param name="id">The provider whose status is being set.</param>
        /// <param name="status">The status to record.</param>
        /// <param name="cancellationToken">A token to cancel the operation.</param>
        /// <returns>A <see cref="ValidationResponse"/> indicating the result.</returns>
        /// <remarks>
        /// The status dropdown on the register posted an identifier and a status to the full
        /// edit action, which is a different operation taking a whole form, and relied on the
        /// edit path discarding everything else. It is its own operation, so it is its own
        /// method.
        /// </remarks>
        Task<ValidationResponse> SetOperationalStatusAsync(
            Guid id,
            eServiceProviderOperationStatus status,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Retrieves a simplified list of service providers for dropdown usage.
        /// </summary>
        Task<IEnumerable<SelectViewModel>> GetServiceProvidersForSelectAsync(CancellationToken cancellationToken = default);
    }
}
