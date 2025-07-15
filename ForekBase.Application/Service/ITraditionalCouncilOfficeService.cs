// <copyright file="ITraditionalCouncilOfficeService.cs" company="Forek ICT Services">
//     Copyright © Forek ICT Services.
// </copyright>
// Created By:      Itumeleng Oliphant - (on DESKTOP-72504AI)
// Created Date:    14/04/2025 14:10 PM
// Purpose:         Defines the ITraditionalCouncilOfficeService service

#region Usings
using ForekBase.Domain.Entities.Common;
using ForekBase.Domain.Entities.ViewModels.Council;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Threading.Tasks;
#endregion

namespace ForekBase.Application.Service
{
    /// <summary>
    /// Service interface for managing Traditional Council Offices.
    /// </summary>
    public interface ITraditionalCouncilOfficeService
    {
        /// <summary>
        /// Retrieves a specific Traditional Council Office by its unique identifier.
        /// </summary>
        /// <param name="id">The unique identifier of the office.</param>
        /// <returns>A task that represents the asynchronous operation. The task result contains the office view model.</returns>
        Task<TraditionalCouncilOfficeViewModel> GetOffice(Guid id);

        /// <summary>
        /// Retrieves all Traditional Council Offices.
        /// </summary>
        /// <returns>A task that represents the asynchronous operation. The task result contains a collection of office view models.</returns>
        Task<IEnumerable<TraditionalCouncilOfficeViewModel>> GetOffices();

        /// <summary>
        /// Creates a new Traditional Council Office.
        /// </summary>
        /// <param name="model">The view model representing the new office to create.</param>
        /// <returns>A task that represents the asynchronous operation. The task result contains the validation response indicating success or failure.</returns>
        Task<ValidationResponse> CreateOffice(TraditionalCouncilOfficeViewModel model);

        /// <summary>
        /// Updates an existing Traditional Council Office.
        /// </summary>
        /// <param name="model">The view model representing the office to update.</param>
        /// <returns>A task that represents the asynchronous operation. The task result contains the validation response indicating success or failure.</returns>
        Task<ValidationResponse> UpdateOffice(TraditionalCouncilOfficeViewModel model);

        /// <summary>
        /// Deletes a Traditional Council Office by its unique identifier.
        /// </summary>
        /// <param name="id">The unique identifier of the office to delete.</param>
        /// <returns>A task that represents the asynchronous operation. The task result contains the validation response indicating success or failure.</returns>
        Task<ValidationResponse> DeleteOffice(Guid id);
    }

}
