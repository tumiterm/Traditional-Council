// <copyright file="TraditionalCouncilService.cs" company="Forek ICT Services">
//     Copyright © Forek ICT Services.
// </copyright>
// Created By:      Itumeleng Oliphant - (on DESKTOP-72504AI)
// Created Date:    20/04/2025 19:47 PM
// Purpose:         Defines the TraditionalCouncilService class

#region Usings
using AutoMapper;
using ForekBase.Application.Common.GuardClauses;
using ForekBase.Application.Common.Interfaces;
using ForekBase.Application.Service.Fam;
using ForekBase.Domain.Entities;
using ForekBase.Domain.Entities.Common;
using ForekBase.Domain.Entities.ViewModels;
using ForekBase.Domain.Entities.ViewModels.TradCouncil;
using ForekBase.Domain.Entities.ViewModels.Village;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
#endregion

namespace ForekBase.Application.Service.TradCouncil
{
    /// <summary>
    /// Service responsible for managing Traditional Council operations.
    /// </summary>
    public class TraditionalCouncilService : ITraditionalCouncilService
    {
        #region Private Fields

        /// <summary>
        /// The unit of work used for accessing repositories and committing changes.
        /// </summary>
        private readonly IUnitOfWork _context;

        /// <summary>
        /// Logger instance for logging service operations and errors.
        /// </summary
        private readonly ILogger<TraditionalCouncilService> _logger;

        /// <summary>
        /// Auto-Mapper instance for for mapping.
        /// </summary
        private readonly IMapper _mapper;

        #endregion

        /// <summary>
        /// Initializes a new instance of the <see cref="TraditionalCouncilService"/> class.
        /// </summary>
        /// <param name="context">The unit of work for data access and persistence.</param>
        /// <param name="logger">The logger used for logging operations.</param>
        public TraditionalCouncilService(IUnitOfWork context, ILogger<TraditionalCouncilService> logger, IMapper mapper)
        {
            _context = context;
            _logger = logger;
            _mapper = mapper ?? throw new ArgumentNullException(nameof(mapper));
        }

        /// <summary>
        /// Creates a new Traditional Council.
        /// </summary>
        /// <param name="model">The data required to create a new Traditional Council.</param>
        /// <returns>A task that represents the asynchronous operation. The task result contains a <see cref="ValidationResponse"/> indicating the result of the creation.</returns>
        public async Task<ValidationResponse> AddTraditionalCouncilAsync(TraditionalCouncilViewModel model)
        {
            if (model == null)
            {
                return new ValidationResponse("Input data is null");
            }

            var exists = await _context.TraditionalCouncil.DoesEntityExistAsync<Domain.Entities.TraditionalCouncil>(v => v.Name == model.Name);

            if (exists)
            {
                return new ValidationResponse("Traditional Council with this name already exists");
            }

            try
            {
                Guid key = Guid.NewGuid();

                Domain.Entities.TraditionalCouncil traditionalCouncil = new()
                {
                    Name = model.Name,
                    EstablishedDate = DateTime.UtcNow,
                    Region = model.Region,
                    ChiefId = model.ChiefId,
                    MunicipalityId = model.MunicipalityId,
                    Province = model.Province,
                    District = model.District,
                    Logo = model.Logo,
                    ContactId = key,
                    Contact = new()
                    {
                        Name = "Contact",
                        PhoneNumber = model.PhoneNumber,
                        Email = model.Email,
                    },
                };

                var doesExist = await _context.TraditionalCouncil.DoesEntityExistAsync<Domain.Entities.TraditionalCouncil>(c => c.ChiefId == model.ChiefId);

                if(doesExist) 
                {
                    return new ValidationResponse("Error: A chief can only belong to one Tribal Council");
                }

                var result = await _context.TraditionalCouncil.CreateEntityAsync(traditionalCouncil);

                if (result == null)
                {
                    return new ValidationResponse("Something went wrong while creating the Traditional Council");
                }
                var finalResults = await _context.SaveChangesAsync();

                return new ValidationResponse();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to add Traditional Council");
                return new ValidationResponse("An unexpected error occurred.");
            }
        }

        /// <summary>
        /// Deletes a Traditional Council by its unique identifier.
        /// </summary>
        /// <param name="id">The unique identifier of the Traditional Council to delete.</param>
        /// <returns>A task that represents the asynchronous operation. The task result contains a <see cref="ValidationResponse"/> indicating the result of the deletion.</returns>
        public async Task<ValidationResponse> DeleteTraditionalCouncilAsync(Guid id)
        {
            try
            {
                var traditionalCouncil = await _context.TraditionalCouncil.GetEntityAsync<Domain.Entities.TraditionalCouncil>(v => v.Id == id);

                if (traditionalCouncil == null)
                {
                    return new ValidationResponse("Traditional Council not found");
                }

                await _context.TraditionalCouncil.DeleteEntityAsync(traditionalCouncil);

                return new ValidationResponse();
            }
            catch (Exception ex)
            {
                // Optional: log the exception
                return new ValidationResponse($"Exception occurred: {ex.Message}");
            }
        }

