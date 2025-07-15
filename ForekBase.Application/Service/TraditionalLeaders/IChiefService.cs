// <copyright file="IChiefService.cs" company="Forek ICT Services">
//     Copyright © Forek ICT Services.
// </copyright>
// Created By:      Itumeleng Oliphant - (on DESKTOP-72504AI)
// Created Date:    13/06/2025 11:49 AM
// Purpose:         Defines the IChiefService interface

#region Usings
using ForekBase.Domain.Entities.Common;
using ForekBase.Domain.Entities.ViewModels;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
#endregion

namespace ForekBase.Application.Service.TraditionalLeaders
{
    /// <summary>
    /// Defines the contract for chief-related business logic operations.
    /// </summary>
    public interface IChiefService
    {
        /// <summary>
        /// Adds a new Chief asynchronously.
        /// </summary>
        /// <param name="chiefViewModel">The Chief view model containing Chief details to add.</param>
        /// <returns>
        /// A <see cref="ValidationResponse"/> indicating the result of the operation, including any validation errors.
        /// </returns>
        Task<ValidationResponse> AddChiefAsync(ChiefViewModel chiefViewModel);

        /// <summary>
        /// Updates an existing ServiceProvider asynchronously.
        /// </summary>
        /// <param name="chiefViewModel">The Chief view model containing updated Chief details.</param>
        /// <returns>
        /// A <see cref="ValidationResponse"/> indicating the result of the operation, including any validation errors.
        /// </returns>
        Task<ValidationResponse> UpdateChiefAsync(ChiefViewModel chiefViewModel);

        /// <summary>
        /// Deletes an existing Chief asynchronously.
        /// </summary>
        /// <param name="chiefViewModel">The Chief view model representing the Chief to delete.</param>
        /// <returns>
        /// A <see cref="ValidationResponse"/> indicating the result of the operation, including any validation errors.
        /// </returns>
        Task<ValidationResponse> DeleteChiefAsync(ChiefViewModel chiefViewModel);

        /// <summary>
        /// Retrieves all Chiefs asynchronously.
        /// </summary>
        /// <returns>
        /// A task that represents the asynchronous operation. The task result contains a collection of <see cref="ChiefViewModel"/>.
        /// </returns>
        Task<IEnumerable<ChiefViewModel>> GetAllChiefsAsync();

        /// <summary>
        /// Retrieves a specific Chief by its unique identifier asynchronously.
        /// </summary>
        /// <param name="Id">The unique identifier of the Chief.</param>
        /// <returns>
        /// A task that represents the asynchronous operation. The task result contains the matching <see cref="ChiefViewModel"/>, if found.
        /// </returns>
        Task<ChiefViewModel> GetChiefByIdAsync(Guid Id);
    }
}
