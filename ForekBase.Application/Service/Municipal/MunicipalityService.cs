// <copyright file="MunicipalityService.cs" company="Forek ICT Services">
//     Copyright © Forek ICT Services.
// </copyright>
// Created By:      Itumeleng Oliphant - (on DESKTOP-72504AI)
// Created Date:    28/05/2025 17:10 PM
// Purpose:         Defines the MunicipalityService implementation

#region Usings
using AutoMapper;
using ForekBase.Application.Common.GuardClauses;
using ForekBase.Application.Common.Interfaces;
using ForekBase.Application.Service.Fam;
using ForekBase.Application.Service.TradCouncil;
using ForekBase.Domain.Entities;
using ForekBase.Domain.Entities.Common;
using ForekBase.Domain.Entities.ViewModels;
using ForekBase.Domain.Entities.ViewModels.Family;
using ForekBase.Domain.Entities.ViewModels.Municipal;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
#endregion

namespace ForekBase.Application.Service.Municipal
{
    /// <summary>
    /// Service responsible for managing municiplaity operations.
    /// </summary>
    public class MunicipalityService : IMunicipalityService
    {
        #region Private Fields
        private readonly IUnitOfWork _context;
        private readonly ILogger<MunicipalityService> _logger;
        private readonly IMapper _mapper;
        private readonly ITraditionalCouncilService _traditionalCouncilService;
        private readonly IVillageService _villageService;
        #endregion

        /// <summary>
        /// Initializes a new instance of the <see cref="MunicipalityService"/> class.
        /// </summary>
        /// <param name="context">The database context.</param>
        /// <param name="logger">The logger instance.</param>
        /// <param name="mapper">The auto mapper instance.</param>
        public MunicipalityService(IUnitOfWork context, ILogger<MunicipalityService> logger, IMapper mapper, ITraditionalCouncilService traditionalCouncilService, IVillageService villageService)
        {
            _context = context;
            _logger = logger;
            _mapper = mapper;
            _traditionalCouncilService = traditionalCouncilService;
            _villageService = villageService;
        }

        /// <summary>
        /// Asynchronously adds a new municipality to the database.
        /// </summary>
        /// <param name="municipalityViewModel">The view model containing the service municipality details to add.</param>
        /// <returns>A <see cref="ValidationResponse"/> indicating success or containing an error message if the operation fails.</returns>
        /// <exception cref="Exception">Thrown if an unexpected error occurs during the operation.</exception>
        public async Task<ValidationResponse> AddMunicipalityAsync(MunicipalityViewModel municipalityViewModel)
        {
            if (municipalityViewModel == null)
            {
                return new ValidationResponse("Input data is null");
            }

            var exists = await _context.Municipality.DoesEntityExistAsync<Municipality>(f => f.Name == municipalityViewModel.Name);

            if (exists)
            {
                return new ValidationResponse("Municipality with this name already exists");
            }

            try
            {
                Guid municipalityId = Guid.NewGuid();

                Municipality municipality = new()
                {
                    Id = municipalityId,
                    Name = municipalityViewModel.Name,
                    Code = municipalityViewModel.Code,
                    Category = municipalityViewModel.Category,
                    DistrictName = municipalityViewModel.DistrictName,
                    Province = municipalityViewModel.Province,
                    Region = municipalityViewModel.Region,
                    AreaSquareMeter = municipalityViewModel.AreaSquareMeter,
                    Description = municipalityViewModel.Description,
                    Mayor = municipalityViewModel.Mayor,
                    Logo = municipalityViewModel.Logo,
                    NumberOfWards = municipalityViewModel.NumberOfWards,
                    Address = new()
                    {
                        AddressType = Domain.Entities.Enums.eAddressType.Residential,
                        StreetLine = municipalityViewModel.StreetLine,
                        PostalCode = municipalityViewModel.PostalCode,
                        Province = municipalityViewModel.Province,
                        city = municipalityViewModel.city,
                        CreatedBy = "System",
                        CreatedOn = DateTime.UtcNow,
                        ModifiedBy = "System",
                        ModifiedOn = DateTime.UtcNow,
                        IsActive = true,
                        Version = "1.0.0",
                        Id = Guid.NewGuid(),
                    },
                    ContactDetails = new()
                    {
                        SocialMediaHandle = municipalityViewModel.SocialMediaHandle,
                        Email = municipalityViewModel.Email,
                        PhoneNumber = municipalityViewModel.PhoneNumber,
                        Website = municipalityViewModel.Website,
                        CreatedBy = "System",
                        CreatedOn = DateTime.UtcNow,
                        Id = Guid.NewGuid(),
                        IsActive = true,
                        ModifiedBy = "System",
                        ModifiedOn = DateTime.UtcNow,
                        Version = "1.0.0",
                    },
                    CreatedOn = DateTime.UtcNow,
                    CreatedBy = "System",
                    ModifiedBy = "System",
                    ModifiedOn = DateTime.UtcNow,
                    Version = "1.0.0",
                    IsActive = true,
                };

                var results = await _context.Municipality.CreateEntityAsync(municipality);

                if (results == null)
                {
                    return new ValidationResponse("Something went wrong while creating the Municipality"); //overload == failure;
                }
                var finalResults = await _context.SaveChangesAsync();

                return new ValidationResponse(); //no overload == success;

            }
            catch (Exception ex)
            {
                throw new Exception(ex.Message);

            }
        }

