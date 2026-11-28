// <copyright file="levyService.cs" company="Forek ICT Services">
//     Copyright © Forek ICT Services.
// </copyright>
// Created By:      Itumeleng Oliphant - (on DESKTOP-72504AI)
// Created Date:    23/06/2025 01:45 AM
// Purpose:         Defines the levyService.

#region Usings
using AutoMapper;
using ForekBase.Application.Common.GuardClauses;
using ForekBase.Application.Common.Interfaces;
using ForekBase.Application.Service.Community;
using ForekBase.Domain.Entities.Common;
using ForekBase.Domain.Entities.Finance;
using ForekBase.Domain.Entities.ViewModels;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
#endregion

namespace ForekBase.Application.Service.Finance
{
    /// <summary>
    /// Service responsible for managing Levy operations.
    /// </summary>
    public class LevyService : ILevyService
    {
        #region Private Fields
        private readonly IUnitOfWork _context;
        private readonly ILogger<LevyService> _logger;
        private readonly ICommunityMembersService _communityMembersService;
        private readonly IMapper _mapper;
        #endregion

        /// <summary>
        /// Initializes a new instance of the <see cref="LevyService"/> class.
        /// </summary>
        /// <param name="context">The database context.</param>
        /// <param name="logger">The logger instance.</param>
        /// <param name="mapper">The auto mapper instance.</param>
        public LevyService(IUnitOfWork context, ILogger<LevyService> logger, IMapper mapper, ICommunityMembersService communityMembersService)
        {
            _context = context ?? throw new ArgumentNullException(nameof(context));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
            _mapper = mapper ?? throw new ArgumentNullException(nameof(mapper));
            _communityMembersService = communityMembersService ?? throw new ArgumentNullException(nameof(communityMembersService));

        }

        /// <summary>
        /// Asynchronously adds a new Levy to the database.
        /// </summary>
        /// <param name="levyViewModel">The view model containing the Levy details to add.</param>
        /// <returns>A <see cref="ValidationResponse"/> indicating success or containing an error message if the operation fails.</returns>
        /// <exception cref="Exception">Thrown if an unexpected error occurs during the operation.</exception>
        public async Task<ValidationResponse> AddLevyAsync(LevyViewModel levyViewModel)
        {
            Guard.AgainstNull(levyViewModel, nameof(levyViewModel));

            var exists = await _context.Levy.DoesEntityExistAsync<Levy>(l => l.Name == levyViewModel.Name && l.Amount == levyViewModel.Amount);

            if (exists)
            {
                const string errorMessage = "This levy is already registered and existing.";
                _logger.LogError(errorMessage);
                return new ValidationResponse(errorMessage);
            }

            try
            {
                var levy = _mapper.Map<Levy>(levyViewModel);

                var results = await _context.Levy.CreateEntityAsync(levy);

                var saveResult = await _context.SaveChangesAsync();

                if (!saveResult.IsError)
                {
                    return new ValidationResponse();
                }
                else
                {
                    string errorMessage = "Failed to save the Levy";
                    _logger.LogError(errorMessage);
                    return new ValidationResponse(errorMessage);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "An error occurred while adding the Levy.");
                return new ValidationResponse("An unexpected error occurred while processing the request.");
            }
        }

        /// <summary>
        /// Asynchronously deletes an Levy from the database.
        /// </summary>
        /// <param name="levyViewModel">The view model containing the Levy details, including the ID of the Levy to delete.</param>
        /// <returns>A <see cref="ValidationResponse"/> indicating success or containing an error message if the operation fails.</returns>
        /// <exception cref="Exception">Thrown if an unexpected error occurs during the operation.</exception>
        public async Task<ValidationResponse> DeleteLevyAsync(LevyViewModel levyViewModel)
        {
            Guard.AgainstNull(levyViewModel, nameof(levyViewModel));

            Guard.AgainstEmptyGuid(levyViewModel.Id, nameof(levyViewModel.Id));

            try
            {
                var levy = await _context.Levy.GetEntityAsync<Levy>(l => l.Id == levyViewModel.Id);

                if (levy == null)
                {
                    string errorMessage = "Levy not found";
                    _logger.LogError(errorMessage);
                    return new ValidationResponse(errorMessage);
                }

                await _context.Levy.DeleteEntityAsync(levy);
                var saveResult = await _context.SaveChangesAsync();

                if (!saveResult.IsError)
                {
                    return new ValidationResponse();
                }
                else
                {
                    string errorMessage = "Failed to delete the Levy";
                    _logger.LogError(errorMessage);
                    return new ValidationResponse(errorMessage);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "An error occurred while deleting the Levy");
                return new ValidationResponse("An error occurred while deleting the Levy");
            }
        }