        /// <summary>
        /// Retrieves all Traditional Councils.
        /// </summary>
        /// <returns>A task that represents the asynchronous operation. The task result contains a collection of <see cref="TraditionalCouncilViewModel"/> instances.</returns>
        public async Task<IEnumerable<TraditionalCouncilViewModel>> GetTraditionalCouncilsAsync()
        {
            _logger.LogInformation("Retrieving all Traditional Council from database...");

            try
            {
                var traditionalCouncils = await _context.TraditionalCouncil.GetAllAsync<Domain.Entities.TraditionalCouncil>(filter:null,includes: "Municipality,Chief,Villages");

                if (traditionalCouncils == null || !traditionalCouncils.Any())
                {
                    _logger.LogWarning("No Traditional Councils were found in the database.");
                    return Enumerable.Empty<TraditionalCouncilViewModel>();
                }

                //var mappedTraditionalCouncil = _mapper.Map<IEnumerable<TraditionalCouncilViewModel>>(traditionalCouncils);

                var mappedTraditionalCouncil = traditionalCouncils.Select(tc => new TraditionalCouncilViewModel
                {
                    EstablishedDate = tc.EstablishedDate,
                    Id = tc.Id,
                    Name = tc.Name,
                    Province = tc.Province,
                    Region = tc.Region,
                    ChiefId = tc.ChiefId,
                    MunicipalityId = tc.MunicipalityId,
                    Villages = tc.Villages,
                    District = tc.District,
                    Municipality = tc.Municipality,
                    Chief = tc.Chief,
                });
                

                _logger.LogInformation("{Count} traditionalCouncils successfully retrieved.", mappedTraditionalCouncil.Count());

                return mappedTraditionalCouncil;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "An error occurred while retrieving traditionalCouncils.");
                throw;
            }
        }

        /// <summary>
        /// Updates an existing TraditionalCouncil.
        /// </summary>
        /// <param name="model">The updated data for the TraditionalCouncil.</param>
        /// <returns>A task that represents the asynchronous operation. The task result contains a <see cref="ValidationResponse"/> indicating the result of the update.</returns>
        public async Task<ValidationResponse> UpdateTraditionalCouncilAsync(TraditionalCouncilViewModel model)
        {
            _logger.LogInformation("Attempting to update TraditionalCouncil with ID: {Id}", model.Id);

            try
            {
                var traditionCouncil = await _context.TraditionalCouncil.GetEntityAsync<Domain.Entities.TraditionalCouncil>(v => v.Id == model.Id);

                if (traditionCouncil == null)
                {
                    _logger.LogWarning("TraditionCouncil with ID: {traditionCouncilId} was not found for update.", model.Id);
                    return new ValidationResponse("Tradition Council not found");
                }

                _mapper.Map(model, traditionCouncil);

                await _context.TraditionalCouncil.Update(traditionCouncil);

                _logger.LogInformation("Successfully updated Tradition Council with ID: {TraditionCouncilId}", model.Id);

                return new ValidationResponse();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "An error occurred while updating Tradition Council with Id: {TraditionCouncilId}", model.Id);
                return new ValidationResponse($"Exception occurred: {ex.Message}");
            }
        }

        /// <summary>
        /// Asynchronously retrieves a Traditional Council by its unique identifier.
        /// </summary>
        /// <param name="id">The unique identifier of the Traditional Council to retrieve.</param>
        /// <returns>A <see cref="TraditionalCouncilViewModel"/> representing the Traditional Council, or null if not found.</returns>
        /// <exception cref="Exception">Thrown if an unexpected error occurs during the retrieval process.</exception>
        public async Task<TraditionalCouncilViewModel> GetTraditionalCouncilAsync(Guid id)
        {
            Guard.AgainstEmptyGuid(id, nameof(id));

            try
            {
                var council = await _context.TraditionalCouncil.GetEntityAsync<Domain.Entities.TraditionalCouncil?>(c => c.Id == id, includes: "Office.Address,Office.ContactDetails,Chief,Villages,Municipality,CouncilMembers");

                Guard.AgainstNull(council, nameof(council));

                return _mapper.Map<TraditionalCouncilViewModel>(council);

            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "An error occurred while retrieving the Traditional Council");
                throw;
            }
        }

        /// <summary>
        /// Asynchronously retrieves a Traditional Council by its village unique identifier.
        /// </summary>
        /// <param name="villageId">The unique identifier of the village to retrieve.</param>
        /// <returns>A <see cref="TraditionalCouncilViewModel"/> representing the Traditional Council, or null if not found.</returns>
        /// <exception cref="Exception">Thrown if an unexpected error occurs during the retrieval process.</exception>
        public async Task<TraditionalCouncilViewModel> GetTraditionalCouncilByVillageIdAsync(Guid villageId)
        {
            Guard.AgainstEmptyGuid(villageId, nameof(villageId));

            try
            {
                var council = await _context.TraditionalCouncil.GetEntityAsync<Domain.Entities.TraditionalCouncil?>(tc => tc.Villages.Any(v => v.Id == villageId), includes: "Office,Chief,Villages,Municipality");

                Guard.AgainstNull(council, nameof(council));

                return _mapper.Map<TraditionalCouncilViewModel>(council);

            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "An error occurred while retrieving the Traditional Council");
                throw;
            }
        }

        /// <summary>
        /// Asynchronously retrieves a collection of municipalities formatted for selection controls,
        /// </summary>
        /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
        /// <returns>
        /// A task that represents the asynchronous operation. The task result contains a collection of <see cref="SelectViewModel"/> instances.
        /// </returns>
        public async Task<IEnumerable<SelectViewModel>> GetTraditionalCouncilsForSelectAsync(CancellationToken cancellationToken = default)
        {
            return await _context.TraditionalCouncil.GetAllByAsync<Domain.Entities.TraditionalCouncil, SelectViewModel>(selector: tc => new SelectViewModel
            {
                Id = tc.Id,
                DisplayText = tc.Name
            });
        }

    }
}
