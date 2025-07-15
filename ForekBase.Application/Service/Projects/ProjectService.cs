// <copyright file="ProjectService.cs" company="Forek ICT Services">
//     Copyright © Forek ICT Services.
// </copyright>
// Created By:      Itumeleng Oliphant - (on DESKTOP-72504AI)
// Created Date:    04/Jun/2025 00:16 AM
// Purpose:         Defines the ProjectService.

#region Usings
using AutoMapper;
using ForekBase.Application.Common.GuardClauses;
using ForekBase.Application.Common.Interfaces;
using ForekBase.Domain.Entities;
using ForekBase.Domain.Entities.Common;
using ForekBase.Domain.Entities.ViewModels;
using ForekBase.Domain.Entities.ViewModels.Projects;
using Microsoft.EntityFrameworkCore.Query;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
#endregion

namespace ForekBase.Application.Service.Projects
{
    /// <summary>
    /// Service responsible for managing project operations.
    /// </summary>
    public class ProjectService : IProjectService
    {
        #region Private Fields
        private readonly IUnitOfWork _context;
        private readonly ILogger<ProjectService> _logger;
        private readonly IMapper _mapper;
        #endregion

        /// <summary>
        /// Initializes a new instance of the <see cref="ProjectService"/> class.
        /// </summary>
        /// <param name="context">The database context.</param>
        /// <param name="logger">The logger instance.</param>
        /// <param name="mapper">The auto mapper instance.</param>
        public ProjectService(IUnitOfWork context, ILogger<ProjectService> logger, IMapper mapper)
        {
            _context = context ?? throw new ArgumentNullException(nameof(context));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
            _mapper = mapper ?? throw new ArgumentNullException(nameof(mapper));
        }

        /// <summary>
        /// Adds a new project to the system after validating the input data.
        /// </summary>
        /// <param name="projectViewModel">The project data to be added.</param>
        /// <returns>
        /// A <see cref="ValidationResponse"/> indicating success or failure of the operation.
        /// </returns>
        public async Task<ValidationResponse> AddProjectAsync(ProjectViewModel projectViewModel)
        {
            if (projectViewModel == null)
            {
                return new ValidationResponse("Input data is null");
            }

            var exists = await _context.Project.DoesEntityExistAsync<Project>(f => f.Name == projectViewModel.Name);

            if (exists)
            {
                return new ValidationResponse("Project with this name already exists");
            }

            try
            {
                projectViewModel.Id = Guid.NewGuid();
                var project = _mapper.Map<Project>(projectViewModel);    

                var results = await _context.Project.CreateEntityAsync(project);

                if (results == null)
                {
                    return new ValidationResponse("Something went wrong while creating the project"); //overload == failure;
                }
                var finalResults = await _context.SaveChangesAsync();

                return new ValidationResponse(); //no overload == success;

            }
            catch (Exception ex)
            {
                throw new Exception("An error occurred while adding the project.", ex);
            }
        }

        /// <summary>
        /// Asynchronously deletes the project from the database.
        /// </summary>
        /// <param name="projectViewModel">The view model containing the project details, including the ID of the project to delete.</param>
        /// <returns>A <see cref="ValidationResponse"/> indicating success or containing an error message if the operation fails.</returns>
        /// <exception cref="Exception">Thrown if an unexpected error occurs during the operation.</exception>
        public async Task<ValidationResponse> DeleteProjectAsync(ProjectViewModel projectViewModel)
        {
            Guard.AgainstNull(projectViewModel, nameof(projectViewModel));
            Guard.AgainstEmptyGuid(projectViewModel.Id, nameof(projectViewModel));

            try
            {
                var project = await _context.Project.GetEntityAsync<Project>(p => p.Id == projectViewModel.Id);
                Guard.AgainstNull(project, nameof(project));

                await _context.Project.DeleteEntityAsync(project);

                var saveResult = await _context.SaveChangesAsync();

                if (!saveResult.IsError)
                {
                    return new ValidationResponse();
                }
                else
                {
                    string errorMessage = "Failed to delete the project";
                    _logger.LogError(errorMessage);
                    return new ValidationResponse(errorMessage);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "An error occurred while deleting the project");
                return new ValidationResponse("An error occurred while deleting the project");
            }
        }

        /// <summary>
        /// Asynchronously retrieves all projects from the database.
        /// </summary>
        /// <returns>An <see cref="IEnumerable{ProjectViewModel}"/> containing all projects, or an empty collection if none are found.</returns>
        /// <exception cref="Exception">Thrown if an unexpected error occurs during the retrieval process.</exception>
        public async Task<IEnumerable<ProjectViewModel>> GetAllProjectsAsync()
        {
            var projects = await _context.Project.GetAllAsync<Project>(includes:"Village");

            if (projects == null || !projects.Any())
            {
                _logger.LogInformation("No projects available...");
                return Enumerable.Empty<ProjectViewModel>();
            }

            var getProjects = _mapper.Map<IEnumerable<ProjectViewModel>>(projects);

            return getProjects;
        }

        /// <summary>
        /// Asynchronously retrieves a project by its unique identifier.
        /// </summary>
        /// <param name="Id">The unique identifier of the project to retrieve.</param>
        /// <returns>A <see cref="ProjectViewModel"/> representing the project, or null if not found.</returns>
        /// <exception cref="Exception">Thrown if an unexpected error occurs during the retrieval process.</exception>
        public async Task<ProjectViewModel> GetProjectByIdAsync(Guid Id)
        {
            Guard.AgainstEmptyGuid(Id, nameof(Id));

            try
            {
                var project = await _context.ServiceProvider.GetEntityAsync<Project>(p => p.Id == Id);
                Guard.AgainstNull(project, nameof(project));

                return _mapper.Map<ProjectViewModel>(project);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "An error occurred while retrieving the project details");
                throw;
            }
        }

        /// <summary>
        /// Asynchronously updates an existing project in the database.
        /// </summary>
        /// <param name="projectViewModel">The view model containing the updated project details.</param>
        /// <returns>A <see cref="ValidationResponse"/> indicating success or containing an error message if the operation fails.</returns>
        /// <exception cref="Exception">Thrown if an unexpected error occurs during the operation.</exception>
        public async Task<ValidationResponse> UpdateProjectAsync(ProjectViewModel projectViewModel)
        {
            Guard.AgainstNull(projectViewModel, nameof(projectViewModel));
            Guard.AgainstEmptyGuid(projectViewModel.Id, nameof(projectViewModel.Id));

            try
            {
                var existingProject = await _context.Project.GetEntityAsync<Project>(p => p.Id == projectViewModel.Id);
                Guard.AgainstNull(existingProject, nameof(existingProject));

                _mapper.Map(projectViewModel, existingProject);
                await _context.ServiceProvider.UpdateEntityAsync(existingProject);
                var saveResult = await _context.SaveChangesAsync();

                if (!saveResult.IsError)
                {
                    return new ValidationResponse();
                }
                else
                {
                    string errorMessage = "Failed to update the Project Information";
                    _logger.LogError(errorMessage);
                    return new ValidationResponse(errorMessage);
                }

            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "An error occurred while updating the project");
                return new ValidationResponse("An error occurred while updating the project");
            }
        }
    }
}
