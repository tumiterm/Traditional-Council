// <copyright file="ProjectSubcontractorService.cs" company="Forek ICT Services">
//     Copyright © Forek ICT Services.
// </copyright>
// Created By:      Itumeleng Oliphant - (on DESKTOP-72504AI)
// Created Date:    09/Jun/2025 15:39 PM
// Purpose:         Defines the ProjectSubcontractorService.

#region Usings
using AutoMapper;
using ForekBase.Application.Common.Interfaces;
using ForekBase.Domain.Entities;
using ForekBase.Domain.Entities.Common;
using ForekBase.Domain.Entities.ViewModels;
using ForekBase.Domain.Entities.ViewModels.Projects;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
#endregion

namespace ForekBase.Application.Service.Projects
{
    /// <summary>
    /// Service responsible for managing project subcontractor-provider operations.
    /// </summary>
    public class ProjectSubcontractorService : IProjectSubcontractorService
    {
        #region Private Fields
        private readonly IUnitOfWork _context;
        private readonly ILogger<ProjectSubcontractorService> _logger;
        private readonly IMapper _mapper;
        #endregion

        /// <summary>
        /// Initializes a new instance of the <see cref="ProjectSubcontractorService"/> class.
        /// </summary>
        /// <param name="context">The database context.</param>
        /// <param name="logger">The logger instance.</param>
        /// <param name="mapper">The auto mapper instance.</param>
        public ProjectSubcontractorService(IUnitOfWork context, ILogger<ProjectSubcontractorService> logger, IMapper mapper)
        {
            _context = context ?? throw new ArgumentNullException(nameof(context));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
            _mapper = mapper ?? throw new ArgumentNullException(nameof(mapper));
        }

        /// <summary>
        /// Asynchronously adds a new projectSubcontractor to the database.
        /// </summary>
        /// <param name="projectSubcontractorViewModel">The view model containing the projectSubcontractor details to add.</param>
        /// <returns>A <see cref="ValidationResponse"/> indicating success or containing an error message if the operation fails.</returns>
        /// <exception cref="Exception">Thrown if an unexpected error occurs during the operation.</exception>
        public async Task<ValidationResponse> AddProjectSubcontractorAsync(ProjectSubcontractorViewModel projectSubcontractorViewModel)
        {
            if (projectSubcontractorViewModel == null)
            {
                string errorMessage = string.Format("Input data is null");
                _logger.LogError(errorMessage);
                return new ValidationResponse(errorMessage);
            }

            var exists = await _context.ProjectSubcontractor.DoesEntityExistAsync<ProjectSubcontractor>(psc => psc.ServiceProviderId == projectSubcontractorViewModel.ServiceProviderId && psc.ProjectId == projectSubcontractorViewModel.ProjectId);

            if (exists)
            {
                string errorMessage = "contractor is already involved with this project";
                _logger.LogError(errorMessage);
                return new ValidationResponse(errorMessage);
            }

            try
            {
                var projectSubcontractor = _mapper.Map<ProjectSubcontractor>(projectSubcontractorViewModel);
                projectSubcontractor.Id = Guid.NewGuid();

                await _context.ProjectSubcontractor.CreateEntityAsync(projectSubcontractor);

                var validationResponse = await _context.SaveChangesAsync();

                if (!validationResponse.IsError)
                {
                    return new ValidationResponse();
                }
                else
                {
                    string errorMessage = "Failed to save the project-subcontractor";
                    _logger.LogError(errorMessage);
                    return new ValidationResponse(errorMessage);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "An error occurred while adding the project-subcontractor");
                return new ValidationResponse("An error occurred while adding the project-subcontractor");
            }
        }

        /// <summary>
        /// Asynchronously deletes a projectSubcontractor from the database.
        /// </summary>
        /// <param name="projectSubcontractorViewModel">The view model containing the projectSubcontractor details, including the ID of the projectSubcontractor to delete.</param>
        /// <returns>A <see cref="ValidationResponse"/> indicating success or containing an error message if the operation fails.</returns>
        /// <exception cref="Exception">Thrown if an unexpected error occurs during the operation.</exception>
        public async Task<ValidationResponse> DeleteProjectSubcontractorAsync(ProjectSubcontractorViewModel projectSubcontractorViewModel)
        {
            if (projectSubcontractorViewModel == null)
            {
                string errorMessage = string.Format("Input data is null");
                _logger.LogError(errorMessage);
                return new ValidationResponse(errorMessage);
            }

            if (projectSubcontractorViewModel.Id == Guid.Empty)
            {
                string errorMessage = "Invalid project subcontractor ID";
                _logger.LogError(errorMessage);
                return new ValidationResponse(errorMessage);
            }

            try
            {
                var projectSubcontractor = await _context.ProjectSubcontractor.GetEntityAsync<ProjectSubcontractor>(psc => psc.Id == projectSubcontractorViewModel.Id);

                if (projectSubcontractor == null)
                {
                    string errorMessage = "Project Subcontractor not found";
                    _logger.LogError(errorMessage);
                    return new ValidationResponse(errorMessage);
                }

                await _context.ProjectSubcontractor.DeleteEntityAsync(projectSubcontractor);
                var saveResult = await _context.SaveChangesAsync();

                if (!saveResult.IsError)
                {
                    return new ValidationResponse();
                }
                else
                {
                    string errorMessage = "Failed to delete the Project Subcontractor";
                    _logger.LogError(errorMessage);
                    return new ValidationResponse(errorMessage);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "An error occurred while deleting the Project Subcontractor");
                return new ValidationResponse("An error occurred while deleting the Project Subcontractor");
            }
        }

