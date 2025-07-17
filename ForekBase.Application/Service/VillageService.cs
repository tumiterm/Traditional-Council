// <copyright file="VillageService.cs" company="Forek ICT Services">
//     Copyright © Forek ICT Services.
// </copyright>
// Created By:      Itumeleng Oliphant - (on DESKTOP-72504AI)
// Created Date:    08/04/2025 19:01 PM
// Purpose:         Defines the Village Service

#region Usings
using AutoMapper;
using ForekBase.Application.Common.Interfaces;
using ForekBase.Domain.Entities;
using ForekBase.Domain.Entities.Common;
using ForekBase.Domain.Entities.ViewModels;
using ForekBase.Domain.Entities.ViewModels.Village;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

#endregion

namespace ForekBase.Application.Service
{
    /// <summary>
    /// Provides implementation for village-related operations.
    /// </summary>
    public class VillageService : IVillageService
    {
        #region Usings
        /// <summary>
        /// The unit of work used for accessing repositories and committing changes.
        /// </summary>
        private readonly IUnitOfWork _context;

        /// <summary>
        /// Logger instance for logging service operations and errors.
        /// </summary
        private readonly ILogger<VillageService> _logger;

        /// <summary>
        /// Auto-Mapper instance for for mapping.
        /// </summary
        private readonly IMapper _mapper;
        #endregion

        /// <summary>
        /// Initializes a new instance of the <see cref="VillageService"/> class.
        /// </summary>
        /// <param name="context">The unit of work for data access and persistence.</param>
        /// <param name="logger">The logger used for logging operations.</param>
        public VillageService(IUnitOfWork context, ILogger<VillageService> logger, IMapper mapper)
        {
            _context = context;
            _logger = logger;
            _mapper = mapper ?? throw new ArgumentNullException(nameof(mapper));
        }

        /// <summary>
        /// Creates a new village.
        /// </summary>
        /// <param name="createVillageViewModel">The data required to create a new village.</param>
        /// <returns>A task that represents the asynchronous operation. The task result contains a <see cref="ValidationResponse"/> indicating the result of the creation.</returns>
        public async Task<ValidationResponse> CreateVillageAsync(CreateVillageViewModel createVillageViewModel)
        {
            if (createVillageViewModel == null)
            {
                return new ValidationResponse("Input data is null");
            }

            var exists = await _context.Village.DoesEntityExistAsync<Village>(v => v.Name == createVillageViewModel.Name);

            if (exists)
            {
                return new ValidationResponse("Village with this name already exists");
            }

            try
            {
                createVillageViewModel.Code = $"VIL{new Random().Next(100, 900001)}";

                var village = _mapper.Map<Village>(createVillageViewModel);

                var result = await _context.Village.CreateEntityAsync(village);

                if (result == null)
                {
                    return new ValidationResponse("Something went wrong while creating the village");
                }
                var finalResults = await _context.SaveChangesAsync();

                return new ValidationResponse();

            }
            catch (Exception ex)
            {
                throw new Exception(ex.Message);
            }
        }

        /// <summary>
        /// Deletes a village by its unique identifier.
        /// </summary>
        /// <param name="id">The unique identifier of the village to delete.</param>
        /// <returns>A task that represents the asynchronous operation. The task result contains a <see cref="ValidationResponse"/> indicating the result of the deletion.</returns>
        public async Task<ValidationResponse> DeleteVillageAsync(Guid id)
        {
            try
            {
                var village = await _context.Village.GetEntityAsync<Village>(v => v.Id == id);

                if (village == null)
                {
                    return new ValidationResponse("Village not found");
                }

                await _context.Village.DeleteEntityAsync(village);

                return new ValidationResponse();
            }
            catch (Exception ex)
            {
                // Optional: log the exception
                return new ValidationResponse($"Exception occurred: {ex.Message}");
            }
        }

        /// <summary>
        /// Retrieves all villages.
        /// </summary>
        /// <returns>A task that represents the asynchronous operation. The task result contains a collection of <see cref="VillageViewModel"/> instances.</returns>
        public async Task<IEnumerable<VillageViewModel>> GetAllVillagesAsync()
        {
            _logger.LogInformation("Retrieving all villages from database...");

            try
            {
                var villages = await _context.Village.GetAllAsync<Village>(includes: "Headsmen,TraditionalCouncil");

                if (villages == null || !villages.Any())
                {
                    _logger.LogWarning("No villages were found in the database.");
                    return Enumerable.Empty<VillageViewModel>();
                }

                var mappedVillages = _mapper.Map<IEnumerable<VillageViewModel>>(villages);

                _logger.LogInformation("{Count} villages successfully retrieved.", mappedVillages.Count());

                return mappedVillages;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "An error occurred while retrieving villages.");
                throw;
            }
        }

