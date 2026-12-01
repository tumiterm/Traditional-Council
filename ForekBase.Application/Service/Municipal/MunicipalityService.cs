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
using Microsoft.EntityFrameworkCore;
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
        private readonly ICurrentUserContext _currentUser;

        /// <summary>Recorded as the actor when no user is signed in.</summary>
        private const string SystemActor = "System";

        // ITraditionalCouncilService and IVillageService used to be injected here and were
        // never called - two whole service graphs constructed for every request that touched
        // a municipality, and a standing invitation to a circular dependency.
        #endregion

        /// <summary>
        /// Initializes a new instance of the <see cref="MunicipalityService"/> class.
        /// </summary>
        /// <param name="context">The database context.</param>
        /// <param name="logger">The logger instance.</param>
        /// <param name="mapper">The auto mapper instance.</param>
        /// <param name="currentUser">The signed-in user, for the audit columns.</param>
        public MunicipalityService(IUnitOfWork context, ILogger<MunicipalityService> logger, IMapper mapper, ICurrentUserContext currentUser)
        {
            _context = context;
            _logger = logger;
            _mapper = mapper;
            _currentUser = currentUser ?? throw new ArgumentNullException(nameof(currentUser));
        }

        /// <summary>
        /// Asynchronously adds a new municipality to the database.
        /// </summary>
        /// <param name="municipalityViewModel">The view model containing the service municipality details to add.</param>
        /// <returns>A <see cref="ValidationResponse"/> indicating success or containing an error message if the operation fails.</returns>
        /// <exception cref="Exception">Thrown if an unexpected error occurs during the operation.</exception>
        public async Task<ValidationResponse> AddMunicipalityAsync(MunicipalityViewModel municipalityViewModel, CancellationToken cancellationToken = default)
        {
            if (municipalityViewModel == null)
            {
                return new ValidationResponse("Input data is null");
            }

            if (string.IsNullOrWhiteSpace(municipalityViewModel.Name))
            {
                return new ValidationResponse("A municipality name is required.");
            }

            // The national municipal code - FS194, NW383. The registration form never
            // collected it, so every municipality was stored with an empty code and the
            // pickers that label them "({Code}) {Name} Municipality" read "() Name
            // Municipality". It identifies the municipality outside this system, so it is
            // required and unique.
            if (string.IsNullOrWhiteSpace(municipalityViewModel.Code))
            {
                return new ValidationResponse("A municipal code is required.");
            }

            var name = municipalityViewModel.Name.Trim();
            var code = municipalityViewModel.Code.Trim().ToUpperInvariant();

            if (await _context.Municipality.DoesEntityExistAsync<Municipality>(m => m.Name == name, cancellationToken))
            {
                return new ValidationResponse($"A municipality named '{name}' already exists.");
            }

            if (await _context.Municipality.DoesEntityExistAsync<Municipality>(m => m.Code == code, cancellationToken))
            {
                return new ValidationResponse($"Municipal code '{code}' is already in use.");
            }

            try
            {
                var actor = GetActor();
                Guid municipalityId = Guid.NewGuid();

                Municipality municipality = new()
                {
                    Id = municipalityId,
                    Name = name,
                    Code = code,
                    Category = municipalityViewModel.Category,
                    DistrictName = municipalityViewModel.DistrictName,
                    Province = municipalityViewModel.Province,
                    Region = municipalityViewModel.Region,
                    AreaSquareMeter = municipalityViewModel.AreaSquareMeter,
                    Description = municipalityViewModel.Description,
                    Mayor = municipalityViewModel.Mayor,
                    Logo = municipalityViewModel.Logo,

                    // NumberOfWards is no longer stored: it counts the ward rows. It used to
                    // be a column the form set by hand, beside the wards themselves.
                    Address = new()
                    {
                        AddressType = Domain.Entities.Enums.eAddressType.Residential,
                        StreetLine = municipalityViewModel.StreetLine,
                        PostalCode = municipalityViewModel.PostalCode,
                        Province = municipalityViewModel.Province,
                        city = municipalityViewModel.city,
                        CreatedBy = actor,
                        CreatedOn = DateTime.UtcNow,
                        ModifiedBy = actor,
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
                        CreatedBy = actor,
                        CreatedOn = DateTime.UtcNow,
                        Id = Guid.NewGuid(),
                        IsActive = true,
                        ModifiedBy = actor,
                        ModifiedOn = DateTime.UtcNow,
                        Version = "1.0.0",
                    },
                    CreatedOn = DateTime.UtcNow,
                    CreatedBy = actor,
                    ModifiedBy = actor,
                    ModifiedOn = DateTime.UtcNow,
                    Version = "1.0.0",
                    IsActive = true,
                };

                var results = await _context.Municipality.CreateEntityAsync(municipality, cancellationToken: cancellationToken);

                if (results == null)
                {
                    return new ValidationResponse("Something went wrong while creating the Municipality"); //overload == failure;
                }

                await _context.SaveChangesAsync(cancellationToken);

                _logger.LogInformation("Municipality {Code} ({Name}) added by {Actor}.", code, name, actor);

                return new ValidationResponse(); //no overload == success;
            }
            catch (DbUpdateException ex)
            {
                _logger.LogWarning(ex, "Municipality {Code} was refused by the database.", code);
                return new ValidationResponse(
                    "That municipality could not be saved - its name or code is already in use.");
            }
            catch (Exception ex)
            {
                // Was `throw new Exception(ex.Message)`: the type and stack were discarded and
                // the exception escaped the service, so the controller's error handling never
                // ran and the request 500'd instead of showing a message.
                _logger.LogError(ex, "Failed to add municipality {Code}.", code);
                return new ValidationResponse("An unexpected error occurred while adding the municipality.");
            }
        }

        /// <summary>
        /// Asynchronously retrieves all municipalities from the database.
        /// </summary>
        /// <returns>An <see cref="IEnumerable{MunicipalityViewModel}"/> containing all municipalities, or an empty collection if none are found.</returns>
        /// <exception cref="Exception">Thrown if an unexpected error occurs during the retrieval process.</exception>
        /// <remarks>
        /// The projection reads <c>ContactDetails</c>, <c>Address</c>, <c>Wards</c> and
        /// <c>Councillors</c>, and nothing was included, so every one of them came back null
        /// or empty on every municipality in the list.
        /// </remarks>
        public async Task<IEnumerable<MunicipalityViewModel>> GetAllMunicipalities(bool includeInactive = false, CancellationToken cancellationToken = default)
        {
            var municipalities = await _context.Municipality.GetAllAsync<Municipality>(
                filter: includeInactive ? null : m => m.IsActive,
                sort: q => q.OrderBy(m => m.Name),
                includes: "Address,ContactDetails,Wards,Councillors",
                cancellationToken: cancellationToken);

            if (municipalities == null || !municipalities.Any())
            {
                return Enumerable.Empty<MunicipalityViewModel>();
            }

            return municipalities.Select(ToViewModel).ToList();
        }

        /// <summary>
        /// Asynchronously retrieves a collection of municipalities formatted for selection controls,
        /// </summary>
        /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
        /// <returns>
        /// A task that represents the asynchronous operation. The task result contains a collection of <see cref="SelectViewModel"/> instances.
        /// </returns>
        /// <remarks>
        /// The token was accepted and never passed on, so cancelling the request left the
        /// query running. Inactive municipalities were offered too.
        /// </remarks>
        public async Task<IEnumerable<SelectViewModel>> GetMunicipalitiesForSelectAsync(CancellationToken cancellationToken = default)
        {
            return await _context.Municipality.GetAllByAsync<Municipality, SelectViewModel>(
                filter: m => m.IsActive,
                sort: q => q.OrderBy(m => m.Name),
                cancellationToken: cancellationToken,
                selector: m => new SelectViewModel
                {
                    Id = m.Id,
                    DisplayText = $"({m.Code}) {m.Name} Municipality",
                });
        }

        /// <summary>
        /// Asynchronously retrieves a municiplaity by its unique identifier.
        /// </summary>
        /// <param name="id">The unique identifier of the municiplaity to retrieve.</param>
        /// <returns>A <see cref="MunicipalityViewModel"/> representing the municiplaity, or null if not found.</returns>
        /// <exception cref="Exception">Thrown if an unexpected error occurs during the retrieval process.</exception>
        /// <remarks>
        /// Returns null when there is no such municipality. It used to throw a bare
        /// <c>Exception("Error: municipality not found")</c>, so asking for one that is not
        /// there produced a 500 rather than a not-found, and the related records were not
        /// included so the wards, address and contact details were always missing.
        /// </remarks>
        public async Task<MunicipalityViewModel> GetMunicipalityByIdAsync(Guid id, CancellationToken cancellationToken = default)
        {
            if (id == Guid.Empty)
            {
                return null;
            }

            var municipality = await _context.Municipality.GetEntityAsync<Municipality>(
                m => m.Id == id,
                includes: "Address,ContactDetails,Wards,Councillors",
                cancellationToken: cancellationToken);

            return municipality == null ? null : ToViewModel(municipality);
        }

        public async Task<MunicipalityViewModel> GetMunicipalityByVillage(Guid villageId, CancellationToken cancellationToken = default)
        {
            // Returns null rather than throwing: this feeds the municipality dropdown on the
            // plot and cultural-event screens, which call it whenever the village select
            // changes, including when it is cleared.
            if (villageId == Guid.Empty)
            {
                return null;
            }

            try
            {
                var villages = await _context.Village.GetAllAsync<Village>(
                    v => v.Id == villageId,
                    includes: "TraditionalCouncil.Municipality",
                    cancellationToken: cancellationToken);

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

        #region Private Helpers

        /// <summary>
        /// Projects a municipality onto its view model, in one place.
        /// </summary>
        /// <param name="municipality">The municipality to project.</param>
        /// <remarks>
        /// The list and the by-id lookup each had their own hand-written copy of this, and
        /// they did not agree - the list carried Councillors, the lookup did not.
        /// </remarks>
        private static MunicipalityViewModel ToViewModel(Municipality municipality) => new()
        {
            Id = municipality.Id,
            Name = municipality.Name,
            Code = municipality.Code,
            Category = municipality.Category,
            Description = municipality.Description,
            DistrictName = municipality.DistrictName,
            Region = municipality.Region,
            Province = municipality.Province,
            Mayor = municipality.Mayor,
            AreaSquareMeter = municipality.AreaSquareMeter,
            NumberOfWards = municipality.NumberOfWards,
            Logo = municipality.Logo,
            Address = municipality.Address,
            ContactDetails = municipality.ContactDetails,
            Wards = municipality.Wards,
            Councillors = municipality.Councillors,
            IsActive = municipality.IsActive,
            StreetLine = municipality.Address?.StreetLine,
            PostalCode = municipality.Address?.PostalCode ?? 0,
            city = municipality.Address?.city,
            Email = municipality.ContactDetails?.Email,
            PhoneNumber = municipality.ContactDetails?.PhoneNumber,
            Website = municipality.ContactDetails?.Website,
            SocialMediaHandle = municipality.ContactDetails?.SocialMediaHandle,
        };

        /// <summary>Returns the acting user for the audit columns, or the system actor.</summary>
        private string GetActor()
        {
            var name = _currentUser.Principal?.Identity?.Name;
            return string.IsNullOrWhiteSpace(name) ? SystemActor : name;
        }

        #endregion
    }
}
    

