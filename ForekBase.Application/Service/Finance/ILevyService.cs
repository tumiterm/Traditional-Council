// <copyright file="ILevyService.cs" company="Forek ICT Services">
//     Copyright © Forek ICT Services.
// </copyright>
// Created By:      Itumeleng Oliphant - (on DESKTOP-72504AI)
// Created Date:    21/06/2025 04:10 AM
// Purpose:         Defines the ILevyService interface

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
    /// Defines the contract for the Levy related business logic operations.
    /// </summary>
    public interface ILevyService
    {
        /// <summary>
        /// Adds a new Levy record asynchronously.
        /// </summary>
        /// <param name="levyViewModel">The Levy view model containing Levy details to add.</param>
        /// <returns>
        /// A <see cref="ValidationResponse"/> indicating the result of the operation, including any validation errors.
        /// </returns>
        Task<ValidationResponse> AddLevyAsync(LevyViewModel levyViewModel);

        /// <summary>
        /// Updates an existing Levy asynchronously.
        /// </summary>
        /// <param name="levyViewModel">The Levy view model containing updated Levy details.</param>
        /// <returns>
        /// A <see cref="ValidationResponse"/> indicating the result of the operation, including any validation errors.
        /// </returns>
        Task<ValidationResponse> UpdateLevyAsync(LevyViewModel levyViewModel);

        /// <summary>
        /// Deletes an existing Levy asynchronously.
        /// </summary>
        /// <param name="levyViewModel">The Levy view model representing the Levy to delete.</param>
        /// <returns>
        /// A <see cref="ValidationResponse"/> indicating the result of the operation, including any validation errors.
        /// </returns>
        Task<ValidationResponse> DeleteLevyAsync(LevyViewModel levyViewModel);

        /// <summary>
        /// Retrieves all Levies asynchronously.
        /// </summary>
        /// <returns>
        /// A task that represents the asynchronous operation. The task result contains a collection of <see cref="LevyViewModel"/>.
        /// </returns>
        Task<IEnumerable<LevyViewModel>> GetAllLeviessAsync();

        /// <summary>
        /// Retrieves a specific Levy by its unique identifier asynchronously.
        /// </summary>
        /// <param name="Id">The unique identifier of the Levy.</param>
        /// <returns>
        /// A task that represents the asynchronous operation. The task result contains the matching <see cref="LevyViewModel"/>, if found.
        /// </returns>
        Task<LevyViewModel> GetLevyByIdAsync(Guid Id);
    }
}