        /// <summary>
        /// Retrieves a specific village by its unique identifier.
        /// </summary>
        /// <param name="id">The unique identifier of the village.</param>
        /// <returns>A task that represents the asynchronous operation. The task result contains the <see cref="VillageViewModel"/> of the specified village.</returns>
        public async Task<VillageViewModel> GetVillageAsync(Guid id)
        {
            _logger.LogInformation("Retrieving village with ID: {VillageId}", id);

            try
            {
                var village = await _context.Village.GetEntityAsync<Village>(v => v.Id == id, includes: "TraditionalCouncil,Headsmen");

                if (village == null)
                {
                    _logger.LogWarning("Village with ID: {VillageId} was not found.", id);
                    return null;
                }

                var viewModel = _mapper.Map<VillageViewModel>(village);

                _logger.LogInformation("Successfully retrieved village with ID: {VillageId}", id);

                return viewModel;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "An error occurred while retrieving village with ID: {VillageId}", id);
                throw;
            }
        }

        /// <summary>
        /// Updates an existing village.
        /// </summary>
        /// <param name="id">The unique identifier of the village to update.</param>
        /// <param name="updateVillageViewModel">The updated data for the village.</param>
        /// <returns>A task that represents the asynchronous operation. The task result contains a <see cref="ValidationResponse"/> indicating the result of the update.</returns>
        public async Task<ValidationResponse> UpdateVillageAsync(Guid id, UpdateVillageViewModel updateVillageViewModel)
        {
            _logger.LogInformation("Attempting to update village with ID: {VillageId}", id);

            try
            {
                var village = await _context.Village.GetEntityAsync<Village>(v => v.Id == id);

                if (village == null)
                {
                    _logger.LogWarning("Village with ID: {VillageId} was not found for update.", id);
                    return new ValidationResponse("Village not found");
                }

                _mapper.Map(updateVillageViewModel, village);

                await _context.Village.Update(village);

                _logger.LogInformation("Successfully updated village with ID: {VillageId}", id);

                return new ValidationResponse();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "An error occurred while updating village with ID: {VillageId}", id);
                return new ValidationResponse($"Exception occurred: {ex.Message}");
            }
        }

        /// <summary>
        /// Retrieves the name of a chief by its unique identifier.
        /// </summary>
        /// <param name="id">The unique identifier of the chief.</param>
        /// <returns>The name of the chief, or null if not found.</returns>
        /// <exception cref="ArgumentException">Thrown when the ID is invalid.</exception>
        /// <exception cref="Exception">Thrown when an unexpected error occurs during retrieval.</exception>
        public async Task<string> GetChiefNameByIdAsync(Guid? id)
        {
            _logger.LogInformation("Attempting to retrieve chief name for ID: {VillageId}", id);

            try
            {
                if (id == Guid.Empty)
                {
                    _logger.LogWarning("Invalid chief ID provided: {VillageId}", id);
                    throw new ArgumentException("chief ID cannot be empty.", nameof(id));
                }

                var chief = await _context.Chief.GetEntityAsync<Chief>(c => c.Id == id);

                if (chief == null)
                {
                    _logger.LogWarning("Chief with ID: {VillageId} was not found.", id);
                }

                return $"{chief.Name} {chief.LastName}";
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "An error occurred while retrieving chief name for ID: {VillageId}", id);
                throw;
            }
        }

        /// <summary>
        /// Asynchronously retrieves a collection of villages formatted for selection controls,
        /// </summary>
        /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
        /// <returns>
        /// A task that represents the asynchronous operation. The task result contains a collection of <see cref="SelectViewModel"/> instances.
        /// </returns>
        public async Task<IEnumerable<SelectViewModel>> GetVillagesForSelectAsync(CancellationToken cancellationToken = default)
        {
            return await _context.Village.GetAllByAsync<Village, SelectViewModel>(selector: m => new SelectViewModel
            {
                Id = m.Id,
                DisplayText = $"({m.Code}) {m.Name}"
            });
        }

        public async Task<IEnumerable<VillageViewModel>> GetVillagesByHeadsman(Guid headsmanId)
        {
            _logger.LogInformation("Retrieving all villages from database...");

            try
            {
                var villages = await _context.Village.GetAllAsync<Village>(v => v.HeadsmenId == headsmanId, includes: "Headsmen");

                if (villages == null || !villages.Any())
                {
                    _logger.LogWarning("No villages were found in the database.");
                    return Enumerable.Empty<VillageViewModel>();
                }

                var mappedVillages = _mapper.Map<IEnumerable<VillageViewModel>>(villages);

                _logger.LogInformation("{Count} villages successfully retrieved.", mappedVillages.Count());

                return mappedVillages;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "An error occurred while retrieving villages.");
                throw;
            }
        }
    }
}