        /// <summary>
        /// Asynchronously retrieves all projectSubcontractor from the database.
        /// </summary>
        /// <returns>An <see cref="IEnumerable{ProjectSubcontractorViewModel}"/> containing all projectSubcontractors, or an empty collection if none are found.</returns>
        /// <exception cref="Exception">Thrown if an unexpected error occurs during the retrieval process.</exception>
        public async Task<IEnumerable<ProjectSubcontractorViewModel>> GetAllProjectSubcontractorAsync()
        {
            try
            {
                var projectSubcontractors = await _context.ProjectSubcontractor.GetAllAsync<ProjectSubcontractor>(includes: "Project,ServiceProvider");

                if (projectSubcontractors == null || !projectSubcontractors.Any())
                {
                    _logger.LogInformation("No projectSubcontractors found");
                    return Enumerable.Empty<ProjectSubcontractorViewModel>();
                }

                return _mapper.Map<IEnumerable<ProjectSubcontractorViewModel>>(projectSubcontractors);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "An error occurred while retrieving projectSubcontractors");
                throw;
            }
        }

        /// <summary>
        /// Asynchronously retrieves a projectSubcontractor by its unique identifier.
        /// </summary>
        /// <param name="id">The unique identifier of the projectSubcontractor to retrieve.</param>
        /// <returns>A <see cref="ProjectSubcontractorViewModel"/> representing the projectSubcontractor, or null if not found.</returns>
        /// <exception cref="Exception">Thrown if an unexpected error occurs during the retrieval process.</exception>
        public async Task<ProjectSubcontractorViewModel> GetProjectSubcontractorByIdAsync(Guid id)
        {
            if (id == Guid.Empty)
            {
                string errorMessage = "Invalid projectSubcontractor ID";
                _logger.LogError(errorMessage);
                return null;
            }

            try
            {
                var projectSubcontractor = await _context.ProjectSubcontractor.GetEntityAsync<ProjectSubcontractor>(psc => psc.Id == id, includes: "Project,ServiceProvider");

                if (projectSubcontractor == null)
                {
                    _logger.LogInformation("projectSubcontractor not found for ID: {Id}", id);
                    return null;
                }

                return _mapper.Map<ProjectSubcontractorViewModel>(projectSubcontractor);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "An error occurred while retrieving the projectSubcontractor");
                throw;
            }
        }

        /// <summary>
        /// Asynchronously updates an existing projectSubcontractor in the database.
        /// </summary>
        /// <param name="projectSubcontractorViewModel">The view model containing the updated projectSubcontractor details.</param>
        /// <returns>A <see cref="ValidationResponse"/> indicating success or containing an error message if the operation fails.</returns>
        /// <exception cref="Exception">Thrown if an unexpected error occurs during the operation.</exception>
        public async Task<ValidationResponse> UpdateProjectSubcontractorAsync(ProjectSubcontractorViewModel projectSubcontractorViewModel)
        {
            if (projectSubcontractorViewModel == null)
            {
                string errorMessage = "Input data is null";
                _logger.LogError(errorMessage);
                return new ValidationResponse(errorMessage);
            }

            if (projectSubcontractorViewModel.Id == Guid.Empty)
            {
                string errorMessage = "Invalid projectSubcontractor ID";
                _logger.LogError(errorMessage);
                return new ValidationResponse(errorMessage);
            }

            try
            {

                var existingProjectSubcontractor = await _context.ProjectSubcontractor.GetEntityAsync<ProjectSubcontractor>(psc => psc.Id == projectSubcontractorViewModel.Id);

                if (existingProjectSubcontractor == null)
                {
                    string errorMessage = "projectSubcontractor not found";
                    _logger.LogError(errorMessage);
                    return new ValidationResponse(errorMessage);
                }

                _mapper.Map(projectSubcontractorViewModel, existingProjectSubcontractor);
                await _context.ProjectSubcontractor.UpdateEntityAsync(existingProjectSubcontractor);
                var saveResult = await _context.SaveChangesAsync();

                if (!saveResult.IsError)
                {
                    return new ValidationResponse();
                }
                else
                {
                    string errorMessage = string.Format("Failed to update the projectSubcontractor");
                    _logger.LogError(errorMessage);
                    return new ValidationResponse(errorMessage);
                }
            }
            catch (Exception ex)
            {
                string errorMessage = string.Format("An error occurred while updating the projectSubcontractor");
                _logger.LogError(ex, errorMessage);
                return new ValidationResponse(errorMessage);
            }
        }
    }
}
