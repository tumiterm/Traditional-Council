// <copyright file="CemeteryService.cs" company="Forek ICT Services">
//     Copyright © Forek ICT Services.
// </copyright>
// Created By:      Itumeleng Oliphant - (on DESKTOP-72504AI)
// Created Date:    15/Jun/2025 18:31 PM
// Purpose:         Defines the CemeteryService.

#region Usings
using AutoMapper;
using ForekBase.Application.Common.Interfaces;
using ForekBase.Domain.Entities.Common;
using ForekBase.Domain.Entities.ViewModels;
using ForekBase.Domain.Entities;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using ForekBase.Application.Common.GuardClauses;
#endregion

namespace ForekBase.Application.Service.Burial
{
    /// <summary>
    /// Service responsible for managing cemetery operations.
    /// </summary>
    public class CemeteryService : ICemeteryService
    {
        #region Private Fields
        private readonly IUnitOfWork _context;
        private readonly ILogger<CemeteryService> _logger;
        private readonly IMapper _mapper;
        #endregion

        /// <summary>
        /// Initializes a new instance of the <see cref="CemeteryService"/> class.
        /// </summary>
        /// <param name="context">The database context.</param>
        /// <param name="logger">The logger instance.</param>
        /// <param name="mapper">The auto mapper instance.</param>
        public CemeteryService(IUnitOfWork context, ILogger<CemeteryService> logger, IMapper mapper)
        {
            _context = context ?? throw new ArgumentNullException(nameof(context));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
            _mapper = mapper ?? throw new ArgumentNullException(nameof(mapper));
        }

        /// <summary>
        /// Asynchronously adds a new cemetery to the database.
        /// </summary>
        /// <param name="cemeteryViewModel">The view model containing the cemetery details to add.</param>
        /// <returns>A <see cref="ValidationResponse"/> indicating success or containing an error message if the operation fails.</returns>
        /// <exception cref="Exception">Thrown if an unexpected error occurs during the operation.</exception>
        public async Task<ValidationResponse> AddCemeteryAsync(CemeteryViewModel cemeteryViewModel)
        {
            Guard.AgainstNull(cemeteryViewModel, nameof(cemeteryViewModel));

            Guard.AgainstNullOrEmpty(cemeteryViewModel.Name, nameof(cemeteryViewModel.Name));

            var exists = await _context.Cemetery.DoesEntityExistAsync<Cemetery>(sp => sp.Name == cemeteryViewModel.Name);

            if (exists)
            {
                string errorMessage = "cemetery with this name already exists";
                _logger.LogError(errorMessage);
                return new ValidationResponse(errorMessage);
            }

            try
            {
               cemeteryViewModel.Id = Guid.NewGuid();
               

               var cemetery = _mapper.Map<Cemetery>(cemeteryViewModel);

                var results = await _context.Cemetery.CreateEntityAsync(cemetery);

                var saveResult = await _context.SaveChangesAsync();

                if (!saveResult.IsError)
                {
                    return new ValidationResponse();
                }
                else
                {
                    string errorMessage = "Failed to save the cemetery";
                    _logger.LogError(errorMessage);
                    return new ValidationResponse(errorMessage);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "An error occurred while adding the cemetery");
                return new ValidationResponse("An error occurred while adding the cemetery");
            }
        }

        /// <summary>
        /// Asynchronously deletes a cemetery from the database.
        /// </summary>
        /// <param name="cemeteryViewModel">The view model containing the cemetery details, including the ID of the provider to delete.</param>
        /// <returns>A <see cref="ValidationResponse"/> indicating success or containing an error message if the operation fails.</returns>
        /// <exception cref="Exception">Thrown if an unexpected error occurs during the operation.</exception>
        public async Task<ValidationResponse> DeleteCemeteryAsync(CemeteryViewModel cemeteryViewModel)
        {
            Guard.AgainstNull(cemeteryViewModel, nameof(cemeteryViewModel));
            Guard.AgainstEmptyGuid(cemeteryViewModel.Id, nameof(cemeteryViewModel.Id));

            try
            {
                var cemetery = await _context.Cemetery.GetEntityAsync<Cemetery>(c => c.Id == cemeteryViewModel.Id);

                Guard.AgainstNull(cemetery, nameof(cemetery));

                await _context.Cemetery.DeleteEntityAsync(cemetery);
                var saveResult = await _context.SaveChangesAsync();

                if (!saveResult.IsError)
                {
                    return new ValidationResponse();
                }
                else
                {
                    string errorMessage = "Failed to delete the cemetery";
                    _logger.LogError(errorMessage);
                    return new ValidationResponse(errorMessage);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "An error occurred while deleting the cemetery");
                return new ValidationResponse("An error occurred while deleting the cemetery");
            }
        }

