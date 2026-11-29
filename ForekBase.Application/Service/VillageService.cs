// <copyright file="VillageService.cs" company="Forek ICT Services">
//     Copyright © Forek ICT Services.
// </copyright>
// Created By:      Itumeleng Oliphant - (on DESKTOP-72504AI)
// Created Date:    08/04/2025 19:01 PM
// Purpose:         Defines the Village Service

#region Usings
using AutoMapper;
using ForekBase.Application.Common.Utility;
using ForekBase.Application.Common.Interfaces;
using ForekBase.Domain.Entities;
using ForekBase.Domain.Entities.Common;
using ForekBase.Domain.Entities.ViewModels;
using ForekBase.Domain.Entities.ViewModels.Village;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

#endregion

namespace ForekBase.Application.Service
{
    /// <summary>
    /// Provides implementation for village-related operations.
    /// </summary>
    public class VillageService : IVillageService
    {
        #region Usings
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
        private readonly ICurrentUserContext _currentUser;

        /// <summary>Audit actor used when no user is attached to the request.</summary>
        private const string SystemActor = "System";
        #endregion

        /// <summary>
        /// Initializes a new instance of the <see cref="VillageService"/> class.
        /// </summary>
        /// <param name="context">The unit of work for data access and persistence.</param>
        /// <param name="logger">The logger used for logging operations.</param>
        public VillageService(
            IUnitOfWork context,
            ILogger<VillageService> logger,
            IMapper mapper,
            ICurrentUserContext currentUser)
        {
            _context = context ?? throw new ArgumentNullException(nameof(context));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
            _mapper = mapper ?? throw new ArgumentNullException(nameof(mapper));
            _currentUser = currentUser ?? throw new ArgumentNullException(nameof(currentUser));
        }

        /// <summary>
        /// Creates a new village.
        /// </summary>
        /// <param name="createVillageViewModel">The data required to create a new village.</param>
        /// <returns>A task that represents the asynchronous operation. The task result contains a <see cref="ValidationResponse"/> indicating the result of the creation.</returns>
        public async Task<ValidationResponse> CreateVillageAsync(CreateVillageViewModel createVillageViewModel)
        {
            if (createVillageViewModel == null)
            {
                return new ValidationResponse("Input data is null");
            }

            if (string.IsNullOrWhiteSpace(createVillageViewModel.Name))
            {
                return new ValidationResponse("A village name is required.");
            }

            var name = createVillageViewModel.Name.Trim();

            var exists = await _context.Village.DoesEntityExistAsync<Village>(v => v.Name == name);

            if (exists)
            {
                return new ValidationResponse("A village with this name already exists.");
            }

            try
            {
                createVillageViewModel.Name = name;

                // The code the user typed used to be overwritten unconditionally with
                // $"VIL{new Random().Next(100, 900001)}" -- a random number, never checked
                // for uniqueness. Their code is kept; one is generated only when none was
                // supplied, and either way it has to be free.
                var code = string.IsNullOrWhiteSpace(createVillageViewModel.Code)
                    ? await GenerateVillageCodeAsync(name)
                    : createVillageViewModel.Code.Trim().ToUpperInvariant();

                var codeTaken = await _context.Village.DoesEntityExistAsync<Village>(v => v.Code == code);

                if (codeTaken)
                {
                    return new ValidationResponse($"Village code '{code}' is already in use.");
                }

                createVillageViewModel.Code = code;

                var village = _mapper.Map<Village>(createVillageViewModel);

                var result = await _context.Village.CreateEntityAsync(village);

                if (result == null)
                {
                    return new ValidationResponse("Something went wrong while creating the village");
                }

                // Where a headman was chosen on the form, they are given the whole village.
                // The village used to carry a single HeadsmenId; a jurisdiction row says the
                // same thing while leaving room for a second headman over a section later.
                if (createVillageViewModel.HeadsmenId.HasValue
                    && createVillageViewModel.HeadsmenId.Value != Guid.Empty)
                {
                    var headmanExists = await _context.Headsmen.DoesEntityExistAsync<Headsman>(
                        h => h.Id == createVillageViewModel.HeadsmenId.Value && h.IsActive);

                    if (!headmanExists)
                    {
                        return new ValidationResponse("That headman could not be found.");
                    }

                    var now = DateTime.UtcNow;

                    await _context.HeadmanJurisdiction.CreateEntityAsync(new HeadmanJurisdiction
                    {
                        Id = Guid.NewGuid(),
                        HeadsmanId = createVillageViewModel.HeadsmenId.Value,
                        VillageId = village.Id,
                        VillageSectionId = null,
                        AssignedOn = now.Date,
                        Name = village.Name?.Length > 100 ? village.Name.Substring(0, 100) : village.Name,
                        IsActive = true,
                        CreatedBy = village.CreatedBy,
                        CreatedOn = now,
                        ModifiedBy = village.CreatedBy,
                        ModifiedOn = now,
                    });
                }
                var finalResults = await _context.SaveChangesAsync();

                return new ValidationResponse();

            }
            catch (Exception ex)
            {
                // Rethrowing new Exception(ex.Message) discarded the type and the stack.
                _logger.LogError(ex, "Failed to create village {VillageName}.", createVillageViewModel.Name);
                return new ValidationResponse("An unexpected error occurred while creating the village.");
            }
        }

