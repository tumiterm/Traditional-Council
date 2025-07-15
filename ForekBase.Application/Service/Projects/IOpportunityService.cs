// <copyright file="IOpportunityService.cs" company="Forek ICT Services">
//     Copyright © Forek ICT Services.
// </copyright>
// Created By:      Itumeleng Oliphant - (on DESKTOP-72504AI)
// Created Date:    04/05/2025 00:12 AM
// Purpose:         Defines the IOpportunityService interface

#region Usings
using ForekBase.Domain.Entities.Common;
using ForekBase.Domain.Entities.ViewModels.Projects;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
#endregion

namespace ForekBase.Application.Service.Opportunitys
{
    /// <summary>
    /// Defines the contract for opportunity-related business logic operations.
    /// </summary>
    public interface IOpportunityService
    {
        /// <summary>
        /// Adds a new Opportunity asynchronously.
        /// </summary>
        /// <param name="OpportunityViewModel">The Opportunity view model containing Opportunity details to add.</param>
        /// <returns>
        /// A <see cref="ValidationResponse"/> indicating the result of the operation, including any validation errors.
        /// </returns>
        Task<ValidationResponse> AddOpportunityAsync(OpportunityViewModel OpportunityViewModel);

        /// <summary>
        /// Updates an existing Opportunity asynchronously.
        /// </summary>
        /// <param name="OpportunityViewModel">The Opportunity view model containing updated Opportunity details.</param>
        /// <returns>
        /// A <see cref="ValidationResponse"/> indicating the result of the operation, including any validation errors.
        /// </returns>
        Task<ValidationResponse> UpdateOpportunityAsync(OpportunityViewModel OpportunityViewModel);

        /// <summary>
        /// Deletes an existing Opportunity asynchronously.
        /// </summary>
        /// <param name="OpportunityViewModel">The Opportunity view model representing the Opportunity to delete.</param>
        /// <returns>
        /// A <see cref="ValidationResponse"/> indicating the result of the operation, including any validation errors.
        /// </returns>
        Task<ValidationResponse> DeleteOpportunityAsync(OpportunityViewModel OpportunityViewModel);

        /// <summary>
        /// Retrieves all Opportunitys asynchronously.
        /// </summary>
        /// <returns>
        /// A task that represents the asynchronous operation. The task result contains a collection of <see cref="OpportunityViewModel"/>.
        /// </returns>
        Task<IEnumerable<OpportunityViewModel>> GetAllOpportunitysAsync();

        /// <summary>
        /// Retrieves a specific Opportunity by its unique identifier asynchronously.
        /// </summary>
        /// <param name="Id">The unique identifier of the Opportunity.</param>
        /// <returns>
        /// A task that represents the asynchronous operation. The task result contains the matching <see cref="OpportunityViewModel"/>, if found.
        /// </returns>
        Task<OpportunityViewModel> GetOpportunityByIdAsync(Guid Id);
    }
}
