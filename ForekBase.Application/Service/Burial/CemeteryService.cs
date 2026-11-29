// <copyright file="CemeteryService.cs" company="Forek ICT Services">
//     Copyright © Forek ICT Services.
// </copyright>
// Created By:      Itumeleng Oliphant - (on DESKTOP-72504AI)
// Created Date:    15/Jun/2025 18:31 PM
// Purpose:         Defines the CemeteryService.

#region Usings
using AutoMapper;
using ForekBase.Application.Common.GuardClauses;
using ForekBase.Application.Common.Interfaces;
using ForekBase.Domain.Entities;
using ForekBase.Domain.Entities.Common;
using ForekBase.Domain.Entities.Enums;
using ForekBase.Domain.Entities.ViewModels;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
#endregion

namespace ForekBase.Application.Service.Burial
{
    /// <summary>
    /// Service responsible for managing cemetery operations.
    /// </summary>
    public class CemeteryService : ICemeteryService
    {
        #region Private Fields

        /// <summary>Actor recorded when no user is signed in.</summary>
        private const string SystemActor = "System";

        private readonly IUnitOfWork _context;
        private readonly ILogger<CemeteryService> _logger;
        private readonly IMapper _mapper;
        private readonly ICurrentUserContext _currentUser;
        #endregion

        /// <summary>
        /// Initializes a new instance of the <see cref="CemeteryService"/> class.
        /// </summary>
        /// <param name="context">The unit of work.</param>
        /// <param name="logger">The logger instance.</param>
        /// <param name="mapper">The auto mapper instance.</param>
        /// <param name="currentUser">The signed-in user, recorded on the audit columns.</param>
        public CemeteryService(
            IUnitOfWork context,
            ILogger<CemeteryService> logger,
            IMapper mapper,
            ICurrentUserContext currentUser)
        {
            _context = context ?? throw new ArgumentNullException(nameof(context));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
            _mapper = mapper ?? throw new ArgumentNullException(nameof(mapper));
            _currentUser = currentUser ?? throw new ArgumentNullException(nameof(currentUser));
        }

        /// <summary>
        /// Asynchronously adds a new cemetery to the database.
        /// </summary>
        /// <param name="cemeteryViewModel">The view model containing the cemetery details to add.</param>
        /// <returns>
        /// A <see cref="ValidationResponse"/> indicating success or carrying the reason it failed.
        /// </returns>
        /// <remarks>
        /// The duplicate check used to be on the name alone, across every village. Two villages
        /// in one council could therefore not each register a "Community Cemetery": whichever
        /// came second was rejected as a duplicate. The name now has to be free within its own
        /// village, which is also what the unique index enforces.
        /// </remarks>
        public async Task<ValidationResponse> AddCemeteryAsync(CemeteryViewModel cemeteryViewModel)
        {
            Guard.AgainstNull(cemeteryViewModel, nameof(cemeteryViewModel));

            var validation = await ValidateAsync(cemeteryViewModel, isUpdate: false);

            if (validation.IsError)
            {
                return validation;
            }

            try
            {
                var cemetery = _mapper.Map<Cemetery>(cemeteryViewModel);

                cemetery.Id = Guid.NewGuid();
                cemetery.Name = cemeteryViewModel.Name.Trim();
                cemetery.LocationDescription = cemeteryViewModel.LocationDescription?.Trim();
                cemetery.ContactPerson = cemeteryViewModel.ContactPerson?.Trim();
                cemetery.ContactNumber = cemeteryViewModel.ContactNumber?.Trim();
                cemetery.Remarks = cemeteryViewModel.Remarks?.Trim();

                // A new cemetery has no plots yet, whatever the form said. The counter is kept
                // in step by BurialSiteService as plots are created.
                cemetery.PlotsAllocated = 0;
                cemetery.IsActive = true;

                var actor = GetActor();
                var timestamp = DateTime.UtcNow;

                cemetery.CreatedBy = actor;
                cemetery.CreatedOn = timestamp;
                cemetery.ModifiedBy = actor;
                cemetery.ModifiedOn = timestamp;

                await _context.Cemetery.CreateEntityAsync(cemetery);

                var saveResult = await _context.SaveChangesAsync();

                if (saveResult.IsError)
                {
                    _logger.LogError(
                        "Failed to save cemetery {CemeteryName} for village {VillageId}.",
                        cemetery.Name,
                        cemetery.VillageId);

                    return new ValidationResponse("The cemetery could not be saved.");
                }

                _logger.LogInformation(
                    "Registered cemetery {CemeteryId} ({CemeteryName}) for village {VillageId}.",
                    cemetery.Id,
                    cemetery.Name,
                    cemetery.VillageId);

                return new ValidationResponse();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "An error occurred while adding the cemetery.");
                return new ValidationResponse("An error occurred while adding the cemetery.");
            }
        }