        /// <summary>
        /// Asynchronously retrieves all cemeterys from the database.
        /// </summary>
        /// <returns>An <see cref="IEnumerable{CemeteryViewModel}"/> containing all cemeterys, or an empty collection if none are found.</returns>
        /// <exception cref="Exception">Thrown if an unexpected error occurs during the retrieval process.</exception>
        public async Task<IEnumerable<CemeteryViewModel>> GetAllCemeterysAsync()
        {
            try
            {
                var cemeteries = await _context.Cemetery.GetAllAsync<Cemetery>();

                if (cemeteries == null || !cemeteries.Any())
                {
                    _logger.LogInformation("No cemeteries found");
                    return Enumerable.Empty<CemeteryViewModel>();
                }

                return _mapper.Map<IEnumerable<CemeteryViewModel>>(cemeteries);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "An error occurred while retrieving cemeteries");
                throw;
            }
        }

        /// <summary>
        /// Asynchronously retrieves a cemetery by its unique identifier.
        /// </summary>
        /// <param name="id">The unique identifier of the cemetery to retrieve.</param>
        /// <returns>A <see cref="CemeteryViewModel"/> representing the cemetery, or null if not found.</returns>
        /// <exception cref="Exception">Thrown if an unexpected error occurs during the retrieval process.</exception>
        public async Task<CemeteryViewModel> GetCemeteryByIdAsync(Guid id)
        {
            Guard.AgainstEmptyGuid(id, nameof(id));

            try
            {
                var cemetery = await _context.Cemetery.GetEntityAsync<Cemetery>(sp => sp.Id == id);
                Guard.AgainstNull(cemetery, nameof(cemetery));

                return _mapper.Map<CemeteryViewModel>(cemetery);

            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "An error occurred while retrieving the cemetery");
                throw;
            }
        }

        /// <summary>
        /// Asynchronously updates an existing cemetery in the database.
        /// </summary>
        /// <param name="cemeteryViewModel">The view model containing the updated cemetery details.</param>
        /// <returns>A <see cref="ValidationResponse"/> indicating success or containing an error message if the operation fails.</returns>
        /// <exception cref="Exception">Thrown if an unexpected error occurs during the operation.</exception>
        public async Task<ValidationResponse> UpdateCemeteryAsync(CemeteryViewModel cemeteryViewModel)
        {
            Guard.AgainstNull(cemeteryViewModel, nameof(cemeteryViewModel));
            Guard.AgainstEmptyGuid(cemeteryViewModel.Id, nameof(cemeteryViewModel.Id));

            try
            {
                var existingCemetery = await _context.Cemetery.GetEntityAsync<Cemetery>(c => c.Id == cemeteryViewModel.Id);

                Guard.AgainstNull(existingCemetery, nameof(existingCemetery));

                _mapper.Map(cemeteryViewModel, existingCemetery);
                await _context.Cemetery.UpdateEntityAsync(existingCemetery);
                var saveResult = await _context.SaveChangesAsync();

                if (!saveResult.IsError)
                {
                    return new ValidationResponse();
                }
                else
                {
                    string errorMessage = "Failed to update the cemetery";
                    _logger.LogError(errorMessage);
                    return new ValidationResponse(errorMessage);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "An error occurred while updating the cemetery");
                return new ValidationResponse("An error occurred while updating the cemetery");
            }
        }
    }
}