        /// <summary>
        /// Asynchronously retrieves all municipalities from the database.
        /// </summary>
        /// <returns>An <see cref="IEnumerable{MunicipalityViewModel}"/> containing all municipalities, or an empty collection if none are found.</returns>
        /// <exception cref="Exception">Thrown if an unexpected error occurs during the retrieval process.</exception>
        public async Task<IEnumerable<MunicipalityViewModel>> GetAllMunicipalities()
        {
            var munipalities = await _context.Municipality.GetAllAsync<Municipality>();

            if (munipalities == null || !munipalities.Any())
            {
                return Enumerable.Empty<MunicipalityViewModel>();
            }

            var municipalitylist = munipalities.Select(m => new MunicipalityViewModel
            {
                Id = m.Id,
                Name = m.Name,
                Description = m.Description,
                AreaSquareMeter = m.AreaSquareMeter,
                Category = m.Category,
                DistrictName = m.DistrictName,
                Code = m.Code,
                Logo = m.Logo,
                Mayor = m.Mayor,
                NumberOfWards = m.NumberOfWards,
                Province = m.Province,
                Region = m.Region,
                ContactDetails = m.ContactDetails,
                Councillors = m.Councillors,
                Wards = m.Wards,
                Address = m.Address,

            });

            return municipalitylist;
        }

        /// <summary>
        /// Asynchronously retrieves a collection of municipalities formatted for selection controls,
        /// </summary>
        /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
        /// <returns>
        /// A task that represents the asynchronous operation. The task result contains a collection of <see cref="SelectViewModel"/> instances.
        /// </returns>
        public async Task<IEnumerable<SelectViewModel>> GetMunicipalitiesForSelectAsync(CancellationToken cancellationToken = default)
        {
            return await _context.Municipality.GetAllByAsync<Municipality, SelectViewModel>(selector: m => new SelectViewModel
            {
                Id = m.Id,
                DisplayText = $"({m.Code}) {m.Name} Municipality"
            });
        }

        /// <summary>
        /// Asynchronously retrieves a municiplaity by its unique identifier.
        /// </summary>
        /// <param name="id">The unique identifier of the municiplaity to retrieve.</param>
        /// <returns>A <see cref="MunicipalityViewModel"/> representing the municiplaity, or null if not found.</returns>
        /// <exception cref="Exception">Thrown if an unexpected error occurs during the retrieval process.</exception>
        public async Task<MunicipalityViewModel> GetMunicipalityByIdAsync(Guid id)
        {
            Guard.AgainstEmptyGuid(id, nameof(id));

            var municipality = await _context.Municipality.GetEntityAsync<Municipality>(m => m.Id == id);

            if (municipality == null)
            {
                throw new Exception("Error: municipality not found");
            }

            return new MunicipalityViewModel
            {
                Description = municipality.Description,
                DistrictName = municipality.DistrictName,
                ContactDetails = municipality.ContactDetails,
                Address = municipality.Address,
                AreaSquareMeter = municipality.AreaSquareMeter,
                Name = municipality.Name,
                Category = municipality.Category,
                Code = municipality.Code,
                Id = municipality.Id,
                Mayor = municipality.Mayor,
                NumberOfWards = municipality.NumberOfWards,
                Province = municipality.Province,
                Region = municipality.Region,
                Wards = municipality.Wards,
                Logo = municipality.Logo,

            };
        }

        public async Task<MunicipalityViewModel> GetMunicipalityByVillage(Guid villageId)
        {
            Guard.AgainstEmptyGuid(villageId, nameof(villageId));
            try
            {
                var villages = await _context.Village.GetAllAsync<Village>(v => v.Id == villageId,includes: "TraditionalCouncil.Municipality");
                var village = villages.FirstOrDefault();

                if (village?.TraditionalCouncil?.Municipality == null)
                {
                    _logger.LogWarning("Municipality not found for Village: {villageId}", villageId);
                    return null;
                }

                return new MunicipalityViewModel
                {
                    Id = village.TraditionalCouncil.Municipality.Id,
                    Name = village.TraditionalCouncil.Municipality.Name
                };

            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "An error occurred while retrieving village with Municipality: {villageId}", villageId);
                throw;
            }
        }
    }
}
    