        /// <summary>
        /// Deactivates a cemetery so it no longer accepts burials.
        /// </summary>
        /// <param name="cemeteryViewModel">The view model carrying the identifier to deactivate.</param>
        /// <returns>
        /// A <see cref="ValidationResponse"/> indicating success or carrying the reason it failed.
        /// </returns>
        /// <remarks>
        /// <para>
        /// This used to call the repository soft delete, whose only mutation is commented out,
        /// so it reported success and changed nothing. It is a real deactivation now.
        /// </para>
        /// <para>
        /// A cemetery is never removed. The row is the parent of its plots, which cascade, and
        /// those plots are the parents of burial records: deleting one would take a village's
        /// burial history with it.
        /// </para>
        /// </remarks>
        public async Task<ValidationResponse> DeleteCemeteryAsync(CemeteryViewModel cemeteryViewModel)
        {
            Guard.AgainstNull(cemeteryViewModel, nameof(cemeteryViewModel));

            if (cemeteryViewModel.Id == Guid.Empty)
            {
                return new ValidationResponse("A cemetery identifier is required.");
            }

            try
            {
                var cemetery = await _context.Cemetery.GetEntityAsync<Cemetery>(
                    c => c.Id == cemeteryViewModel.Id,
                    asNoTracking: false);

                if (cemetery == null)
                {
                    return new ValidationResponse("That cemetery could not be found.");
                }

                if (!cemetery.IsActive)
                {
                    return new ValidationResponse("That cemetery is already deactivated.");
                }

                cemetery.IsActive = false;
                cemetery.ModifiedBy = GetActor();
                cemetery.ModifiedOn = DateTime.UtcNow;

                await _context.Cemetery.UpdateEntityAsync(cemetery);

                var saveResult = await _context.SaveChangesAsync();

                if (saveResult.IsError)
                {
                    return new ValidationResponse("The cemetery could not be deactivated.");
                }

                _logger.LogInformation("Deactivated cemetery {CemeteryId}.", cemetery.Id);

                return new ValidationResponse();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "An error occurred while deactivating the cemetery.");
                return new ValidationResponse("An error occurred while deactivating the cemetery.");
            }
        }

        /// <summary>
        /// Asynchronously retrieves the active cemeteries, with their village and plot counts.
        /// </summary>
        /// <returns>
        /// An <see cref="IEnumerable{CemeteryViewModel}"/> of the active cemeteries, ordered by
        /// village then name, or an empty collection if there are none.
        /// </returns>
        /// <remarks>
        /// The village and the plots are loaded eagerly because every screen that lists
        /// cemeteries shows the village and how many plots are left. Without them the view
        /// model's village name was blank and its counts were zero.
        /// </remarks>
        public async Task<IEnumerable<CemeteryViewModel>> GetAllCemeterysAsync()
        {
            try
            {
                var cemeteries = await _context.Cemetery.GetAllAsync<Cemetery>(
                    filter: c => c.IsActive,
                    includes: "Village,BurialSites",
                    sort: q => q.OrderBy(c => c.Village.Name).ThenBy(c => c.Name));

                if (cemeteries == null || cemeteries.Count == 0)
                {
                    _logger.LogInformation("No active cemeteries found.");
                    return Enumerable.Empty<CemeteryViewModel>();
                }

                return _mapper.Map<IEnumerable<CemeteryViewModel>>(cemeteries);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "An error occurred while retrieving cemeteries.");
                throw;
            }
        }

        /// <summary>
        /// Asynchronously retrieves a cemetery by its unique identifier.
        /// </summary>
        /// <param name="id">The unique identifier of the cemetery to retrieve.</param>
        /// <returns>
        /// A <see cref="CemeteryViewModel"/> representing the cemetery, or null when there is no
        /// such cemetery.
        /// </returns>
        /// <remarks>
        /// Returns null rather than throwing when nothing matches. A missing row is an ordinary
        /// outcome for a caller that was handed an identifier; the previous guard turned it into
        /// an unhandled exception and a 500.
        /// </remarks>
        public async Task<CemeteryViewModel> GetCemeteryByIdAsync(Guid id)
        {
            if (id == Guid.Empty)
            {
                return null;
            }

            try
            {
                var cemetery = await _context.Cemetery.GetEntityAsync<Cemetery>(
                    c => c.Id == id,
                    includes: "Village,BurialSites");

                if (cemetery == null)
                {
                    _logger.LogInformation("Cemetery {CemeteryId} was not found.", id);
                    return null;
                }

                return _mapper.Map<CemeteryViewModel>(cemetery);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "An error occurred while retrieving cemetery {CemeteryId}.", id);
                throw;
            }
        }

        /// <summary>
        /// Asynchronously updates an existing cemetery in the database.
        /// </summary>
        /// <param name="cemeteryViewModel">The view model containing the updated cemetery details.</param>
        /// <returns>
        /// A <see cref="ValidationResponse"/> indicating success or carrying the reason it failed.
        /// </returns>
        /// <remarks>
        /// The update path used to skip validation entirely, so a rename onto a name already in
        /// use in the same village reached the database and came back as a raw constraint
        /// violation. It runs the same checks as the add path now, excluding the row itself.
        /// </remarks>
        public async Task<ValidationResponse> UpdateCemeteryAsync(CemeteryViewModel cemeteryViewModel)
        {
            Guard.AgainstNull(cemeteryViewModel, nameof(cemeteryViewModel));

            if (cemeteryViewModel.Id == Guid.Empty)
            {
                return new ValidationResponse("A cemetery identifier is required.");
            }

            var validation = await ValidateAsync(cemeteryViewModel, isUpdate: true);

            if (validation.IsError)
            {
                return validation;
            }

            try
            {
                var cemetery = await _context.Cemetery.GetEntityAsync<Cemetery>(
                    c => c.Id == cemeteryViewModel.Id,
                    asNoTracking: false);

                if (cemetery == null)
                {
                    return new ValidationResponse("That cemetery could not be found.");
                }

                // The mapper ignores the identifier, the audit columns, the plot counter and
                // both navigations, so only the fields a user may set are written.
                _mapper.Map(cemeteryViewModel, cemetery);

                cemetery.Name = cemeteryViewModel.Name.Trim();
                cemetery.LocationDescription = cemeteryViewModel.LocationDescription?.Trim();
                cemetery.ContactPerson = cemeteryViewModel.ContactPerson?.Trim();
                cemetery.ContactNumber = cemeteryViewModel.ContactNumber?.Trim();
                cemetery.Remarks = cemeteryViewModel.Remarks?.Trim();
                cemetery.ModifiedBy = GetActor();
                cemetery.ModifiedOn = DateTime.UtcNow;

                await _context.Cemetery.UpdateEntityAsync(cemetery);

                var saveResult = await _context.SaveChangesAsync();

                if (saveResult.IsError)
                {
                    return new ValidationResponse("The cemetery could not be updated.");
                }

                _logger.LogInformation("Updated cemetery {CemeteryId}.", cemetery.Id);

                return new ValidationResponse();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "An error occurred while updating the cemetery.");
                return new ValidationResponse("An error occurred while updating the cemetery.");
            }
        }

        #region Helpers

        /// <summary>
        /// Checks everything a cemetery has to satisfy before it is written.
        /// </summary>
        /// <param name="model">The posted cemetery.</param>
        /// <param name="isUpdate">
        /// True when the row already exists, so the name check excludes it.
        /// </param>
        /// <returns>A successful response, or the first reason the cemetery was rejected.</returns>
        private async Task<ValidationResponse> ValidateAsync(CemeteryViewModel model, bool isUpdate)
        {
            if (string.IsNullOrWhiteSpace(model.Name))
            {
                return new ValidationResponse("A cemetery name is required.");
            }

            var name = model.Name.Trim();

            if (model.VillageId == Guid.Empty)
            {
                return new ValidationResponse("A village is required.");
            }

            var villageExists = await _context.Village
                .DoesEntityExistAsync<Village>(v => v.Id == model.VillageId && v.IsActive);

            if (!villageExists)
            {
                return new ValidationResponse("That village could not be found, or is no longer active.");
            }

            // Scoped to the village, which is what the unique index covers.
            var nameTaken = isUpdate
                ? await _context.Cemetery.DoesEntityExistAsync<Cemetery>(
                    c => c.VillageId == model.VillageId && c.Name == name && c.Id != model.Id)
                : await _context.Cemetery.DoesEntityExistAsync<Cemetery>(
                    c => c.VillageId == model.VillageId && c.Name == name);

            if (nameTaken)
            {
                return new ValidationResponse(
                    $"That village already has a cemetery called \"{name}\".");
            }

            if (model.EstablishedDate != default
                && model.EstablishedDate.Date > DateTime.UtcNow.Date)
            {
                return new ValidationResponse("A cemetery cannot be established in the future.");
            }

            if (model.TotalCapacity < 0)
            {
                return new ValidationResponse("The total capacity cannot be negative.");
            }

            if (model.SizeSqMeters < 0)
            {
                return new ValidationResponse("The size cannot be negative.");
            }

            if (model.BurialFee.HasValue && model.BurialFee.Value < 0)
            {
                return new ValidationResponse("A burial fee cannot be negative.");
            }

            if (!Enum.IsDefined(typeof(eCemeteryType), model.CemeteryType))
            {
                return new ValidationResponse("Select a valid cemetery type.");
            }

            // On an update the capacity must still cover the plots that already exist.
            if (isUpdate && model.TotalCapacity > 0)
            {
                var plotsCreated = await _context.BurialSite
                    .CountAsync<BurialSite>(b => b.CemeteryId == model.Id);

                if (plotsCreated > model.TotalCapacity)
                {
                    return new ValidationResponse(
                        $"That cemetery already has {plotsCreated} plots, so its capacity cannot be set to {model.TotalCapacity}.");
                }
            }

            return new ValidationResponse();
        }

        /// <summary>
        /// Gets the signed-in user for the audit columns, or the system actor.
        /// </summary>
        private string GetActor()
        {
            var name = _currentUser.Principal?.Identity?.Name;
            return string.IsNullOrWhiteSpace(name) ? SystemActor : name;
        }

        #endregion
    }
}
