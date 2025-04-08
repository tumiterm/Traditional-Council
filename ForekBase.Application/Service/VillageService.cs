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
using ForekBase.Domain.Entities.ViewModels.Village;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
#endregion

namespace ForekBase.Application.Service
{
    /// <summary>
    /// Provides implementation for village-related operations.
    /// </summary>
    public class VillageService : IVillage
    {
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
            var village = _mapper.Map<Village>(createVillageViewModel);

            var result = await _context.Village.CreateEntityAsync(village);

            if(result != null)
            {
                return new ValidationResponse("Error: something wrong occured");
            }

            return new ValidationResponse();
        }

        /// <summary>
        /// Deletes a village by its unique identifier.
        /// </summary>
        /// <param name="id">The unique identifier of the village to delete.</param>
        /// <returns>A task that represents the asynchronous operation. The task result contains a <see cref="ValidationResponse"/> indicating the result of the deletion.</returns>
        public async Task<ValidationResponse> DeleteVillageAsync(Guid id)
        {
            var village = await _context.Village.GetEntityAsync<Village>(filter: v => v.Id == id);

            if(village != null)
            {
                throw new Exception("Village not found");
            }

            await _context.Village.DeleteEntityAsync(village);

            return new ValidationResponse();
        }

        /// <summary>
        /// Retrieves all villages.
        /// </summary>
        /// <returns>A task that represents the asynchronous operation. The task result contains a collection of <see cref="VillageViewModel"/> instances.</returns>
        public async Task<IEnumerable<VillageViewModel>> GetAllVillagesAsync()
        {
            var villages = await _context.Village.GetAllAsync<Village>();
            return _mapper.Map<IEnumerable<VillageViewModel>>(villages);
        }

        /// <summary>
        /// Retrieves a specific village by its unique identifier.
        /// </summary>
        /// <param name="id">The unique identifier of the village.</param>
        /// <returns>A task that represents the asynchronous operation. The task result contains the <see cref="VillageViewModel"/> of the specified village.</returns>
        public async Task<VillageViewModel> GetVillageAsync(Guid id)
        {
            var village = await _context.Village.GetEntityAsync<Village>(filter: v => v.Id == id);

            if (village != null)
            {
                throw new Exception("Village nor found!");
            }

           return _mapper.Map<VillageViewModel>(village); 
        }

        /// <summary>
        /// Updates an existing village.
        /// </summary>
        /// <param name="id">The unique identifier of the village to update.</param>
        /// <param name="updateVillageViewModel">The updated data for the village.</param>
        /// <returns>A task that represents the asynchronous operation. The task result contains a <see cref="ValidationResponse"/> indicating the result of the update.</returns>
        public async Task<ValidationResponse> UpdateVillageAsync(Guid id, UpdateVillageViewModel updateVillageViewModel)
        {
            var village = await _context.Village.GetEntityAsync<Village>(filter: v => v.Id == id);

            if (village != null)
            {
                throw new Exception("Village nor found!");
            }

            _mapper.Map(updateVillageViewModel,village);
            await _context.Village.Update(village);

            return new ValidationResponse();
        }
    }
}
