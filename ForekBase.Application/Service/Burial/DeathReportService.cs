// <copyright file="DeathReportService.cs" company="Forek ICT Services">
//     Copyright © Forek ICT Services.
// </copyright>
// Created By:      Itumeleng Oliphant - (on DESKTOP-72504AI)
// Created Date:    16/Jun/2025 18:58 PM
// Purpose:         Defines the DeathReportService.

#region Usings
using AutoMapper;
using ForekBase.Application.Common.GuardClauses;
using ForekBase.Application.Common.Interfaces;
using ForekBase.Domain.Entities.Common;
using ForekBase.Domain.Entities.ViewModels;
using ForekBase.Domain.Entities;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using ForekBase.Domain.Entities.Enums;
using ForekBase.Application.Exceptions;
#endregion

namespace ForekBase.Application.Service.Burial
{
    /// <summary>
    /// Service responsible for managing Death-Report operations.
    /// </summary>
    public class DeathReportService : IDeathReportService
    {
        #region Private Fields
        private readonly IUnitOfWork _context;
        private readonly IBurialSiteService _burialSiteService;
        private readonly ILogger<DeathReportService> _logger;
        private readonly IMapper _mapper;
        #endregion

        /// <summary>
        /// Initializes a new instance of the <see cref="DeathReportService"/> class.
        /// </summary>
        /// <param name="context">The database context.</param>
        /// <param name="logger">The logger instance.</param>
        /// <param name="mapper">The auto mapper instance.</param>
        public DeathReportService(IUnitOfWork context, ILogger<DeathReportService> logger, IMapper mapper, IBurialSiteService burialSiteService)
        {
            _context = context ?? throw new ArgumentNullException(nameof(context));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
            _mapper = mapper ?? throw new ArgumentNullException(nameof(mapper));
            _burialSiteService = burialSiteService ?? throw new ArgumentNullException(nameof(burialSiteService));
        }

        /// <summary>
        /// Asynchronously adds a new Death-Report to the database.
        /// </summary>
        /// <param name="deathReportViewModel">The view model containing the Death-Report details to add.</param>
        /// <returns>A <see cref="ValidationResponse"/> indicating success or containing an error message if the operation fails.</returns>
        /// <exception cref="Exception">Thrown if an unexpected error occurs during the operation.</exception>
        public async Task<ValidationResponse> AddDeathReportAsync(DeathReportViewModel deathReportViewModel)
        {
            if (await DeathReportExistsAsync(deathReportViewModel.CommunityMemberId, deathReportViewModel.DateOfDeath))
            {
                const string errorMessage = "A death report for this community member on the specified date already exists.";
                _logger.LogWarning(errorMessage);
                return new ValidationResponse(errorMessage);
            }

            try
            {
                var deathReportId = Guid.NewGuid();
                var deathReport = CreateDeathReportEntity(deathReportViewModel, deathReportId);

                await _context.DeathReport.CreateEntityAsync(deathReport);
                var saveResult = await _context.SaveChangesAsync();

                _logger.LogInformation("Successfully created death report with ID {DeathReportId}", deathReportId);

                // Update burial site status (if applicable) and keep reference to the burial site
                BurialSiteViewModel? burialSite = null;
                if (deathReportViewModel.BurialSiteId.HasValue)
                {
                    burialSite = await GetBurialSiteAsync(deathReportViewModel.BurialSiteId.Value);
                    burialSite.BurialPlotStatus = eBurialPlotStatus.Reserved;
                    await _burialSiteService.UpdateBurialSiteAsync(burialSite);
                }

                if (saveResult.IsError)
                {
                    // Compensating action: revert burial site status if it was updated
                    if (burialSite != null)
                    {
                        try
                        {
                            // Reuse the existing burialSite instance to avoid tracking conflicts
                            burialSite.BurialPlotStatus = eBurialPlotStatus.Available;
                            await _burialSiteService.UpdateBurialSiteAsync(burialSite);
                            await _context.SaveChangesAsync();
                        }
                        catch (Exception revertEx)
                        {
                            _logger.LogError(revertEx, "Failed to revert burial site status for ID {BurialSiteId}", deathReportViewModel.BurialSiteId);
                        }
                    }

                    const string errorMessage = "Failed to save death report.";
                    _logger.LogError(errorMessage);
                    return new ValidationResponse(errorMessage);
                }


                return new ValidationResponse();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to create death report for community member ID {CommunityMemberId}", deathReportViewModel.CommunityMemberId);
                return new ValidationResponse("An error occurred while creating the death report.");
            }
        }
    
