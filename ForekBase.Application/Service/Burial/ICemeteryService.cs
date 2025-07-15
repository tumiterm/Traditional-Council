// <copyright file="ICemeteryService.cs" company="Forek ICT Services">
//     Copyright © Forek ICT Services.
// </copyright>
// Created By:      Itumeleng Oliphant - (on DESKTOP-72504AI)
// Created Date:    15/06/2025 18:27 PM
// Purpose:         Defines the ICemeteryService interface

#region Usings
using ForekBase.Domain.Entities.Common;
using ForekBase.Domain.Entities.ViewModels;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
#endregion

namespace ForekBase.Application.Service.Burial
{
    /// <summary>
    /// Defines the contract for cemetery-related business logic operations.
    /// </summary>
    public interface ICemeteryService
    {
        /// <summary>
        /// Adds a new Cemetery asynchronously.
        /// </summary>
        /// <param name="CemeteryViewModel">The Cemetery view model containing Cemetery details to add.</param>
        /// <returns>
        /// A <see cref="ValidationResponse"/> indicating the result of the operation, including any validation errors.
        /// </returns>
        Task<ValidationResponse> AddCemeteryAsync(CemeteryViewModel CemeteryViewModel);

        /// <summary>
        /// Updates an existing Cemetery asynchronously.
        /// </summary>
        /// <param name="CemeteryViewModel">The Cemetery view model containing updated Cemetery details.</param>
        /// <returns>
        /// A <see cref="ValidationResponse"/> indicating the result of the operation, including any validation errors.
        /// </returns>
        Task<ValidationResponse> UpdateCemeteryAsync(CemeteryViewModel CemeteryViewModel);

        /// <summary>
        /// Deletes an existing Cemetery asynchronously.
        /// </summary>
        /// <param name="CemeteryViewModel">The Cemetery view model representing the Cemetery to delete.</param>
        /// <returns>
        /// A <see cref="ValidationResponse"/> indicating the result of the operation, including any validation errors.
        /// </returns>
        Task<ValidationResponse> DeleteCemeteryAsync(CemeteryViewModel CemeteryViewModel);

        /// <summary>
        /// Retrieves all Cemeteries asynchronously.
        /// </summary>
        /// <returns>
        /// A task that represents the asynchronous operation. The task result contains a collection of <see cref="CemeteryViewModel"/>.
        /// </returns>
        Task<IEnumerable<CemeteryViewModel>> GetAllCemeterysAsync();

        /// <summary>
        /// Retrieves a specific Cemetery by its unique identifier asynchronously.
        /// </summary>
        /// <param name="Id">The unique identifier of the Cemetery.</param>
        /// <returns>
        /// A task that represents the asynchronous operation. The task result contains the matching <see cref="CemeteryViewModel"/>, if found.
        /// </returns>
        Task<CemeteryViewModel> GetCemeteryByIdAsync(Guid Id);
    }
}
