// <copyright file="BurialSiteService.cs" company="Forek ICT Services">
//     Copyright © Forek ICT Services.
// </copyright>
// Created By:      Itumeleng Oliphant - (on DESKTOP-72504AI)
// Created Date:    15/Jun/2025 21:11 PM
// Purpose:         Defines the BurialSiteService.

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
    /// Service responsible for managing Burial Sites operations.
    /// </summary>
    public class BurialSiteService : IBurialSiteService
    {
        #region Private Fields
        private readonly IUnitOfWork _context;
        private readonly ILogger<BurialSiteService> _logger;
        private readonly IMapper _mapper;
        #endregion

        /// <summary>
        /// Initializes a new instance of the <see cref="BurialSiteService"/> class.
        /// </summary>
        /// <param name="context">The database context.</param>
        /// <param name="logger">The logger instance.</param>
        /// <param name="mapper">The auto mapper instance.</param>
        public BurialSiteService(IUnitOfWork context, ILogger<BurialSiteService> logger, IMapper mapper)
        {
            _context = context ?? throw new ArgumentNullException(nameof(context));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
            _mapper = mapper ?? throw new ArgumentNullException(nameof(mapper));
        }

        /// <summary>
        /// Asynchronously adds a new BurialSite to the database.
        /// </summary>
        /// <param name="burialSiteViewModel">The view model containing the BurialSite details to add.</param>
        /// <returns>A <see cref="ValidationResponse"/> indicating success or containing an error message if the operation fails.</returns>
        /// <exception cref="Exception">Thrown if an unexpected error occurs during the operation.</exception>
        public async Task<ValidationResponse> AddBurialSiteAsync(BurialSiteViewModel burialSiteViewModel)
        {
            Guard.AgainstNull(burialSiteViewModel, nameof(burialSiteViewModel));

            var exists = await _context.BurialSite.DoesEntityExistAsync<BurialSite>(bs => bs.PlotNumber == burialSiteViewModel.PlotNumber && bs.CemeteryId == burialSiteViewModel.CemeteryId);

            if (exists)
            {
                string errorMessage = "BurialSite with this plot number already exists";
                _logger.LogError(errorMessage);
                return new ValidationResponse(errorMessage);
            }

            try
            {
                burialSiteViewModel.Id = Guid.NewGuid();
                
                var burialSite = _mapper.Map<BurialSite>(burialSiteViewModel);

                var results = await _context.BurialSite.CreateEntityAsync(burialSite);

                burialSite.Name = burialSiteViewModel.PlotNumber;
                burialSite.BurialPlotStatus = Domain.Entities.Enums.eBurialPlotStatus.Available;

                var saveResult = await _context.SaveChangesAsync();

                if (!saveResult.IsError)
                {
                    return new ValidationResponse();
                }
                else
                {
                    string errorMessage = "Failed to save the BurialSite";
                    _logger.LogError(errorMessage);
                    return new ValidationResponse(errorMessage);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "An error occurred while adding the BurialSite");
                return new ValidationResponse("An error occurred while adding the BurialSite");
            }
        }

        /// <summary>
        /// Asynchronously deletes a BurialSite from the database.
        /// </summary>
        /// <param name="burialSiteViewModel">The view model containing the BurialSite details, including the ID of the provider to delete.</param>
        /// <returns>A <see cref="ValidationResponse"/> indicating success or containing an error message if the operation fails.</returns>
        /// <exception cref="Exception">Thrown if an unexpected error occurs during the operation.</exception>
        public async Task<ValidationResponse> DeleteBurialSiteAsync(BurialSiteViewModel burialSiteViewModel)
        {
            Guard.AgainstNull(burialSiteViewModel, nameof(burialSiteViewModel));
            Guard.AgainstEmptyGuid(burialSiteViewModel.Id, nameof(burialSiteViewModel.Id));

            try
            {
                var burialSite = await _context.BurialSite.GetEntityAsync<BurialSite>(bs => bs.Id == burialSiteViewModel.Id);

                Guard.AgainstNull(burialSite, nameof(burialSite));

                await _context.BurialSite.DeleteEntityAsync(burialSite);
                var saveResult = await _context.SaveChangesAsync();

                if (!saveResult.IsError)
                {
                    return new ValidationResponse();
                }
                else
                {
                    string errorMessage = "Failed to delete the BurialSite";
                    _logger.LogError(errorMessage);
                    return new ValidationResponse(errorMessage);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "An error occurred while deleting the BurialSite");
                return new ValidationResponse("An error occurred while deleting the BurialSite");
            }
        }

        /// <summary>
        /// Asynchronously retrieves all BurialSites from the database.
        /// </summary>
        /// <returns>An <see cref="IEnumerable{BurialSiteViewModel}"/> containing all BurialSites, or an empty collection if none are found.</returns>
        /// <exception cref="Exception">Thrown if an unexpected error occurs during the retrieval process.</exception>
        public async Task<IEnumerable<BurialSiteViewModel>> GetAllBurialSitesAsync()
        {
            try
            {
                var burialSites = await _context.BurialSite.GetAllAsync<BurialSite>(includes: "Cemetery,BurialRecord,BurialRecord.DeathReport.CommunityMember");

                if (burialSites == null || !burialSites.Any())
                {
                    _logger.LogInformation("No cemeteries found");
                    return Enumerable.Empty<BurialSiteViewModel>();
                }

                return _mapper.Map<IEnumerable<BurialSiteViewModel>>(burialSites);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "An error occurred while retrieving burialSites");
                throw;
            }
        }

        /// <summary>
        /// Asynchronously retrieves a BurialSite by its unique identifier.
        /// </summary>
        /// <param name="id">The unique identifier of the BurialSite to retrieve.</param>
        /// <returns>A <see cref="BurialSiteViewModel"/> representing the BurialSite, or null if not found.</returns>
        /// <exception cref="Exception">Thrown if an unexpected error occurs during the retrieval process.</exception>
        public async Task<BurialSiteViewModel> GetBurialSiteByIdAsync(Guid id)
        {
            Guard.AgainstEmptyGuid(id, nameof(id));

            try
            {
                var burialSite = await _context.BurialSite.GetEntityAsync<BurialSite>(bs => bs.Id == id, includes: "Cemetery,BurialRecord, BurialRecord.DeathReport,BurialRecord.DeathReport.CommunityMember");
                Guard.AgainstNull(burialSite, nameof(burialSite));

                return _mapper.Map<BurialSiteViewModel>(burialSite);

            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "An error occurred while retrieving the BurialSite");
                throw;
            }
        }

        /// <summary>
        /// Marks the specified burial plot as sold and updates its modification details asynchronously.
        /// </summary>
        /// <remarks>This method updates the status of the burial plot to indicate it has been sold and
        /// records the user and timestamp of the modification. Changes are persisted to the underlying data
        /// store.</remarks>
        /// <param name="burialSiteId">The unique identifier of the burial site to mark as sold. Cannot be an empty GUID.</param>
        /// <param name="user">The name of the user performing the operation. If null, empty, or whitespace, the value defaults to
        /// "System".</param>
        /// <returns>A task that represents the asynchronous operation.</returns>
        public async Task MarkPlotSoldAsync(Guid burialSiteId, string user)
        {
            Guard.AgainstEmptyGuid(burialSiteId, nameof(burialSiteId));

            var site = await _context.BurialSite.GetEntityAsync<BurialSite>(bs => bs.Id == burialSiteId);

            Guard.AgainstNull(site, nameof(site));

            site.BurialPlotStatus = eBurialPlotStatus.Sold;
            site.ModifiedBy = string.IsNullOrWhiteSpace(user) ? "System" : user;
            site.ModifiedOn = DateTime.UtcNow;

            await _context.BurialSite.UpdateEntityAsync(site);
            await _context.SaveChangesAsync();
        }

        /// <summary>
        /// Asynchronously updates an existing BurialSite in the database.
        /// </summary>
        /// <param name="burialSiteViewModel">The view model containing the updated BurialSite details.</param>
        /// <returns>A <see cref="ValidationResponse"/> indicating success or containing an error message if the operation fails.</returns>
        /// <exception cref="Exception">Thrown if an unexpected error occurs during the operation.</exception>
        public async Task<ValidationResponse> UpdateBurialSiteAsync(BurialSiteViewModel burialSiteViewModel)
        {
            Guard.AgainstNull(burialSiteViewModel, nameof(burialSiteViewModel));
            Guard.AgainstEmptyGuid(burialSiteViewModel.Id, nameof(burialSiteViewModel.Id));

            try
            {
                var existingBurialSite = await _context.BurialSite.GetEntityAsync<BurialSite>(c => c.Id == burialSiteViewModel.Id);

                Guard.AgainstNull(existingBurialSite, nameof(existingBurialSite));

                _mapper.Map(burialSiteViewModel, existingBurialSite);
                await _context.BurialSite.UpdateEntityAsync(existingBurialSite);
                var saveResult = await _context.SaveChangesAsync();

                if (!saveResult.IsError)
                {
                    return new ValidationResponse();
                }
                else
                {
                    string errorMessage = "Failed to update the BurialSite";
                    _logger.LogError(errorMessage);
                    return new ValidationResponse(errorMessage);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "An error occurred while updating the BurialSite");
                return new ValidationResponse("An error occurred while updating the BurialSite");
            }
        }
    }
}