        /// <summary>
        /// Asynchronously retrieves all levies from the database.
        /// </summary>
        /// <returns>An <see cref="IEnumerable{LevyViewModel}"/> containing all levies, or an empty collection if none are found.</returns>
        /// <exception cref="Exception">Thrown if an unexpected error occurs during the retrieval process.</exception>
        public async Task<IEnumerable<LevyViewModel>> GetAllLeviessAsync()
        {
            try
            {
                var levies = await _context.Levy.GetAllAsync<Levy>();

                if (levies == null || !levies.Any())
                {
                    _logger.LogInformation("No levies found");
                    return Enumerable.Empty<LevyViewModel>();
                }

                return _mapper.Map<IEnumerable<LevyViewModel>>(levies);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "An error occurred while retrieving levies...");
                throw;
            }
        }

        /// <summary>
        /// Asynchronously retrieves a Levy by its unique identifier.
        /// </summary>
        /// <param name="Id">The unique identifier of the Levy to retrieve.</param>
        /// <returns>A <see cref="LevyViewModel"/> representing the Levy, or null if not found.</returns>
        /// <exception cref="Exception">Thrown if an unexpected error occurs during the retrieval process.</exception>
        public async Task<LevyViewModel> GetLevyByIdAsync(Guid Id)
        {
            Guard.AgainstEmptyGuid(Id, nameof(Id));

            try
            {
                var initationSchool = await _context.Levy.GetEntityAsync<Levy>(l => l.Id == Id);

                Guard.AgainstNull(initationSchool, nameof(initationSchool));

                return _mapper.Map<LevyViewModel>(initationSchool);

            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "An error occurred while retrieving the levy");
                throw;
            }
        }

        /// <summary>
        /// Asynchronously updates an existing Levy in the database.
        /// </summary>
        /// <param name="levyViewModel">The view model containing the updated Levy details.</param>
        /// <returns>A <see cref="ValidationResponse"/> indicating success or containing an error message if the operation fails.</returns>
        /// <exception cref="Exception">Thrown if an unexpected error occurs during the operation.</exception>
        public async Task<ValidationResponse> UpdateLevyAsync(LevyViewModel levyViewModel)
        {
            Guard.AgainstNull(levyViewModel, nameof(levyViewModel));

            Guard.AgainstEmptyGuid(levyViewModel.Id, nameof(levyViewModel.Id));

            try
            {
                // Was "l => l.Id == l.Id", which is always true, so this loaded whichever
                // levy the database returned first and overwrote it.
                var existingLevy = await _context.Levy.GetEntityAsync<Levy>(
                    l => l.Id == levyViewModel.Id, asNoTracking: false);

                // The guard previously checked levyViewModel -- already known non-null --
                // while naming existingLevy, so a missing levy was never caught.
                if (existingLevy == null)
                {
                    _logger.LogWarning("Update failed: levy {LevyId} not found.", levyViewModel.Id);
                    return new ValidationResponse("Levy not found.");
                }

                _mapper.Map(levyViewModel, existingLevy);
                existingLevy.ModifiedOn = DateTime.UtcNow;

                // Tracked, so SaveChanges alone persists it; UpdateEntityAsync would
                // commit separately.
                var saveResult = await _context.SaveChangesAsync();

                if (!saveResult.IsError)
                {
                    return new ValidationResponse();
                }
                else
                {
                    string errorMessage = "Failed to update the Levy";
                    _logger.LogError(errorMessage);
                    return new ValidationResponse(errorMessage);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "An error occurred while updating the Levy");
                return new ValidationResponse("An error occurred while updating the Levy");
            }
        }
    }
}
