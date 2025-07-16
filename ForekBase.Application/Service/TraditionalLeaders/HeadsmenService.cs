// <copyright file="HeadsmenService.cs" company="Forek ICT Services">
//     Copyright © Forek ICT Services.
// </copyright>
// Created By:      Itumeleng Oliphant - (on DESKTOP-72504AI)
// Created Date:    30/May/2025 03:50 PM
// Purpose:         Defines the Headsmen Service

#region Usings
using AutoMapper;
using ForekBase.Application.Common.Interfaces;
using ForekBase.Domain.Entities;
using ForekBase.Domain.Entities.Common;
using ForekBase.Domain.Entities.ViewModels;
using ForekBase.Domain.Entities.ViewModels.TraditionalLeaders;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
#endregion

namespace ForekBase.Application.Service.TraditionalLeaders
{
    public class HeadsmenService : IHeadsmenService
    {
        #region Fields

        /// <summary>
        /// The unit of work used for accessing repositories and committing changes.
        /// </summary>
        private readonly IUnitOfWork _context;

        /// <summary>
        /// Logger instance for logging service operations and errors.
        /// </summary
        private readonly ILogger<HeadsmenService> _logger;

        /// <summary>
        /// Auto-Mapper instance for for mapping.
        /// </summary
        private readonly IMapper _mapper;
        #endregion

        /// <summary>
        /// Initializes a new instance of the <see cref="HeadsmenService"/> class.
        /// </summary>
        /// <param name="context">The unit of work for data access and persistence.</param>
        /// <param name="logger">The logger used for logging operations.</param>
        public HeadsmenService(IUnitOfWork context, ILogger<HeadsmenService> logger, IMapper mapper)
        {
            _context = context;
            _logger = logger;
            _mapper = mapper ?? throw new ArgumentNullException(nameof(mapper));
        }

        /// <summary>
        /// Adds a new headsman to the database if one with the same full name and last name does not already exist.
        /// </summary>
        /// <param name="headsmenViewModel">The view model containing headsman details to be added.</param>
        /// <returns>
        /// A <see cref="ValidationResponse"/> indicating the result of the operation.
        /// Returns an error message if the input is null, the headsman already exists,
        /// or if an error occurs during creation.
        /// </returns>
        /// <exception cref="Exception">Thrown when an unexpected error occurs during the operation.</exception>
        public async Task<ValidationResponse> AddHeadsmenAsync(HeadsmenViewModel headsmenViewModel)
        {
            if (headsmenViewModel == null)
            {
                return new ValidationResponse("Input data is null");
            }

            var exists = await _context.Headsmen.DoesEntityExistAsync<Headsman>(v => v.FullName == headsmenViewModel.FullName && v.LastName == headsmenViewModel.LastName);

            if (exists)
            {
                return new ValidationResponse("Headsmen with this name already exists");
            }

            try
            {
                var headsman = new Headsman()
                {
                    Id = Guid.NewGuid(),
                    AppointmentStatus = headsmenViewModel.AppointmentStatus,
                    AppointedDate = headsmenViewModel.AppointedDate,
                    ChiefId = headsmenViewModel.ChiefId,
                    Chief = headsmenViewModel.Chief,
                    FullName = headsmenViewModel.FullName,  
                    LastName = headsmenViewModel.LastName,  
                    Title = headsmenViewModel.Title,    
                    Villages = headsmenViewModel.Villages,
                    CreatedBy = "System", 
                    CreatedOn = DateTime.UtcNow,
                    IsActive = true,
                    ModifiedBy = "System",
                    ModifiedOn = DateTime.UtcNow,
                    Version = "1.0.0",
                    
                };

                var result = await _context.Headsmen.CreateEntityAsync(headsman);

                if (result == null)
                {
                    return new ValidationResponse("Something went wrong while creating the headsman");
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
        /// Retrieves a list of all headsmen from the database, including their associated chief information.
        /// </summary>
        /// <returns>
        /// A task that represents the asynchronous operation. 
        /// The task result contains a collection of <see cref="HeadsmenViewModel"/> representing the headsmen data.
        /// </returns>
        public async Task<IEnumerable<HeadsmenViewModel>> GetHeadsmenAsync()
        {
            var headsmen = await _context.Headsmen.GetAllAsync<Headsman>(includes:"Chief");

            var list = headsmen.Select(hm => new HeadsmenViewModel
            {
                Id = hm.Id,
                FullName = hm.FullName,
                LastName = hm.LastName,
                AppointmentStatus = hm.AppointmentStatus,
                Chief = hm.Chief,
                ChiefId = hm.ChiefId,
                Title = hm.Title,
                Villages = hm.Villages,
                AppointedDate = DateTime.Now, 
            });

            return list;
        }

        /// <summary>
        /// Retrieves a specific headsman by their unique identifier, including associated chief information.
        /// </summary>
        /// <param name="id">The unique identifier of the headsman.</param>
        /// <returns>
        /// A task that represents the asynchronous operation. 
        /// The task result contains a <see cref="HeadsmenViewModel"/> representing the headsman data.
        /// </returns>
        /// <exception cref="ArgumentNullException">Thrown when the provided <paramref name="id"/> is empty.</exception>
        public async Task<HeadsmenViewModel> GetHeadsmenByIdAsync(Guid id)
        {
            if(id == Guid.Empty)
            {
                throw new ArgumentNullException(nameof(id));    
            }

            var headsman = await _context.Headsmen.GetEntityAsync<Headsman>(hm => hm.Id == id, includes: "Chief");

            var getHeadsmen = _mapper.Map<HeadsmenViewModel>(headsman);

            return getHeadsmen;
        }

        /// <summary>
        /// Asynchronously retrieves a collection of headsmen formatted for selection controls,
        /// </summary>
        /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
        /// <returns>
        /// A task that represents the asynchronous operation. The task result contains a collection of <see cref="SelectViewModel"/> instances.
        /// </returns>
        public async Task<IEnumerable<SelectViewModel>> GetHeadsmanForSelectAsync(CancellationToken cancellationToken = default)
        {
            return await _context.Ward.GetAllByAsync<Headsman, SelectViewModel>(includes: "Chief,Villages", selector: hm => new SelectViewModel
            {
                Id = hm.Id,
                DisplayText = $"{hm.Title} - {hm.FullName} {hm.LastName}"
            });
        }
        public Task<ValidationResponse> UpdateHeadsmen(HeadsmenViewModel headsmenViewModel)
        {
            throw new NotImplementedException();
        }
    }
}
