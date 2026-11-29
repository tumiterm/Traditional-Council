// <copyright file="HeadsmenService.cs" company="Forek ICT Services">
//     Copyright © Forek ICT Services.
// </copyright>
// Created By:      Itumeleng Oliphant - (on DESKTOP-72504AI)
// Created Date:    30/May/2025 03:50 PM
// Purpose:         Defines the Headsmen Service

#region Usings
using AutoMapper;
using ForekBase.Domain.Entities.Enums;
using ForekBase.Application.Common.Utility;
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
        private readonly ICurrentUserContext _currentUser;

        /// <summary>Audit actor used when no user is attached to the request.</summary>
        private const string SystemActor = "System";
        #endregion

        /// <summary>
        /// Initializes a new instance of the <see cref="HeadsmenService"/> class.
        /// </summary>
        /// <param name="context">The unit of work for data access and persistence.</param>
        /// <param name="logger">The logger used for logging operations.</param>
        public HeadsmenService(
            IUnitOfWork context,
            ILogger<HeadsmenService> logger,
            IMapper mapper,
            ICurrentUserContext currentUser)
        {
            _context = context ?? throw new ArgumentNullException(nameof(context));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
            _mapper = mapper ?? throw new ArgumentNullException(nameof(mapper));
            _currentUser = currentUser ?? throw new ArgumentNullException(nameof(currentUser));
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

            // Shares the rules with every other person record; nothing validated a headman
            // before, so a blank name or an invented ID number was accepted.
            PersonValidation.Normalize(headsmenViewModel);
            var validation = PersonValidation.Validate(headsmenViewModel, requireIdNumber: false);

            if (validation.IsError)
            {
                _logger.LogInformation("Rejected headman: {Reason}", validation.ErrorDescription);
                return validation;
            }

            if (headsmenViewModel.ChiefId == Guid.Empty)
            {
                return new ValidationResponse("A senior traditional leader must be selected.");
            }

            if (headsmenViewModel.AppointedDate == default)
            {
                return new ValidationResponse("An appointment date is required.");
            }

            if (headsmenViewModel.AppointedDate.Date > DateTime.UtcNow.Date)
            {
                return new ValidationResponse("The appointment date cannot be in the future.");
            }

            // Identity first where one was supplied. The only check used to be on
            // FullName + LastName, so two different people who happen to share a name could
            // never both be headmen, while the same person could be added twice under a
            // slightly different spelling.
            if (!string.IsNullOrWhiteSpace(headsmenViewModel.IDNumber))
            {
                var idNumber = headsmenViewModel.IDNumber;
                var idTaken = await _context.Headsmen.DoesEntityExistAsync<Headsman>(h => h.IDNumber == idNumber);

                if (idTaken)
                {
                    return new ValidationResponse($"A headman with ID number '{idNumber}' already exists.");
                }
            }

            try
            {
                var actor = GetActor();
                var timestamp = DateTime.UtcNow;

                var headsman = new Headsman
                {
                    Id = Guid.NewGuid(),
                    Title = headsmenViewModel.Title,
                    FullName = headsmenViewModel.FullName,
                    LastName = headsmenViewModel.LastName,
                    IDNumber = headsmenViewModel.IDNumber,
                    AppointedDate = headsmenViewModel.AppointedDate,
                    AppointmentStatus = headsmenViewModel.AppointmentStatus,

                    // Only the foreign key. Assigning the view model's Chief and Villages
                    // entities attached detached graphs to the context, so saving a headman
                    // could try to re-insert the chief and rewrite villages from stale
                    // copies. Villages are linked from the village side, via Village.HeadsmenId.
                    ChiefId = headsmenViewModel.ChiefId,

                    CreatedBy = actor,
                    CreatedOn = timestamp,
                    ModifiedBy = actor,
                    ModifiedOn = timestamp,
                    IsActive = true,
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
                // Rethrowing new Exception(ex.Message) discarded the exception type and the
                // whole stack trace.
                _logger.LogError(ex, "Failed to add a headman.");
                return new ValidationResponse("An unexpected error occurred while adding the headman.");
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
            try
            {
                var headsmen = await _context.Headsmen.GetAllAsync<Headsman>(
                    sort: q => q.OrderBy(h => h.LastName).ThenBy(h => h.FullName),
                    includes: "Chief,Jurisdictions,Jurisdictions.Village,Jurisdictions.VillageSection");

                if (headsmen == null || headsmen.Count == 0)
                {
                    return Enumerable.Empty<HeadsmenViewModel>();
                }

                return headsmen.Select(hm => new HeadsmenViewModel
                {
                    Id = hm.Id,
                    Title = hm.Title,
                    FullName = hm.FullName,
                    LastName = hm.LastName,
                    IDNumber = hm.IDNumber,
                    AppointmentStatus = hm.AppointmentStatus,
                    Chief = hm.Chief,
                    ChiefId = hm.ChiefId,
                    // The areas this headman covers, read off the jurisdiction rows rather
                    // than a Villages collection: a jurisdiction may be a whole village or one
                    // section within it.
                    Jurisdictions = hm.Jurisdictions == null
                        ? new List<string>()
                        : hm.Jurisdictions
                            .Where(j => j.IsActive && j.Village != null)
                            .Select(j => j.VillageSection == null
                                ? j.Village.Name
                                : $"{j.VillageSection.SectionName}, {j.Village.Name}")
                            .OrderBy(s => s)
                            .ToList(),
                    // Was hardcoded to DateTime.Now, so every headman in the list showed
                    // today as their appointment date.
                    AppointedDate = hm.AppointedDate,
                }).ToList();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to retrieve headsmen.");
                return Enumerable.Empty<HeadsmenViewModel>();
            }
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
            try
            {
                // Was routed through _context.Ward -- the ward repository -- and only worked
                // because the generic methods resolve the set from their own type parameter.
                // The includes were pointless alongside a projection, too.
                var headsmen = await _context.Headsmen.GetAllByAsync<Headsman, HeadsmanNameProjection>(
                    filter: hm => hm.IsActive,
                    selector: hm => new HeadsmanNameProjection
                    {
                        Id = hm.Id,
                        Title = hm.Title,
                        FullName = hm.FullName,
                        LastName = hm.LastName,
                    },
                    sort: q => q.OrderBy(hm => hm.LastName).ThenBy(hm => hm.FullName),
                    cancellationToken: cancellationToken);

                if (headsmen == null || headsmen.Count == 0)
                {
                    return Enumerable.Empty<SelectViewModel>();
                }

                // Composed in memory. Interpolating hm.Title inside the projection made it
                // part of the SQL, where the enum is its underlying integer, so dropdowns
                // read "3 - Tumelo Dlamini".
                return headsmen
                    .Select(hm => new SelectViewModel
                    {
                        Id = hm.Id,
                        DisplayText = PersonValidation.ToDisplayName(hm),
                    })
                    .ToList();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to retrieve headsmen for selection.");
                return Enumerable.Empty<SelectViewModel>();
            }
        }

        /// <summary>
        /// Updates an existing headman.
        /// </summary>
        /// <param name="headsmenViewModel">The updated details.</param>
        /// <returns>A <see cref="ValidationResponse"/> describing the outcome.</returns>
        /// <remarks>Previously threw <see cref="NotImplementedException"/>.</remarks>
        public async Task<ValidationResponse> UpdateHeadsmen(HeadsmenViewModel headsmenViewModel)
        {
            if (headsmenViewModel == null || headsmenViewModel.Id == Guid.Empty)
            {
                return new ValidationResponse("A headman must be identified.");
            }

            PersonValidation.Normalize(headsmenViewModel);
            var validation = PersonValidation.Validate(headsmenViewModel, requireIdNumber: false);

            if (validation.IsError)
            {
                return validation;
            }

            try
            {
                var headsman = await _context.Headsmen.GetEntityAsync<Headsman>(
                    hm => hm.Id == headsmenViewModel.Id, asNoTracking: false);

                if (headsman == null)
                {
                    return new ValidationResponse("Headman not found.");
                }

                if (!string.IsNullOrWhiteSpace(headsmenViewModel.IDNumber))
                {
                    var idNumber = headsmenViewModel.IDNumber;
                    var taken = await _context.Headsmen.DoesEntityExistAsync<Headsman>(
                        h => h.IDNumber == idNumber && h.Id != headsman.Id);

                    if (taken)
                    {
                        return new ValidationResponse("Another headman already has that ID number.");
                    }
                }

                var actor = GetActor();

                headsman.Title = headsmenViewModel.Title;
                headsman.FullName = headsmenViewModel.FullName;
                headsman.LastName = headsmenViewModel.LastName;
                headsman.IDNumber = headsmenViewModel.IDNumber;
                headsman.AppointedDate = headsmenViewModel.AppointedDate;
                headsman.AppointmentStatus = headsmenViewModel.AppointmentStatus;
                headsman.ModifiedBy = actor;
                headsman.ModifiedOn = DateTime.UtcNow;

                // Only the foreign key, never the Chief entity carried on the view model.
                if (headsmenViewModel.ChiefId != Guid.Empty)
                {
                    headsman.ChiefId = headsmenViewModel.ChiefId;
                }

                await _context.SaveChangesAsync();

                _logger.LogInformation("Updated headman {HeadsmanId}.", headsman.Id);

                return new ValidationResponse { Message = "Headman updated." };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to update headman {HeadsmanId}.", headsmenViewModel.Id);
                return new ValidationResponse("An error occurred while updating the headman.");
            }
        }

        /// <summary>Returns the acting user for audit fields.</summary>
        private string GetActor()
        {
            var name = _currentUser.Principal?.Identity?.Name;
            return string.IsNullOrWhiteSpace(name) ? SystemActor : name;
        }

        /// <summary>Narrow projection used to build selection lists.</summary>
        public sealed class HeadsmanNameProjection : Domain.Entities.Common.IPerson
        {
            /// <summary>Gets or sets the headman identifier.</summary>
            public Guid Id { get; set; }

            /// <inheritdoc />
            public eTitle Title { get; set; }

            /// <inheritdoc />
            public string FullName { get; set; }

            /// <inheritdoc />
            public string LastName { get; set; }

            /// <inheritdoc />
            public string IDNumber { get; set; }
        }
    }
}
