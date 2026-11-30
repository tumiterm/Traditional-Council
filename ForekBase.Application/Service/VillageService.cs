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
        public async Task<ValidationResponse> CreateVillageAsync(CreateVillageViewModel createVillageViewModel, CancellationToken cancellationToken = default)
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

            var exists = await _context.Village.DoesEntityExistAsync<Village>(v => v.Name == name, cancellationToken);

            if (exists)
            {
                return new ValidationResponse("A village with this name already exists.");
            }

            // The council is the village's parent and the form must name it. Checked here so
            // a missing or unknown council produces a message, rather than the foreign key
            // violation that every registration used to end in: the create form posted a
            // ChiefId the village has no column for and never posted a council at all, so
            // TraditionalCouncilId arrived as Guid.Empty and the insert was refused by
            // FK_Villages_TraditionalCouncil_TraditionalCouncilId.
            if (createVillageViewModel.TraditionalCouncilId == Guid.Empty)
            {
                return new ValidationResponse("A traditional council must be selected.");
            }

            var councilExists = await _context.TraditionalCouncil
                .DoesEntityExistAsync<Domain.Entities.TraditionalCouncil>(c => c.Id == createVillageViewModel.TraditionalCouncilId, cancellationToken);

            if (!councilExists)
            {
                return new ValidationResponse("That traditional council could not be found.");
            }

            var position = GeoValidation.Validate(
                createVillageViewModel.Latitude, createVillageViewModel.Longitude, "A village");

            if (position.IsError)
            {
                return position;
            }

            try
            {
                createVillageViewModel.Name = name;

                // The code the user typed used to be overwritten unconditionally with
                // $"VIL{new Random().Next(100, 900001)}" -- a random number, never checked
                // for uniqueness. Their code is kept; one is generated only when none was
                // supplied, and either way it has to be free.
                var code = string.IsNullOrWhiteSpace(createVillageViewModel.Code)
                    ? await GenerateVillageCodeAsync(name, cancellationToken)
                    : createVillageViewModel.Code.Trim().ToUpperInvariant();

                var codeTaken = await _context.Village.DoesEntityExistAsync<Village>(v => v.Code == code, cancellationToken);

                if (codeTaken)
                {
                    return new ValidationResponse($"Village code '{code}' is already in use.");
                }

                createVillageViewModel.Code = code;

                var village = _mapper.Map<Village>(createVillageViewModel);

                // The audit columns kept their "System" defaults on every village ever
                // registered, so there was no record of who added one.
                var actor = GetActor();
                village.CreatedBy = actor;
                village.ModifiedBy = actor;
                village.IsActive = true;

                var result = await _context.Village.CreateEntityAsync(village, cancellationToken: cancellationToken);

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
                        h => h.Id == createVillageViewModel.HeadsmenId.Value && h.IsActive, cancellationToken);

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
                var finalResults = await _context.SaveChangesAsync(cancellationToken);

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
        public async Task<ValidationResponse> DeleteVillageAsync(Guid id, CancellationToken cancellationToken = default)
        {
            try
            {
                var village = await _context.Village.GetEntityAsync<Village>(
                    v => v.Id == id, asNoTracking: false, cancellationToken: cancellationToken);

                if (village == null)
                {
                    return new ValidationResponse("Village not found.");
                }

                // Was `new ValidationResponse { Message = ... }`, which leaves IsError false -
                // so the controller treated "already inactive" as a success and told the
                // clerk the village had just been deactivated.
                if (!village.IsActive)
                {
                    return new ValidationResponse("That village is already inactive.");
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

                await _context.SaveChangesAsync(cancellationToken);

                _logger.LogInformation("Deactivated village {VillageId}.", id);

                return new ValidationResponse { Message = "Village deactivated." };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to deactivate village {VillageId}.", id);
                return new ValidationResponse("An unexpected error occurred while deactivating the village.");
            }
        }

        /// <summary>
        /// Brings a deactivated village back into use.
        /// </summary>
        /// <param name="id">The unique identifier of the village.</param>
        /// <returns>A <see cref="ValidationResponse"/> indicating the result.</returns>
        /// <remarks>
        /// There was no way back. Deactivation set <c>IsActive</c> to false and every listing
        /// filters on it, so a village deactivated by mistake disappeared from the list, the
        /// pickers and the screens, with nothing in the application able to restore it.
        /// </remarks>
        public async Task<ValidationResponse> ReactivateVillageAsync(Guid id, CancellationToken cancellationToken = default)
        {
            try
            {
                var village = await _context.Village.GetEntityAsync<Village>(
                    v => v.Id == id, asNoTracking: false, cancellationToken: cancellationToken);

                if (village == null)
                {
                    return new ValidationResponse("Village not found.");
                }

                if (village.IsActive)
                {
                    return new ValidationResponse("That village is already active.");
                }

                // A village's name is unique per tenant. If another village took the name
                // while this one was inactive, reactivating would break the index, so it is
                // refused with something the clerk can act on.
                if (await _context.Village.DoesEntityExistAsync<Village>(
                        v => v.Name == village.Name && v.Id != id, cancellationToken))
                {
                    return new ValidationResponse(
                        $"Another village is now named '{village.Name}'. Rename one of them before reactivating.");
                }

                village.IsActive = true;
                village.ModifiedBy = GetActor();
                village.ModifiedOn = DateTime.UtcNow;

                await _context.SaveChangesAsync(cancellationToken);

                _logger.LogInformation("Reactivated village {VillageId}.", id);

                return new ValidationResponse { Message = "Village reactivated." };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to reactivate village {VillageId}.", id);
                return new ValidationResponse("An unexpected error occurred while reactivating the village.");
            }
        }

        /// <summary>
        /// Retrieves all villages.
        /// </summary>
        /// <returns>A task that represents the asynchronous operation. The task result contains a collection of <see cref="VillageViewModel"/> instances.</returns>
        public async Task<IEnumerable<VillageViewModel>> GetAllVillagesAsync(bool includeInactive = false, CancellationToken cancellationToken = default)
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
                // Deactivated villages are left out by default: without that filter a village
                // that had been deactivated still appeared in every dropdown built from this
                // method, so deactivation had no visible effect. The list screen passes
                // includeInactive so the clerk can see them and bring one back - there was
                // previously no way to reach a deactivated village at all.
                var villages = await _context.Village.GetAllAsync<Village>(
                    filter: includeInactive ? null : v => v.IsActive,
                    sort: q => q.OrderBy(v => v.Name),
                    includes: "TraditionalCouncil,TraditionalCouncil.Chief,"
                        + "HeadmanJurisdictions,HeadmanJurisdictions.Headsman,"
                        + "HeadmanJurisdictions.VillageSection", cancellationToken: cancellationToken);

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
        public async Task<VillageViewModel> GetVillageAsync(Guid id, CancellationToken cancellationToken = default)
        {
            _logger.LogInformation("Retrieving village with ID: {VillageId}", id);

            try
            {
                var village = await _context.Village.GetEntityAsync<Village>(
                    v => v.Id == id,
                    includes: "TraditionalCouncil,TraditionalCouncil.Chief,"
                        + "HeadmanJurisdictions,HeadmanJurisdictions.Headsman,"
                        + "HeadmanJurisdictions.VillageSection", cancellationToken: cancellationToken);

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
        public async Task<ValidationResponse> UpdateVillageAsync(Guid id, UpdateVillageViewModel updateVillageViewModel, CancellationToken cancellationToken = default)
        {
            _logger.LogInformation("Attempting to update village with ID: {VillageId}", id);

            if (updateVillageViewModel == null)
            {
                return new ValidationResponse("Input data is null");
            }

            if (string.IsNullOrWhiteSpace(updateVillageViewModel.Name))
            {
                return new ValidationResponse("A village name is required.");
            }

            var position = GeoValidation.Validate(
                updateVillageViewModel.Latitude, updateVillageViewModel.Longitude, "A village");

            if (position.IsError)
            {
                return position;
            }

            try
            {
                var village = await _context.Village.GetEntityAsync<Village>(
                    v => v.Id == id, asNoTracking: false, cancellationToken: cancellationToken);

                if (village == null)
                {
                    _logger.LogWarning("Village {VillageId} was not found for update.", id);
                    return new ValidationResponse("Village not found.");
                }

                var name = updateVillageViewModel.Name.Trim();

                // Create refused a duplicate name and update did not, so a village could be
                // renamed onto another one. Now backed by a unique index as well.
                if (!string.Equals(village.Name, name, StringComparison.Ordinal)
                    && await _context.Village.DoesEntityExistAsync<Village>(v => v.Name == name && v.Id != id, cancellationToken))
                {
                    return new ValidationResponse($"A village named '{name}' already exists.");
                }

                // Assigned field by field rather than through the mapper. The profile is a
                // bare CreateMap, so mapping the model on would also write any member whose
                // name happens to match - and the model is what a form posts.
                village.Name = name;
                village.Description = Trimmed(updateVillageViewModel.Description);
                village.Region = Trimmed(updateVillageViewModel.Region);
                village.Moto = Trimmed(updateVillageViewModel.Moto);
                village.Language = updateVillageViewModel.Language;
                village.Culture = updateVillageViewModel.Culture;
                village.Tribe = updateVillageViewModel.Tribe;
                village.Population = updateVillageViewModel.Population;
                village.LandHectares = updateVillageViewModel.LandHectares;
                village.Latitude = updateVillageViewModel.Latitude;
                village.Longitude = updateVillageViewModel.Longitude;

                if (updateVillageViewModel.FoundedDate != default)
                {
                    village.FoundedDate = updateVillageViewModel.FoundedDate;
                }

                village.ModifiedBy = GetActor();
                village.ModifiedOn = DateTime.UtcNow;

                // Committed through the unit of work. The repository Update commits on its
                // own, outside any surrounding transaction.
                await _context.SaveChangesAsync(cancellationToken);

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
        public async Task<string> GetChiefNameByIdAsync(Guid? id, CancellationToken cancellationToken = default)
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

        public async Task<IEnumerable<VillageViewModel>> GetVillagesByHeadsman(Guid headsmanId, CancellationToken cancellationToken = default)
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
                        + "HeadmanJurisdictions.VillageSection", cancellationToken: cancellationToken);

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

            model.IsActive = village.IsActive;

            var chief = village.TraditionalCouncil?.Chief;
            if (chief != null)
            {
                model.ChiefNames = PersonValidation.ToDisplayName(chief);
            }

            // The province lives on the council. The village has no column for it, so this
            // was the enum's default - Eastern Cape - on every village in every listing,
            // whatever province the council was actually in.
            if (village.TraditionalCouncil != null)
            {
                model.Province = village.TraditionalCouncil.Province;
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
        private async Task<string> GenerateVillageCodeAsync(string name, CancellationToken cancellationToken)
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

            if (!await _context.Village.DoesEntityExistAsync<Village>(v => v.Code == letters, cancellationToken))
            {
                return letters;
            }

            for (var suffix = 2; suffix < 1000; suffix++)
            {
                var candidate = letters + suffix;

                if (!await _context.Village.DoesEntityExistAsync<Village>(v => v.Code == candidate, cancellationToken))
                {
                    return candidate;
                }
            }

            throw new InvalidOperationException($"Could not generate an unused village code from '{name}'.");
        }

        /// <summary>
        /// Returns <paramref name="value"/> trimmed, or null when it holds nothing.
        /// </summary>
        private static string? Trimmed(string? value)
            => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

        /// <summary>Returns the acting user for audit fields.</summary>
        private string GetActor()
        {
            var name = _currentUser.Principal?.Identity?.Name;
            return string.IsNullOrWhiteSpace(name) ? SystemActor : name;
        }

        #endregion
    }
}