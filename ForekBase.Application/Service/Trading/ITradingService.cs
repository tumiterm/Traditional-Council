// <copyright file="ITradingService.cs" company="Forek ICT Services">
//     Copyright © Forek ICT Services.
// </copyright>
// Created By:      Itumeleng Oliphant - (on DESKTOP-72504AI)
// Created Date:    04/07/2025 02:23 AM
// Purpose:         Defines the ITradingService interface

#region Usings
using ForekBase.Domain.Entities.Common;
using ForekBase.Domain.Entities.Enums;
using ForekBase.Domain.Entities.ViewModels.Trading;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
#endregion

namespace ForekBase.Application.Service.Trading
{
    /// <summary>
    /// Defines the contract for trading-related business logic operations.
    /// </summary>
    public interface ITradingService
    {
        /// <summary>
        /// Adds a new SpazaHawker asynchronously.
        /// </summary>
        /// <param name="spazaHawkerViewModel">The SpazaHawker view model containing SpazaHawker details to add.</param>
        /// <returns>
        /// A <see cref="ValidationResponse"/> indicating the result of the operation, including any validation errors.
        /// </returns>
        Task<ValidationResponse> AddSpazaHawkerAsync(SpazaHawkerViewModel spazaHawkerViewModel);

        /// <summary>
        /// Updates an existing SpazaHawker asynchronously.
        /// </summary>
        /// <param name="spazaHawkerViewModel">The SpazaHawker view model containing updated SpazaHawker details.</param>
        /// <returns>
        /// A <see cref="ValidationResponse"/> indicating the result of the operation, including any validation errors.
        /// </returns>
        Task<ValidationResponse> UpdateSpazaHawkerAsync(SpazaHawkerViewModel spazaHawkerViewModel, eServiceProviderOperationStatus Status);

        /// <summary>
        /// Deletes an existing SpazaHawker asynchronously.
        /// </summary>
        /// <param name="spazaHawkerViewModel">The SpazaHawker view model representing the SpazaHawker to delete.</param>
        /// <returns>
        /// A <see cref="ValidationResponse"/> indicating the result of the operation, including any validation errors.
        /// </returns>
        Task<ValidationResponse> DeleteSpazaHawkerAsync(SpazaHawkerViewModel spazaHawkerViewModel);

        /// <summary>
        /// Retrieves all SpazaHawkers asynchronously.
        /// </summary>
        /// <returns>
        /// A task that represents the asynchronous operation. The task result contains a collection of <see cref="SpazaHawkerViewModel"/>.
        /// </returns>
        Task<IEnumerable<SpazaHawkerViewModel>> GetAllSpazaHawkersAsync();

        /// <summary>
        /// Retrieves a specific SpazaHawker by its unique identifier asynchronously.
        /// </summary>
        /// <param name="Id">The unique identifier of the SpazaHawker.</param>
        /// <returns>
        /// A task that represents the asynchronous operation. The task result contains the matching <see cref="SpazaHawkerViewModel"/>, if found.
        /// </returns>
        Task<SpazaHawkerViewModel> GetSpazaHawkerByIdAsync(Guid Id);
    }
}