        /// <summary>
        /// Deletes a village by its unique identifier.
        /// </summary>
        /// <param name="id">The unique identifier of the village to delete.</param>
        /// <returns>A task that represents the asynchronous operation. The task result contains a <see cref="ValidationResponse"/> indicating the result of the deletion.</returns>
        public async Task<ValidationResponse> DeleteVillageAsync(Guid id)
        {
            try
            {
                var village = await _context.Village.GetEntityAsync<Village>(
                    v => v.Id == id, asNoTracking: false);

                if (village == null)
                {
                    return new ValidationResponse("Village not found.");
                }

                if (!village.IsActive)
                {
                    return new ValidationResponse { Message = "That village is already inactive." };
                }

                // Deactivated rather than removed: community members, plots and burials all
                // reference a village, so deleting the row would break them.
                //
                // This previously called the repository soft delete, whose only mutation is
                // commented out, and then never called SaveChanges either -- so it reported
                // success and changed nothing, twice over.
                village.IsActive = false;
                village.ModifiedBy = GetActor();
                village.ModifiedOn = DateTime.UtcNow;

                await _context.SaveChangesAsync();

                _logger.LogInformation("Deactivated village {VillageId}.", id);

                return new ValidationResponse { Message = "Village deactivated." };
            }
            catch (Exception ex)
            {
                // Optional: log the exception
                return new ValidationResponse($"Exception occurred: {ex.Message}");
            }
        }

        /// <summary>
        /// Retrieves all villages.
        /// </summary>
        /// <returns>A task that represents the asynchronous operation. The task result contains a collection of <see cref="VillageViewModel"/> instances.</returns>
        public async Task<IEnumerable<VillageViewModel>> GetAllVillagesAsync()
        {
            _logger.LogInformation("Retrieving all villages from database...");

            try
            {
                // TraditionalCouncil.Chief is included so the chief name comes back with the
                // villages. The list screen used to resolve it with a blocking async call per
                // village instead.
                // Deactivated villages are excluded. Without this a village that had been
                // deactivated still appeared in every dropdown built from this method -- the
                // community member registration form among them -- so deactivation had no
                // visible effect.
                var villages = await _context.Village.GetAllAsync<Village>(
                    filter: v => v.IsActive,
                    sort: q => q.OrderBy(v => v.Name),
                    includes: "TraditionalCouncil,TraditionalCouncil.Chief,"
                        + "HeadmanJurisdictions,HeadmanJurisdictions.Headsman,"
                        + "HeadmanJurisdictions.VillageSection");

                if (villages == null || villages.Count == 0)
                {
                    _logger.LogInformation("No villages were found.");
                    return Enumerable.Empty<VillageViewModel>();
                }

                var mappedVillages = villages.Select(ToViewModel).ToList();

                _logger.LogInformation("{Count} villages successfully retrieved.", mappedVillages.Count());

                return mappedVillages;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "An error occurred while retrieving villages.");
                throw;
            }
        }

