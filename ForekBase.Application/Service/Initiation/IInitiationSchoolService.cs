// <copyright file="IInitiationSchoolService.cs" company="Forek ICT Services">
//     Copyright © Forek ICT Services.
// </copyright>
// Created By:      Itumeleng Oliphant - (on DESKTOP-72504AI)
// Created Date:    21/06/2025 04:02 AM
// Purpose:         Defines the IInitiationSchoolService interface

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
    /// Defines the contract for the Initiation-School related business logic operations.
    /// </summary>
    public interface IInitiationSchoolService
    {
        /// <summary>
        /// Adds a new Initiation-School record asynchronously.
        /// </summary>
        /// <param name="initiationSchoolViewModel">The Initiation-School view model containing Initiation-School details to add.</param>
        /// <returns>
        /// A <see cref="ValidationResponse"/> indicating the result of the operation, including any validation errors.
        /// </returns>
        Task<ValidationResponse> AddInitiationSchoolAsync(InitiationSchoolViewModel initiationSchoolViewModel);

        /// <summary>
        /// Updates an existing Initiation-School asynchronously.
        /// </summary>
        /// <param name="initiationSchoolViewModel">The Initiation-School view model containing updated Initiation-School details.</param>
        /// <returns>
        /// A <see cref="ValidationResponse"/> indicating the result of the operation, including any validation errors.
        /// </returns>
        Task<ValidationResponse> UpdateInitiationSchoolAsync(InitiationSchoolViewModel initiationSchoolViewModel);

        /// <summary>
        /// Deletes an existing Initiation-School asynchronously.
        /// </summary>
        /// <param name="initiationSchoolViewModel">The Initiation-School view model representing the Initiation-School to delete.</param>
        /// <returns>
        /// A <see cref="ValidationResponse"/> indicating the result of the operation, including any validation errors.
        /// </returns>
        Task<ValidationResponse> DeleteInitiationSchoolAsync(InitiationSchoolViewModel initiationSchoolViewModel);

        /// <summary>
        /// Retrieves all Initiation-School asynchronously.
        /// </summary>
        /// <returns>
        /// A task that represents the asynchronous operation. The task result contains a collection of <see cref="InitiationSchoolViewModel"/>.
        /// </returns>
        Task<IEnumerable<InitiationSchoolViewModel>> GetAllInitiationSchoolsAsync();

        /// <summary>
        /// Retrieves a specific Initiation-School by its unique identifier asynchronously.
        /// </summary>
        /// <param name="Id">The unique identifier of the Initiation-School.</param>
        /// <returns>
        /// A task that represents the asynchronous operation. The task result contains the matching <see cref="InitiationSchoolViewModel"/>, if found.
        /// </returns>
        Task<InitiationSchoolViewModel> GetInitiationSchoolByIdAsync(Guid Id);
    }
}