        /// <summary>
        /// Asynchronously deletes a Death-Report from the database.
        /// </summary>
        /// <param name="deathReportViewModel">The view model containing the Death-Report details, including the ID of the Death-Report to delete.</param>
        /// <returns>A <see cref="ValidationResponse"/> indicating success or containing an error message if the operation fails.</returns>
        /// <exception cref="Exception">Thrown if an unexpected error occurs during the operation.</exception>
        public async Task<ValidationResponse> DeleteDeathReportAsync(DeathReportViewModel deathReportViewModel)
        {
            Guard.AgainstNull(deathReportViewModel, nameof(deathReportViewModel));
            Guard.AgainstEmptyGuid(deathReportViewModel.Id, nameof(deathReportViewModel.Id));

            try
            {
                var deathReport = await _context.DeathReport.GetEntityAsync<DeathReport>(dr => dr.Id == deathReportViewModel.Id);

                Guard.AgainstNull(deathReport, nameof(deathReport));

                await _context.DeathReport.DeleteEntityAsync(deathReport);
                var saveResult = await _context.SaveChangesAsync();

                if (!saveResult.IsError)
                {
                    return new ValidationResponse();
                }
                else
                {
                    string errorMessage = "Failed to delete the Death-Report";
                    _logger.LogError(errorMessage);
                    return new ValidationResponse(errorMessage);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "An error occurred while deleting the Death-Report");
                return new ValidationResponse("An error occurred while deleting the Death-Report");
            }
        }

        /// <summary>
        /// Asynchronously retrieves all Death-Report from the database.
        /// </summary>
        /// <returns>An <see cref="IEnumerable{DeathReportViewModel}"/> containing all Death-Report, or an empty collection if none are found.</returns>
        /// <exception cref="Exception">Thrown if an unexpected error occurs during the retrieval process.</exception>
        public async Task<IEnumerable<DeathReportViewModel>> GetAllDeathReportsAsync()
        {
            try
            {
                var deathReports = await _context.DeathReport.GetAllAsync<DeathReport>();

                if (deathReports == null || !deathReports.Any())
                {
                    _logger.LogInformation("No death-reports found");
                    return Enumerable.Empty<DeathReportViewModel>();
                }

                return _mapper.Map<IEnumerable<DeathReportViewModel>>(deathReports);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "An error occurred while retrieving death-reports");
                throw;
            }
        }

