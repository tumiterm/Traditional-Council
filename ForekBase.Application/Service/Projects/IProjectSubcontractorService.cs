// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Created By:      IF Oliphant (on IFOliphantPC)
// Created Date:    09/Jun/2025 15:23 PM
// Purpose:         Defines the IProjectSubcontractorService.

#region Usings
using ForekBase.Domain.Entities.Common;
using ForekBase.Domain.Entities.ViewModels.Projects;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
#endregion

namespace ForekBase.Application.Service.Projects
{
    /// <summary>
    /// Defines the contract for project subcontractor-related business logic operations.
    /// </summary>
    public interface IProjectSubcontractorService
    {
        /// <summary>
        /// Adds a new ServiceProvider asynchronously.
        /// </summary>
        /// <param name="projectSubcontractorViewModel">The projectSubcontractor view model containing projectSubcontractor details to add.</param>
        /// <returns>
        /// A <see cref="ValidationResponse"/> indicating the result of the operation, including any validation errors.
        /// </returns>
        Task<ValidationResponse> AddProjectSubcontractorAsync(ProjectSubcontractorViewModel projectSubcontractorViewModel);

        /// <summary>
        /// Updates an existing projectSubcontractor asynchronously.
        /// </summary>
        /// <param name="projectSubcontractorViewModel">The ProjectSubcontractor view model containing updated projectSubcontractor details.</param>
        /// <returns>
        /// A <see cref="ValidationResponse"/> indicating the result of the operation, including any validation errors.
        /// </returns>
        Task<ValidationResponse> UpdateProjectSubcontractorAsync(ProjectSubcontractorViewModel projectSubcontractorViewModel);

        /// <summary>
        /// Deletes an existing ProjectSubcontractor asynchronously.
        /// </summary>
        /// <param name="projectSubcontractorViewModel">The ProjectSubcontractor view model representing the ProjectSubcontractor to delete.</param>
        /// <returns>
        /// A <see cref="ValidationResponse"/> indicating the result of the operation, including any validation errors.
        /// </returns>
        Task<ValidationResponse> DeleteProjectSubcontractorAsync(ProjectSubcontractorViewModel projectSubcontractorViewModel);

        /// <summary>
        /// Retrieves all ProjectSubcontractor asynchronously.
        /// </summary>
        /// <returns>
        /// A task that represents the asynchronous operation. The task result contains a collection of <see cref="ProjectSubcontractorViewModel"/>.
        /// </returns>
        Task<IEnumerable<ProjectSubcontractorViewModel>> GetAllProjectSubcontractorAsync();

        /// <summary>
        /// Retrieves a specific ProjectSubcontractor by its unique identifier asynchronously.
        /// </summary>
        /// <param name="Id">The unique identifier of the ProjectSubcontractor.</param>
        /// <returns>
        /// A task that represents the asynchronous operation. The task result contains the matching <see cref="ProjectSubcontractorViewModel"/>, if found.
        /// </returns>
        Task<ProjectSubcontractorViewModel> GetProjectSubcontractorByIdAsync(Guid Id);
    }
}
