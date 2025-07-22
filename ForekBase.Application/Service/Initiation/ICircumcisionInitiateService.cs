// <copyright file="ICircumcisionInitiateService.cs" company="Forek ICT Services">
//     Copyright © Forek ICT Services.
// </copyright>
// Created By:      Itumeleng Oliphant - (on DESKTOP-72504AI)
// Created Date:    21/06/2025 03:44 AM
// Purpose:         Defines the ICircumcisionInitiateService interface

#region Usings
using ForekBase.Domain.Entities.Common;
using ForekBase.Domain.Entities.ViewModels;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
#endregion

namespace ForekBase.Application.Service.Initiation
{
    /// <summary>
    /// Defines the contract for circumcision-related business logic operations.
    /// </summary>
    public interface ICircumcisionInitiateService
    {
        /// <summary>
        /// Adds a new Circumcision-Initiates record asynchronously.
        /// </summary>
        /// <param name="circumcisionInitiateViewModel">The Circumcision-Initiates view model containing Circumcision-Initiates details to add.</param>
        /// <returns>
        /// A <see cref="ValidationResponse"/> indicating the result of the operation, including any validation errors.
        /// </returns>
        Task<ValidationResponse> AddCircumcisionInitiateAsync(CircumcisionInitiateViewModel circumcisionInitiateViewModel);

        /// <summary>
        /// Updates an existing Circumcision-Initiates asynchronously.
        /// </summary>
        /// <param name="circumcisionInitiateViewModel">The Circumcision-Initiates view model containing updated Circumcision-Initiates details.</param>
        /// <returns>
        /// A <see cref="ValidationResponse"/> indicating the result of the operation, including any validation errors.
        /// </returns>
        Task<ValidationResponse> UpdateCircumcisionInitiateAsync(CircumcisionInitiateViewModel circumcisionInitiateViewModel, CircumcisionPartialViewModel partialViewModel);

        /// <summary>
        /// Deletes an existing Circumcision-Initiates asynchronously.
        /// </summary>
        /// <param name="circumcisionInitiateViewModel">The Circumcision-Initiates view model representing the Circumcision-Initiates to delete.</param>
        /// <returns>
        /// A <see cref="ValidationResponse"/> indicating the result of the operation, including any validation errors.
        /// </returns>
        Task<ValidationResponse> DeleteCircumcisionInitiateAsync(CircumcisionInitiateViewModel circumcisionInitiateViewModel);

        /// <summary>
        /// Retrieves all Circumcision-Initiates asynchronously.
        /// </summary>
        /// <returns>
        /// A task that represents the asynchronous operation. The task result contains a collection of <see cref="CircumcisionInitiateViewModel"/>.
        /// </returns>
        Task<IEnumerable<CircumcisionInitiateViewModel>> GetAllCircumcisionInitiatesAsync();

        /// <summary>
        /// Retrieves a specific Circumcision-Initiates by its unique identifier asynchronously.
        /// </summary>
        /// <param name="Id">The unique identifier of the Circumcision-Initiates.</param>
        /// <returns>
        /// A task that represents the asynchronous operation. The task result contains the matching <see cref="CircumcisionInitiateViewModel"/>, if found.
        /// </returns>
        Task<CircumcisionInitiateViewModel> GetCircumcisionInitiateByIdAsync(Guid Id);
    }
}