        /// <summary>
        /// Asynchronously retrieves a Death-Report by its unique identifier.
        /// </summary>
        /// <param name="id">The unique identifier of the Death-Report to retrieve.</param>
        /// <returns>A <see cref="DeathReportViewModel"/> representing the Death-Report, or null if not found.</returns>
        /// <exception cref="Exception">Thrown if an unexpected error occurs during the retrieval process.</exception>
        public async Task<DeathReportViewModel> GetDeathReportByIdAsync(Guid id)
        {
            Guard.AgainstEmptyGuid(id, nameof(id));

            try
            {
                var deathReport = await _context.DeathReport.GetEntityAsync<DeathReport>(dr => dr.Id == id);
                Guard.AgainstNull(deathReport, nameof(deathReport));

                return _mapper.Map<DeathReportViewModel>(deathReport);

            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "An error occurred while retrieving the Death-Report");
                throw;
            }
        }

        /// <summary>
        /// Asynchronously retrieves a Death-Report by its the community-member identifier.
        /// </summary>
        /// <param name="communityMemberId">The unique community-member identifier of the Death-Report to retrieve.</param>
        /// <returns>A <see cref="DeathReportViewModel"/> representing the Death-Report, or null if not found.</returns>
        /// <exception cref="Exception">Thrown if an unexpected error occurs during the retrieval process.</exception>
        public async Task<DeathReportViewModel> GetDeathReportByCommunityMemberIdAsync(Guid communityMemberId)
        {
            Guard.AgainstEmptyGuid(communityMemberId, nameof(communityMemberId));

            try
            {
                var deathReport = await _context.DeathReport.GetEntityAsync<DeathReport>(dr => dr.CommunityMemberId == communityMemberId, includes: "CommunityMember,BurialRecord");
                Guard.AgainstNull(deathReport, nameof(deathReport));

                return _mapper.Map<DeathReportViewModel>(deathReport);

            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "An error occurred while retrieving the Death-Report");
                throw;
            }
        }

        /// <summary>
        /// Asynchronously updates an existing  Death-Report in the database.
        /// </summary>
        /// <param name="deathReportViewModel">The view model containing the updated  Death-Report details.</param>
        /// <returns>A <see cref="ValidationResponse"/> indicating success or containing an error message if the operation fails.</returns>
        /// <exception cref="Exception">Thrown if an unexpected error occurs during the operation.</exception>
        public async Task<ValidationResponse> UpdateDeathReportAsync(DeathReportViewModel deathReportViewModel)
        {
            Guard.AgainstNull(deathReportViewModel, nameof(deathReportViewModel));
            Guard.AgainstEmptyGuid(deathReportViewModel.Id, nameof(deathReportViewModel.Id));

            try
            {
                var existingDeathReports = await _context.BurialSite.GetEntityAsync<BurialSite>(c => c.Id == deathReportViewModel.Id);

                Guard.AgainstNull(existingDeathReports, nameof(existingDeathReports));

                _mapper.Map(deathReportViewModel, existingDeathReports);
                await _context.BurialSite.UpdateEntityAsync(existingDeathReports);
                var saveResult = await _context.SaveChangesAsync();

                if (!saveResult.IsError)
                {
                    return new ValidationResponse();
                }
                else
                {
                    string errorMessage = "Failed to update the Death-Report";
                    _logger.LogError(errorMessage);
                    return new ValidationResponse(errorMessage);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "An error occurred while updating the Death-Report");
                return new ValidationResponse("An error occurred while updating the Death-Report");
            }
        }

        /// <summary>
        /// Asynchronously retrieves a burial site by its ID using a no-tracking query to avoid change tracking conflicts.
        /// </summary>
        /// <param name="id">The unique identifier of the burial site.</param>
        /// <returns>A <see cref="BurialSiteViewModel"/> representing the burial site.</returns>
        /// <exception cref="ArgumentException">Thrown when the ID is empty.</exception>
        /// <exception cref="EntityNotFoundException">Thrown when the burial site is not found.</exception>
        private async Task<BurialSiteViewModel> GetBurialSiteAsync(Guid id)
        {
            if (id == Guid.Empty)
            {
                throw new ArgumentException("Burial site ID cannot be empty.", nameof(id));
            }

            try
            {
                var burialSite = await _burialSiteService.GetBurialSiteByIdAsync(id);
                if (burialSite == null)
                {
                    _logger.LogWarning("Burial site with ID {BurialSiteId} not found.", id);
                    throw new EntityNotFoundException($"Burial site with ID {id} not found.");
                }

                return burialSite;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error retrieving burial site with ID {BurialSiteId}", id);
                throw;
            }
        }

        /// <summary>
        /// Checks if a death report already exists for the given community member and date.
        /// </summary>
        /// <param name="communityMemberId">The ID of the community member.</param>
        /// <param name="dateOfDeath">The date of death.</param>
        /// <returns>True if a death report exists, false otherwise.</returns>
        private async Task<bool> DeathReportExistsAsync(Guid communityMemberId, DateTime dateOfDeath)
        {
            return await _context.DeathReport
                .DoesEntityExistAsync<DeathReport>(dr =>
                    dr.CommunityMemberId == communityMemberId &&
                    dr.DateOfDeath.Date == dateOfDeath.Date);
        }

        /// <summary>
        /// Creates a new death report entity from the provided view model.
        /// </summary>
        /// <param name="viewModel">The death report view model.</param>
        /// <param name="deathReportId">The ID for the new death report.</param>
        /// <returns>A configured <see cref="DeathReport"/> entity.</returns>
        private DeathReport CreateDeathReportEntity(DeathReportViewModel viewModel, Guid deathReportId)
        {
            return new DeathReport
            {
                Id = deathReportId,
                DateOfDeath = viewModel.DateOfDeath,
                CommunityMemberId = viewModel.CommunityMemberId,
                CommunityMember = viewModel.CommunityMember,
                Name = "DeathReport",
                Notes = viewModel.Notes,
                BurialRecord = new BurialRecord
                {
                    Id = Guid.NewGuid(),
                    DeathReportId = deathReportId,
                    BurialDate = viewModel.BurialDate,
                    CeremonyDetails = viewModel.CeremonyDetails,
                    BurialPreference = viewModel.BurialPreference,
                    BurialSite = viewModel.BurialSite,
                    BurialSiteId = viewModel.BurialSiteId,
                    BurialType = viewModel.BurialType,
                    Name = "BurialRecord",
                    ServiceProviders = viewModel.ServiceProviders,
                    ServiceProvidersId = viewModel.ServiceProvidersId,
                    DeathReport = viewModel.DeathReport
                }
            };
        }

        /// <summary>
        /// Validates the death report view model.
        /// </summary>
        /// <param name="viewModel">The view model to validate.</param>
        /// <exception cref="ArgumentException">Thrown when validation fails.</exception>
        private void ValidateDeathReportViewModel(DeathReportViewModel viewModel)
        {
            if (viewModel.CommunityMemberId == Guid.Empty)
                throw new ArgumentException("Community member ID cannot be empty.", nameof(viewModel.CommunityMemberId));

            if (viewModel.DateOfDeath == default)
                throw new ArgumentException("Date of death must be specified.", nameof(viewModel.DateOfDeath));

            if (viewModel.BurialSiteId.HasValue && viewModel.BurialSiteId == Guid.Empty)
                throw new ArgumentException("Burial site ID cannot be empty when specified.", nameof(viewModel.BurialSiteId));
        }
    }

}

