// <copyright file="WardService.cs" company="Forek ICT Services">
//     Copyright © Forek ICT Services.
// </copyright>
// Created By:      Itumeleng Oliphant - (on DESKTOP-72504AI)
// Created Date:    30/05/2025 12:51 PM
// Purpose:         Defines the WardService implementation

#region Usings
using AutoMapper;
using ForekBase.Application.Common.GuardClauses;
using ForekBase.Application.Common.Interfaces;
using ForekBase.Domain.Entities;
using ForekBase.Domain.Entities.Common;
using ForekBase.Domain.Entities.ViewModels;
using ForekBase.Domain.Entities.ViewModels.Village;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
#endregion

namespace ForekBase.Application.Service.Municipal
{
    /// <summary>
    /// Service responsible for managing ward operations.
    /// </summary>
    public class WardService : IWardService
    {
        #region Private Fields
        private readonly IUnitOfWork _context;
        private readonly ILogger<WardService> _logger;
        private readonly IMapper _mapper;
        #endregion

        /// <summary>
        /// Initializes a new instance of the <see cref="WardService"/> class.
        /// </summary>
        /// <param name="context">The database context.</param>
        /// <param name="logger">The logger instance.</param>
        /// <param name="mapper">The auto mapper instance.</param>
        public WardService(IUnitOfWork context, ILogger<WardService> logger, IMapper mapper)
        {
            _context = context;
            _logger = logger;
            _mapper = mapper;
        }

