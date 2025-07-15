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
        private readonly ILogger<DeathReportService> _logger;
        private readonly IMapper _mapper;
        #endregion

        /// <summary>
        /// Initializes a new instance of the <see cref="DeathReportService"/> class.
        /// </summary>
        /// <param name="context">The database context.</param>
        /// <param name="logger">The logger instance.</param>
        /// <param name="mapper">The auto mapper instance.</param>
        public DeathReportService(IUnitOfWork context, ILogger<DeathReportService> logger, IMapper mapper)
        {
            _context = context ?? throw new ArgumentNullException(nameof(context));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
            _mapper = mapper ?? throw new ArgumentNullException(nameof(mapper));
        }

        /// <summary>
        /// Asynchronously adds a new Death-Report to the database.
        /// </summary>
        /// <param name="deathReportViewModel">The view model containing the Death-Report details to add.</param>
        /// <returns>A <see cref="ValidationResponse"/> indicating success or containing an error message if the operation fails.</returns>
        /// <exception cref="Exception">Thrown if an unexpected error occurs during the operation.</exception>
        public async Task<ValidationResponse> AddDeathReportAsync(DeathReportViewModel deathReportViewModel)
        {
            Guard.AgainstNull(deathReportViewModel, nameof(deathReportViewModel));

            var exists = await _context.DeathReport.DoesEntityExistAsync<DeathReport>(dr => dr.CommunityMemberId == deathReportViewModel.CommunityMemberId && dr.DateOfDeath == deathReportViewModel.DateOfDeath);

            if (exists)
            {
                string errorMessage = "Death-Report with this community-member already flagged";
                _logger.LogError(errorMessage);
                return new ValidationResponse(errorMessage);
            }

            try
            {
                Guid key = Guid.NewGuid();
                var deathReport = new DeathReport
                {
                    Id = key,
                    DateOfDeath = deathReportViewModel.DateOfDeath,
                    CommunityMemberId = deathReportViewModel.CommunityMemberId,
                    CommunityMember = deathReportViewModel.CommunityMember,
                    Name = "DeathReport",
                    Notes = deathReportViewModel.Notes,
                    BurialRecord = new()
                    {
                        Id = Guid.NewGuid(),
                        DeathReportId = key,
                        BurialDate = deathReportViewModel.BurialDate,
                        CeremonyDetails = deathReportViewModel.CeremonyDetails,
                        BurialPreference = deathReportViewModel.BurialPreference,
                        BurialSite = deathReportViewModel.BurialSite,   
                        BurialSiteId = deathReportViewModel.BurialSiteId,
                        BurialType = deathReportViewModel.BurialType,
                        Name = "BurialRecord",
                        ServiceProviders = deathReportViewModel.ServiceProviders,
                        ServiceProvidersId = deathReportViewModel.ServiceProvidersId,
                        DeathReport = deathReportViewModel.DeathReport,
                    }
                };

                var results = await _context.DeathReport.CreateEntityAsync(deathReport);

                var saveResult = await _context.SaveChangesAsync();

                if (!saveResult.IsError)
                {
                    return new ValidationResponse();
                }
                else
                {
                    string errorMessage = "Death-Report failed to save...";
                    _logger.LogError(errorMessage);
                    return new ValidationResponse(errorMessage);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "An error occurred while adding the Death-Report");
                return new ValidationResponse("An error occurred while adding the Death-Report");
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

    }
}
