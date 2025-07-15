// <copyright file="ChiefService.cs" company="Forek ICT Services">
//     Copyright © Forek ICT Services.
// </copyright>
// Created By:      Itumeleng Oliphant - (on DESKTOP-72504AI)
// Created Date:    13/Jun/2025 11:55 AM
// Purpose:         Defines the ChiefService.

#region Usings
using AutoMapper;
using ForekBase.Application.Common.GuardClauses;
using ForekBase.Application.Common.Interfaces;
using ForekBase.Domain.Entities;
using ForekBase.Domain.Entities.Common;
using ForekBase.Domain.Entities.ViewModels;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
#endregion

namespace ForekBase.Application.Service.TraditionalLeaders
{
    /// <summary>
    /// Service responsible for managing Chief operations.
    /// </summary>
    public class ChiefService : IChiefService
    {
        #region Private Fields
        private readonly IUnitOfWork _context;
        private readonly ILogger<ChiefService> _logger;
        private readonly IMapper _mapper;
        #endregion

        /// <summary>
        /// Initializes a new instance of the <see cref="ChiefService"/> class.
        /// </summary>
        /// <param name="context">The database context.</param>
        /// <param name="logger">The logger instance.</param>
        /// <param name="mapper">The auto mapper instance.</param>
        public ChiefService(IUnitOfWork context, ILogger<ChiefService> logger, IMapper mapper)
        {
            _context = context ?? throw new ArgumentNullException(nameof(context));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
            _mapper = mapper ?? throw new ArgumentNullException(nameof(mapper));
        }

        /// <summary>
        /// Asynchronously adds a new chief to the database.
        /// </summary>
        /// <param name="chiefViewModel">The view model containing the chief details to add.</param>
        /// <returns>A <see cref="ValidationResponse"/> indicating success or containing an error message if the operation fails.</returns>
        /// <exception cref="Exception">Thrown if an unexpected error occurs during the operation.</exception>
        public async Task<ValidationResponse> AddChiefAsync(ChiefViewModel chiefViewModel)
        {
            Guard.AgainstNull(chiefViewModel, nameof(chiefViewModel));
            Guard.AgainstNullOrEmpty(chiefViewModel.Name, nameof(chiefViewModel));

            var exists = await _context.Chief.DoesEntityExistAsync<Chief>(c => c.IDNumber == chiefViewModel.IDNumber);

            if (exists)
            {
                string errorMessage = "Error: Senior-Traditional Leader already exists";
                _logger.LogError(errorMessage);
                return new ValidationResponse(errorMessage);
            }

            try
            {
                var traditionalLeader = _mapper.Map<Chief>(chiefViewModel);

                var results = await _context.Project.CreateEntityAsync(traditionalLeader);

                var saveResult = await _context.SaveChangesAsync();

                if (!saveResult.IsError)
                {
                    return new ValidationResponse();
                }
                else
                {
                    string errorMessage = "Failed to save the Senior-Traditional Leader";
                    _logger.LogError(errorMessage);
                    return new ValidationResponse(errorMessage);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "An error occurred while adding the service provider");
                return new ValidationResponse("An error occurred while adding the service provider");
            }
        }

        /// <summary>
        /// Asynchronously deletes th Chief from the database.
        /// </summary>
        /// <param name="chiefViewModel">The view model containing the Chief's details, including the ID of the Chief to delete.</param>
        /// <returns>A <see cref="ValidationResponse"/> indicating success or containing an error message if the operation fails.</returns>
        /// <exception cref="Exception">Thrown if an unexpected error occurs during the operation.</exception>
        public async Task<ValidationResponse> DeleteChiefAsync(ChiefViewModel chiefViewModel)
        {
            Guard.AgainstNull(chiefViewModel, nameof(chiefViewModel));
            Guard.AgainstEmptyGuid(chiefViewModel.Id, nameof(chiefViewModel));

            try
            {
                var chief = await _context.Chief.GetEntityAsync<Chief>(c => c.Id == chiefViewModel.Id);

                Guard.AgainstNull(chief, nameof(chief));

                await _context.Chief.DeleteEntityAsync(chief);
                var saveResult = await _context.SaveChangesAsync();

                if (!saveResult.IsError)
                {
                    return new ValidationResponse();
                }
                else
                {
                    string errorMessage = "Failed to delete the Chief...";
                    _logger.LogError(errorMessage);
                    return new ValidationResponse(errorMessage);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "An error occurred while deleting the Chief");
                return new ValidationResponse("An error occurred while deleting the Chief");
            }
        }