        /// <summary>
        /// Asynchronously adds a new ward to the database.
        /// </summary>
        /// <param name="wardViewModel">The view model containing the ward details to add.</param>
        /// <returns>A <see cref="ValidationResponse"/> indicating success or containing an error message if the operation fails.</returns>
        /// <exception cref="Exception">Thrown if an unexpected error occurs during the operation.</exception>
        public async Task<ValidationResponse> AddWardAsync(WardViewModel wardViewModel)
        {
            if (wardViewModel == null)
            {
                return new ValidationResponse("Input data is null");
            }

            var exists = await _context.Ward.DoesEntityExistAsync<Ward>(w => w.Description == wardViewModel.Description && w.MunicipalityId == wardViewModel.MunicipalityId);

            if (exists)
            {
                return new ValidationResponse("Ward already exists in the selected municpality");
            }

            try
            {
                var getWard = new Ward()
                {
                    Id = Guid.NewGuid(),
                    Description = wardViewModel.Description,
                    Number = wardViewModel.Number,  
                    MunicipalityId = wardViewModel.MunicipalityId,
                    Municipality = wardViewModel.Municipality,
                    CreatedBy = "System",
                    CreatedOn = DateTime.UtcNow,
                    IsActive = true,
                    ModifiedBy = "System",
                    ModifiedOn = DateTime.UtcNow,
                    Version = "1.0.0"
                };

                var result = await _context.Ward.CreateEntityAsync(getWard);

                if (result == null)
                {
                    return new ValidationResponse("Something went wrong while creating the ward");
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
        /// Asynchronously retrieves wards providers from the database.
        /// </summary>
        /// <returns>An <see cref="IEnumerable{WardViewModel}"/> containing all wards, or an empty collection if none are found.</returns>
        /// <exception cref="Exception">Thrown if an unexpected error occurs during the retrieval process.</exception>
        public async Task<IEnumerable<WardViewModel>> GetAllWardsAsync()
        {
            var list = await _context.Ward.GetAllAsync<Ward>(includes: "Municipality");

            if (list == null || !list.Any())
            {
                return Enumerable.Empty<WardViewModel>();
            }

            return list.Select(w => new WardViewModel
            {
                Description = w.Description,
                Id = w.Id,
                Municipality = w.Municipality,
                MunicipalityId = w.MunicipalityId,
                Number = w.Number,

            });
        }

        /// <summary>
        /// Asynchronously retrieves a ward by its unique identifier.
        /// </summary>
        /// <param name="id">The unique identifier of the ward to retrieve.</param>
        /// <returns>A <see cref="WardViewModel"/> representing the ward, or null if not found.</returns>
        /// <exception cref="Exception">Thrown if an unexpected error occurs during the retrieval process.</exception>
        public async Task<WardViewModel> GetWardByIdAsync(Guid id)
        {
            Guard.AgainstEmptyGuid(id, nameof(id));

            try
            {
                var ward = await _context.Ward.GetEntityAsync<Ward>(w => w.Id == id, includes:"Municipality");

                Guard.AgainstNull(ward, nameof(ward));

                return _mapper.Map<WardViewModel>(ward);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "An error occurred while retrieving the ward");
                throw;
            }
        }

        /// <summary>
        /// Asynchronously retrieves a ward by the municipality unique identifier.
        /// </summary>
        /// <param name="municipalityId">The unique identifier of the municipality.</param>
        /// <returns>A <see cref="WardViewModel"/> representing the ward, or null if not found.</returns>
        /// <exception cref="Exception">Thrown if an unexpected error occurs during the retrieval process.</exception>
        public async Task<IEnumerable<WardViewModel>> GetWardsByMunicipality(Guid municipalityId)
        {
            if(municipalityId == Guid.Empty)
            {
                throw new ArgumentNullException(nameof(municipalityId));
            }

            var list = await _context.Ward.GetAllAsync<Ward>(w => w.MunicipalityId == municipalityId);

            if(list == null || !list.Any())
            {
                return Enumerable.Empty<WardViewModel>();
            }

            return list.Select(w => new WardViewModel
            {
                Description = w.Description,
                Id = w.Id,
                Municipality = w.Municipality,
                MunicipalityId = municipalityId,
                Number = w.Number,
            });
        }

        /// <summary>
        /// Asynchronously retrieves a collection of wards formatted for selection controls,
        /// including their associated municipality names.
        /// </summary>
        /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
        /// <returns>
        /// A task that represents the asynchronous operation. The task result contains a collection of <see cref="SelectViewModel"/> instances.
        /// </returns>
        public async Task<IEnumerable<SelectViewModel>> GetWardsForSelectAsync(CancellationToken cancellationToken = default)
        {
            return await _context.Ward.GetAllByAsync<Ward, SelectViewModel>(includes: "Municipality", selector: w => new SelectViewModel
            {
                Id = w.Id,
                DisplayText = $"{w.Description}"
            });
        }

        /// <summary>
        /// Asynchronously updates an existing ward in the database.
        /// </summary>
        /// <param name="wardViewModel">The view model containing the updated ward details.</param>
        /// <returns>A <see cref="ValidationResponse"/> indicating success or containing an error message if the operation fails.</returns>
        /// <exception cref="Exception">Thrown if an unexpected error occurs during the operation.</exception>
        public async Task<ValidationResponse> UpdateWardAsync(WardViewModel wardViewModel)
        {
            Guard.AgainstNull(wardViewModel, nameof(wardViewModel));
            Guard.AgainstEmptyGuid(wardViewModel.Id, nameof(wardViewModel.Id));

            try
            {
                var existingWard = await _context.Ward.GetAllAsync<Ward>(w => w.Id == wardViewModel.Id);
                Guard.AgainstNull(existingWard, nameof(existingWard));

                _mapper.Map(wardViewModel, existingWard);
                await _context.ServiceProvider.UpdateEntityAsync(existingWard);
                var saveResult = await _context.SaveChangesAsync();

                if (!saveResult.IsError)
                {
                    return new ValidationResponse();
                }
                else
                {
                    string errorMessage = "Failed to update the ward";
                    _logger.LogError(errorMessage);
                    return new ValidationResponse(errorMessage);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "An error occurred while updating the ward");
                return new ValidationResponse("An error occurred while updating the ward");
            }
        }
    }
}
