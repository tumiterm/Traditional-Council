// <copyright file="TraditionalCouncilOfficeService.cs" company="Forek ICT Services">
//     Copyright © Forek ICT Services.
// </copyright>
// Created By:      Itumeleng Oliphant - (on DESKTOP-72504AI)
// Created Date:    21/04/2025 09:27 AM
// Purpose:         Defines the TraditionalCouncilOfficeService service


#region Usings
using AutoMapper;
using ForekBase.Application.Common.Interfaces;
using ForekBase.Domain.Entities;
using ForekBase.Domain.Entities.Common;
using ForekBase.Domain.Entities.ViewModels.Council;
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
    /// Provides implementation for Traditional Council Office - related operations.
    /// </summary>
    public class TraditionalCouncilOfficeService : ITraditionalCouncilOfficeService
    {
        /// <summary>
        /// The unit of work used for accessing repositories and committing changes.
        /// </summary>
        private readonly IUnitOfWork _context;

        /// <summary>
        /// Logger instance for logging service operations and errors.
        /// </summary
        private readonly ILogger<TraditionalCouncilOfficeService> _logger;

        /// <summary>
        /// Auto-Mapper instance for for mapping.
        /// </summary
        private readonly IMapper _mapper;

        /// <summary>
        /// Initializes a new instance of the <see cref="TraditionalCouncilOfficeService"/> class.
        /// </summary>
        /// <param name="context">The unit of work for data access and persistence.</param>
        /// <param name="logger">The logger used for logging operations.</param>
        public TraditionalCouncilOfficeService(IUnitOfWork context, ILogger<TraditionalCouncilOfficeService> logger, IMapper mapper)
        {
            _context = context;
            _logger = logger;
            _mapper = mapper ?? throw new ArgumentNullException(nameof(mapper));
        }

        public async Task<ValidationResponse> CreateOffice(TraditionalCouncilOfficeViewModel model)
        {
            if (model == null)
            {
                return new ValidationResponse("Input data is null");
            }

            var exists = await _context.Office.DoesEntityExistAsync<TraditionalCouncilOffice>(c => c.Id == model.Id);

            if (exists)
            {
                return new ValidationResponse("TraditionalCouncilOffice with this name already exists");
            }

            try
            {
                //var offices = _mapper.Map<TraditionalCouncilOffice>(model);

                TraditionalCouncilOffice offices = new()
                {
                    Id = model.Id,
                    Name = model.Name,
                    Address = new Address
                    {
                        StreetLine = model.StreetLine,
                        AddressType = Domain.Entities.Enums.eAddressType.Postal,
                        city = "",
                        Id = Guid.NewGuid(),
                        IsActive = true,
                        Province = model.Province,
                        PostalCode = model.PostalCode,
                        CreatedBy = "System",
                        CreatedOn = DateTime.UtcNow,
                        ModifiedBy = "System",
                        ModifiedOn = DateTime.UtcNow,
                        Version = "1.0.0"

                    },
                    ContactDetails = new()
                    {
                        SecondaryCellphoneNumber = model.SecondaryCellphoneNumber,
                        Email = model.Email,
                        Id = Guid.NewGuid(),
                        PrimaryCellphoneNumber = model.PrimaryCellphoneNumber,
                    },
                    TraditionalCouncilId = model.Id,
                    CreatedBy = "System",
                    CreatedOn = DateTime.UtcNow,
                    IsActive = true,
                    ModifiedBy= "System",
                    ModifiedOn= DateTime.UtcNow,
                    Version = "1.0.0" 
   
                };

                var result = await _context.Office.CreateEntityAsync(offices);

                if (result == null)
                {
                    return new ValidationResponse("Something went wrong while creating the Traditional Office");
                }
                var finalResults = await _context.SaveChangesAsync();

                return new ValidationResponse();

            }
            catch (Exception ex)
            {
                throw new Exception(ex.Message);
            }

        }

        public Task<ValidationResponse> DeleteOffice(Guid id)
        {
            throw new NotImplementedException();
        }

        public async Task<TraditionalCouncilOfficeViewModel> GetOffice(Guid id)
        {
            _logger.LogInformation("Retrieving Office with ID: {OfficeId}", id);

            try
            {
                var office = await _context.Office.GetEntityAsync<TraditionalCouncilOffice>(tco => tco.Id == id);

                if (office == null)
                {
                    _logger.LogWarning("Office with ID: {OfficeId} was not found.", id);
                    return null;
                }

                var viewModel = _mapper.Map<TraditionalCouncilOfficeViewModel>(office);

                _logger.LogInformation("Successfully retrieved office with ID: {VillageId}", id);

                return viewModel;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "An error occurred while retrieving office with ID: {OfficeId}", id);
                throw;
            }
        }

        public async Task<IEnumerable<TraditionalCouncilOfficeViewModel>> GetOffices()
        {
            _logger.LogInformation("Retrieving all offices from database...");

            try
            {
                var offices = await _context.Office.GetAllAsync<TraditionalCouncilOffice>();

                if (offices == null || !offices.Any())
                {
                    _logger.LogWarning("No villages were found in the database.");
                    return Enumerable.Empty<TraditionalCouncilOfficeViewModel>();
                }

                var mappedOffices = _mapper.Map<IEnumerable<TraditionalCouncilOfficeViewModel>>(offices);

                _logger.LogInformation("{Count} offices successfully retrieved.", mappedOffices.Count());

                return mappedOffices;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "An error occurred while retrieving offices.");
                throw;
            }
        }

        public Task<ValidationResponse> UpdateOffice(TraditionalCouncilOfficeViewModel model)
        {
            throw new NotImplementedException();
        }
    } 
}