        /// <summary>
        /// Asynchronously retrieves all Chiefs from the database.
        /// </summary>
        /// <returns>An <see cref="IEnumerable{ChiefViewModel}"/> containing all Chiefs, or an empty collection if none are found.</returns>
        /// <exception cref="Exception">Thrown if an unexpected error occurs during the retrieval process.</exception>
        public async Task<IEnumerable<ChiefViewModel>> GetAllChiefsAsync()
        {
            try
            {
                var chiefs = await _context.Chief.GetAllAsync<Chief>(includes: "TraditionalCouncil,Headmen");

                if (chiefs == null || !chiefs.Any())
                {
                    _logger.LogInformation("No Chiefs found...");
                    return Enumerable.Empty<ChiefViewModel>();
                }

                return _mapper.Map<IEnumerable<ChiefViewModel>>(chiefs);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "An error occurred while retrieving chiefs...");
                throw;
            }
        }

        /// <summary>
        /// Asynchronously retrieves a chief by its unique identifier.
        /// </summary>
        /// <param name="Id">The unique identifier of the chief to retrieve.</param>
        /// <returns>A <see cref="ChiefViewModel"/> representing the chief, or null if not found.</returns>
        /// <exception cref="Exception">Thrown if an unexpected error occurs during the retrieval process.</exception>
        public async Task<ChiefViewModel> GetChiefByIdAsync(Guid Id)
        {
            Guard.AgainstEmptyGuid(Id, nameof(Id));

            try
            {
                var chief = await _context.Chief.GetEntityAsync<Chief>(c => c.Id == Id);

                Guard.AgainstNull(chief, nameof(chief));

                return _mapper.Map<ChiefViewModel>(chief);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "An error occurred while retrieving the chief information...");
                throw;
            }
        }

        /// <summary>
        /// Asynchronously updates an existing chief in the database.
        /// </summary>
        /// <param name="chiefViewModel">The view model containing the updated chief details.</param>
        /// <returns>A <see cref="ValidationResponse"/> indicating success or containing an error message if the operation fails.</returns>
        /// <exception cref="Exception">Thrown if an unexpected error occurs during the operation.</exception>
        public async Task<ValidationResponse> UpdateChiefAsync(ChiefViewModel chiefViewModel)
        {
            Guard.AgainstNull(chiefViewModel, nameof(chiefViewModel));
            Guard.AgainstEmptyGuid(chiefViewModel.Id, nameof(chiefViewModel.Id));

            try
            {
                var existingChief = await _context.Chief.GetEntityAsync<Chief>(c => c.Id == chiefViewModel.Id);
                Guard.AgainstNull(existingChief, nameof(existingChief));

                _mapper.Map(chiefViewModel, existingChief);
                await _context.ServiceProvider.UpdateEntityAsync(existingChief);
                var saveResult = await _context.SaveChangesAsync();

                if (!saveResult.IsError)
                {
                    return new ValidationResponse();
                }
                else
                {
                    string errorMessage = "Failed to update the Chief";
                    _logger.LogError(errorMessage);
                    return new ValidationResponse(errorMessage);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "An error occurred while updating the Chief");
                return new ValidationResponse("An error occurred while updating the Chief");
            }
        }
    }
}