        /// <summary>
        /// Retrieves a specific village by its unique identifier.
        /// </summary>
        /// <param name="id">The unique identifier of the village.</param>
        /// <returns>A task that represents the asynchronous operation. The task result contains the <see cref="VillageViewModel"/> of the specified village.</returns>
        public async Task<VillageViewModel> GetVillageAsync(Guid id)
        {
            _logger.LogInformation("Retrieving village with ID: {VillageId}", id);

            try
            {
                var village = await _context.Village.GetEntityAsync<Village>(
                    v => v.Id == id,
                    includes: "TraditionalCouncil,TraditionalCouncil.Chief,"
                        + "HeadmanJurisdictions,HeadmanJurisdictions.Headsman,"
                        + "HeadmanJurisdictions.VillageSection");

                if (village == null)
                {
                    _logger.LogWarning("Village with ID: {VillageId} was not found.", id);
                    return null;
                }

                var viewModel = ToViewModel(village);

                _logger.LogInformation("Successfully retrieved village with ID: {VillageId}", id);

                return viewModel;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "An error occurred while retrieving village with ID: {VillageId}", id);
                throw;
            }
        }

        /// <summary>
        /// Updates an existing village.
        /// </summary>
        /// <param name="id">The unique identifier of the village to update.</param>
        /// <param name="updateVillageViewModel">The updated data for the village.</param>
        /// <returns>A task that represents the asynchronous operation. The task result contains a <see cref="ValidationResponse"/> indicating the result of the update.</returns>
        public async Task<ValidationResponse> UpdateVillageAsync(Guid id, UpdateVillageViewModel updateVillageViewModel)
        {
            _logger.LogInformation("Attempting to update village with ID: {VillageId}", id);

            try
            {
                var village = await _context.Village.GetEntityAsync<Village>(
                    v => v.Id == id, asNoTracking: false);

                if (village == null)
                {
                    _logger.LogWarning("Village {VillageId} was not found for update.", id);
                    return new ValidationResponse("Village not found.");
                }

                _mapper.Map(updateVillageViewModel, village);

                village.ModifiedBy = GetActor();
                village.ModifiedOn = DateTime.UtcNow;

                // Committed through the unit of work. The repository Update commits on its
                // own, outside any surrounding transaction.
                await _context.SaveChangesAsync();

                _logger.LogInformation("Successfully updated village with ID: {VillageId}", id);

                return new ValidationResponse();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "An error occurred while updating village with ID: {VillageId}", id);
                return new ValidationResponse($"Exception occurred: {ex.Message}");
            }
        }

        /// <summary>
        /// Retrieves the name of a chief by its unique identifier.
        /// </summary>
        /// <param name="id">The unique identifier of the chief.</param>
        /// <returns>The name of the chief, or null if not found.</returns>
        /// <exception cref="ArgumentException">Thrown when the ID is invalid.</exception>
        /// <exception cref="Exception">Thrown when an unexpected error occurs during retrieval.</exception>
        public async Task<string> GetChiefNameByIdAsync(Guid? id)
        {
            _logger.LogInformation("Attempting to retrieve chief name for ID: {VillageId}", id);

            try
            {
                // id is Guid?, so a null never equalled Guid.Empty and fell through to a
                // query that matched nothing.
                if (!id.HasValue || id.Value == Guid.Empty)
                {
                    return null;
                }

                var chief = await _context.Chief.GetEntityAsync<Chief>(c => c.Id == id.Value);

                if (chief == null)
                {
                    // Logged a warning and then dereferenced the null anyway.
                    _logger.LogInformation("Chief {ChiefId} was not found.", id);
                    return null;
                }

                // Chief.Name is the record label; the given name is FullName. Reading Name
                // here rendered the surname twice.
                return PersonValidation.ToDisplayName(chief);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to retrieve the chief name for {ChiefId}.", id);
                return null;
            }
        }

        /// <summary>
        /// Asynchronously retrieves a collection of villages formatted for selection controls,
        /// </summary>
        /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
        /// <returns>
        /// A task that represents the asynchronous operation. The task result contains a collection of <see cref="SelectViewModel"/> instances.
        /// </returns>
        public async Task<IEnumerable<SelectViewModel>> GetVillagesForSelectAsync(CancellationToken cancellationToken = default)
        {
            return await _context.Village.GetAllByAsync<Village, SelectViewModel>(
                filter: m => m.IsActive,
                sort: q => q.OrderBy(m => m.Name),
                cancellationToken: cancellationToken,
                selector: m => new SelectViewModel
            {
                Id = m.Id,
                DisplayText = $"({m.Code}) {m.Name}"
            });
        }

        public async Task<IEnumerable<VillageViewModel>> GetVillagesByHeadsman(Guid headsmanId)
        {
            _logger.LogInformation("Retrieving all villages from database...");

            try
            {
                var villages = await _context.Village.GetAllAsync<Village>(
                    // Villages reached through the headman's jurisdictions, whether over the
                    // whole village or over one of its sections. Replaces a filter on
                    // Village.HeadsmenId, which could only find villages whose single headman
                    // slot held this person.
                    filter: v => v.HeadmanJurisdictions.Any(
                        j => j.HeadsmanId == headsmanId && j.IsActive),
                    sort: q => q.OrderBy(v => v.Name),
                    includes: "TraditionalCouncil,TraditionalCouncil.Chief,"
                        + "HeadmanJurisdictions,HeadmanJurisdictions.Headsman,"
                        + "HeadmanJurisdictions.VillageSection");

                if (villages == null || villages.Count == 0)
                {
                    _logger.LogInformation("No villages found for headman {HeadsmanId}.", headsmanId);
                    return Enumerable.Empty<VillageViewModel>();
                }

                var mappedVillages = villages.Select(ToViewModel).ToList();

                _logger.LogInformation("{Count} villages successfully retrieved.", mappedVillages.Count());

                return mappedVillages;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "An error occurred while retrieving villages.");
                throw;
            }
        }

        #region Private Methods

        /// <summary>
        /// Maps a village and fills the chief name from its loaded council.
        /// </summary>
        /// <param name="village">The village to map.</param>
        /// <remarks>
        /// <c>VillageViewModel.ChiefNames</c> existed but nothing ever populated it through
        /// the mapper, so the one screen that shows it resolved it with a separate, blocking
        /// query per village.
        /// </remarks>
        private VillageViewModel ToViewModel(Village village)
        {
            var model = _mapper.Map<VillageViewModel>(village);

            var chief = village.TraditionalCouncil?.Chief;
            if (chief != null)
            {
                model.ChiefNames = PersonValidation.ToDisplayName(chief);
            }

            // A village may have several headmen, by section, so this is a list. It is only
            // populated where the caller included the jurisdictions.
            if (village.HeadmanJurisdictions != null)
            {
                model.HeadmanNames = village.HeadmanJurisdictions
                    .Where(j => j.IsActive && j.Headsman != null)
                    .Select(j => j.VillageSection == null
                        ? PersonValidation.ToDisplayName(j.Headsman)
                        : $"{PersonValidation.ToDisplayName(j.Headsman)} ({j.VillageSection.SectionName})")
                    .Distinct()
                    .ToList();
            }

            return model;
        }

        /// <summary>
        /// Builds an unused village code from the village name.
        /// </summary>
        /// <param name="name">The village name.</param>
        /// <returns>A short, readable, unused code.</returns>
        /// <remarks>
        /// Only used when the caller supplied none. Derived from the name so it means
        /// something, with a numeric suffix only where it has to disambiguate, rather than
        /// the previous random number.
        /// </remarks>
        private async Task<string> GenerateVillageCodeAsync(string name)
        {
            var letters = new string((name ?? string.Empty)
                .Where(char.IsLetter)
                .Take(3)
                .ToArray())
                .ToUpperInvariant();

            if (letters.Length == 0)
            {
                letters = "VIL";
            }

            if (!await _context.Village.DoesEntityExistAsync<Village>(v => v.Code == letters))
            {
                return letters;
            }

            for (var suffix = 2; suffix < 1000; suffix++)
            {
                var candidate = letters + suffix;

                if (!await _context.Village.DoesEntityExistAsync<Village>(v => v.Code == candidate))
                {
                    return candidate;
                }
            }

            throw new InvalidOperationException($"Could not generate an unused village code from '{name}'.");
        }

        /// <summary>Returns the acting user for audit fields.</summary>
        private string GetActor()
        {
            var name = _currentUser.Principal?.Identity?.Name;
            return string.IsNullOrWhiteSpace(name) ? SystemActor : name;
        }

        #endregion
    }
}