// <copyright file="IProjectService.cs" company="Forek ICT Services">
//     Copyright © Forek ICT Services.
// </copyright>
// Created By:      Itumeleng Oliphant - (on DESKTOP-72504AI)
// Created Date:    04/05/2025 00:06 AM
// Purpose:         Defines the IProjectService interface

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
    /// Defines the contract for project-related business logic operations.
    /// </summary>
    public interface IProjectService
    {
        /// <summary>
        /// Adds a new project asynchronously.
        /// </summary>
        /// <param name="projectViewModel">The project view model containing project details to add.</param>
        /// <returns>
        /// A <see cref="ValidationResponse"/> indicating the result of the operation, including any validation errors.
        /// </returns>
        Task<ValidationResponse> AddProjectAsync(ProjectViewModel projectViewModel);

        /// <summary>
        /// Updates an existing project asynchronously.
        /// </summary>
        /// <param name="projectViewModel">The project view model containing updated project details.</param>
        /// <returns>
        /// A <see cref="ValidationResponse"/> indicating the result of the operation, including any validation errors.
        /// </returns>
        Task<ValidationResponse> UpdateProjectAsync(ProjectViewModel projectViewModel);

        /// <summary>
        /// Deletes an existing project asynchronously.
        /// </summary>
        /// <param name="projectViewModel">The project view model representing the project to delete.</param>
        /// <returns>
        /// A <see cref="ValidationResponse"/> indicating the result of the operation, including any validation errors.
        /// </returns>
        Task<ValidationResponse> DeleteProjectAsync(ProjectViewModel projectViewModel);

        /// <summary>
        /// Retrieves all projects asynchronously.
        /// </summary>
        /// <returns>
        /// A task that represents the asynchronous operation. The task result contains a collection of <see cref="ProjectViewModel"/>.
        /// </returns>
        Task<IEnumerable<ProjectViewModel>> GetAllProjectsAsync();

        /// <summary>
        /// Retrieves a specific project by its unique identifier asynchronously.
        /// </summary>
        /// <param name="Id">The unique identifier of the project.</param>
        /// <returns>
        /// A task that represents the asynchronous operation. The task result contains the matching <see cref="ProjectViewModel"/>, if found.
        /// </returns>
        Task<ProjectViewModel> GetProjectByIdAsync(Guid Id);
    }

}
