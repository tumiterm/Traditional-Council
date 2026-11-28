// <copyright file="CommunityMemberLevyService.cs" company="Forek ICT Services">
//     Copyright © Forek ICT Services.
// </copyright>
// Created By:      Itumeleng Oliphant - (on DESKTOP-72504AI)
// Created Date:    23/06/2025 02:16 AM
// Purpose:         Defines the CommunityMemberLevyService.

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
using System.Threading;
using System.Threading.Tasks;
#endregion

namespace ForekBase.Application.Service.Finance
{
    public class CommunityMemberLevyService : ICommunityMemberLevyService
    {
        #region Private Fields
        private readonly IUnitOfWork _context;
        private readonly ILogger<CommunityMemberLevyService> _logger;
        private readonly ICommunityMembersService _communityMembersService;
        private readonly IMapper _mapper;
        #endregion

        /// <summary>
        /// Initializes a new instance of the <see cref="CommunityMemberLevyService"/> class.
        /// </summary>
        /// <param name="context">The database context.</param>
        /// <param name="logger">The logger instance.</param>
        /// <param name="mapper">The auto mapper instance.</param>
        public CommunityMemberLevyService(IUnitOfWork context, ILogger<CommunityMemberLevyService> logger, IMapper mapper, ICommunityMembersService communityMembersService)
        {
            _context = context ?? throw new ArgumentNullException(nameof(context));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
            _mapper = mapper ?? throw new ArgumentNullException(nameof(mapper));
            _communityMembersService = communityMembersService ?? throw new ArgumentNullException(nameof(communityMembersService));

        }

        /// <summary>
        /// Asynchronously adds a new CommunityMemberLevy to the database.
        /// </summary>
        /// <param name="communityMemberLevyViewModel">The view model containing the CommunityMemberLevy details to add.</param>
        /// <returns>A <see cref="ValidationResponse"/> indicating success or containing an error message if the operation fails.</returns>
        /// <exception cref="Exception">Thrown if an unexpected error occurs during the operation.</exception>
        public async Task<ValidationResponse> AddCommunityMemberLevyAsync(CommunityMemberLevyViewModel communityMemberLevyViewModel)
        {
            Guard.AgainstNull(communityMemberLevyViewModel, nameof(communityMemberLevyViewModel));

            if (communityMemberLevyViewModel.CommunityMemberId == Guid.Empty ||
                communityMemberLevyViewModel.LevyId == Guid.Empty)
            {
                return new ValidationResponse("A community member and a levy must both be selected.");
            }

            // The duplicate check used to be on Id, which for a new assignment is either
            // empty or freshly generated -- so it never matched and the same levy could be
            // assigned to the same member repeatedly. What must be unique is the
            // outstanding assignment of a levy to a member.
            var alreadyAssigned = await _context.CommunityMemberLevy.DoesEntityExistAsync<CommunityMemberLevy>(
                cml => cml.CommunityMemberId == communityMemberLevyViewModel.CommunityMemberId &&
                       cml.LevyId == communityMemberLevyViewModel.LevyId &&
                       !cml.IsPaid);

            if (alreadyAssigned)
            {
                const string errorMessage = "That member already has an unpaid assignment of this levy.";
                _logger.LogInformation(errorMessage);
                return new ValidationResponse(errorMessage);
            }

            try
            {
                var communityMemberLevy = _mapper.Map<CommunityMemberLevy>(communityMemberLevyViewModel);

                var results = await _context.CommunityMemberLevy.CreateEntityAsync(communityMemberLevy);

                var saveResult = await _context.SaveChangesAsync();

                if (!saveResult.IsError)
                {
                    return new ValidationResponse();
                }
                else
                {
                    string errorMessage = "Failed to save the CommunityMemberLevy";
                    _logger.LogError(errorMessage);
                    return new ValidationResponse(errorMessage);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "An error occurred while adding the CommunityMemberLevy.");
                return new ValidationResponse("An unexpected error occurred while processing the request.");
            }
        }

        /// <summary>
        /// Asynchronously deletes an CommunityMemberLevy from the database.
        /// </summary>
        /// <param name="communityMemberLevyViewModel">The view model containing the CommunityMemberLevy details, including the ID of the CommunityMemberLevy to delete.</param>
        /// <returns>A <see cref="ValidationResponse"/> indicating success or containing an error message if the operation fails.</returns>
        /// <exception cref="Exception">Thrown if an unexpected error occurs during the operation.</exception>
        public async Task<ValidationResponse> DeleteCommunityMemberLevyAsync(CommunityMemberLevyViewModel communityMemberLevyViewModel)
        {
            Guard.AgainstNull(communityMemberLevyViewModel, nameof(communityMemberLevyViewModel));

            Guard.AgainstEmptyGuid(communityMemberLevyViewModel.Id, nameof(communityMemberLevyViewModel.Id));

            try
            {
                var communityMemberLevy = await _context.CommunityMemberLevy.GetEntityAsync<CommunityMemberLevy>(cml => cml.Id == communityMemberLevyViewModel.Id);

                if (communityMemberLevy == null)
                {
                    string errorMessage = "CommunityMemberLevy not found";
                    _logger.LogError(errorMessage);
                    return new ValidationResponse(errorMessage);
                }

                await _context.CommunityMemberLevy.DeleteEntityAsync(communityMemberLevy);
                var saveResult = await _context.SaveChangesAsync();

                if (!saveResult.IsError)
                {
                    return new ValidationResponse();
                }
                else
                {
                    string errorMessage = "Failed to delete the CommunityMemberLevy";
                    _logger.LogError(errorMessage);
                    return new ValidationResponse(errorMessage);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "An error occurred while deleting the CommunityMemberLevy");
                return new ValidationResponse("An error occurred while deleting the CommunityMemberLevy");
            }
        }

        /// <summary>
        /// Asynchronously retrieves all CommunityMemberLevy from the database.
        /// </summary>
        /// <returns>An <see cref="IEnumerable{CommunityMemberLevy}"/> containing all CommunityMemberLevy, or an empty collection if none are found.</returns>
        /// <exception cref="Exception">Thrown if an unexpected error occurs during the retrieval process.</exception>
        public async Task<IEnumerable<CommunityMemberLevyViewModel>> GetAllCommunityMemberLevysAsync()
        {
            try
            {
                var initiationSchools = await _context.CommunityMemberLevy.GetAllAsync<CommunityMemberLevy>(includes: "CommunityMember.ContactDetails,Levy");

                if (initiationSchools == null || !initiationSchools.Any())
                {
                    _logger.LogInformation("No CommunityMemberLevy found");
                    return Enumerable.Empty<CommunityMemberLevyViewModel>();
                }

                return _mapper.Map<IEnumerable<CommunityMemberLevyViewModel>>(initiationSchools);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "An error occurred while retrieving CommunityMemberLevy...");
                throw;
            }
        }

        /// <summary>
        /// Retrieves the unpaid levies assigned to one community member.
        /// </summary>
        /// <param name="communityMemberId">The member whose outstanding levies to return.</param>
        /// <param name="cancellationToken">A token to observe while querying.</param>
        public async Task<IEnumerable<CommunityMemberLevyViewModel>> GetUnpaidLeviesByMemberAsync(
            Guid communityMemberId,
            CancellationToken cancellationToken = default)
        {
            if (communityMemberId == Guid.Empty)
            {
                return Enumerable.Empty<CommunityMemberLevyViewModel>();
            }

            try
            {
                var levies = await _context.CommunityMemberLevy.GetAllAsync<CommunityMemberLevy>(
                    filter: cml => cml.CommunityMemberId == communityMemberId && !cml.IsPaid,
                    sort: q => q.OrderBy(cml => cml.DueDate),
                    includes: "Levy",
                    cancellationToken: cancellationToken);

                return levies == null
                    ? Enumerable.Empty<CommunityMemberLevyViewModel>()
                    : _mapper.Map<List<CommunityMemberLevyViewModel>>(levies);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to retrieve unpaid levies for member {MemberId}.", communityMemberId);
                return Enumerable.Empty<CommunityMemberLevyViewModel>();
            }
        }

        /// <summary>
        /// Asynchronously retrieves a CommunityMemberLevy by its unique identifier.
        /// </summary>
        /// <param name="Id">The unique identifier of the CommunityMemberLevy to retrieve.</param>
        /// <returns>A <see cref="PaymentViewModel"/> representing the CommunityMemberLevy, or null if not found.</returns>
        /// <exception cref="Exception">Thrown if an unexpected error occurs during the retrieval process.</exception>
        public async Task<CommunityMemberLevyViewModel> GetCommunityMemberLevyByIdAsync(Guid Id)
        {
            Guard.AgainstEmptyGuid(Id, nameof(Id));

            try
            {
                var initationSchool = await _context.CommunityMemberLevy.GetEntityAsync<CommunityMemberLevy>(cml => cml.Id == Id, includes: "CommunityMember.ContactDetails,Levy");

                Guard.AgainstNull(initationSchool, nameof(initationSchool));

                return _mapper.Map<CommunityMemberLevyViewModel>(initationSchool);

            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "An error occurred while retrieving the communityMemberLevy");
                throw;
            }
        }

        /// <summary>
        /// Asynchronously updates an existing CommunityMemberLevy in the database.
        /// </summary>
        /// <param name="communityMemberLevyViewModel">The view model containing the updated CommunityMemberLevy details.</param>
        /// <returns>A <see cref="ValidationResponse"/> indicating success or containing an error message if the operation fails.</returns>
        /// <exception cref="Exception">Thrown if an unexpected error occurs during the operation.</exception>
        public async Task<ValidationResponse> UpdateCommunityMemberLevyAsync(CommunityMemberLevyViewModel communityMemberLevyViewModel)
        {
            Guard.AgainstNull(communityMemberLevyViewModel, nameof(communityMemberLevyViewModel));

            Guard.AgainstEmptyGuid(communityMemberLevyViewModel.Id, nameof(communityMemberLevyViewModel.Id));

            try
            {
                // Was "cml => cml.Id == cml.Id", which is always true, so this loaded
                // whichever assignment the database returned first. Combined with the
                // payment flow calling this to mark a levy paid, that could settle the
                // wrong member's levy.
                var existingLevy = await _context.CommunityMemberLevy.GetEntityAsync<CommunityMemberLevy>(
                    cml => cml.Id == communityMemberLevyViewModel.Id, asNoTracking: false);

                if (existingLevy == null)
                {
                    _logger.LogWarning(
                        "Update failed: community member levy {Id} not found.", communityMemberLevyViewModel.Id);
                    return new ValidationResponse("Community member levy not found.");
                }

                // Only the mutable fields. Mapping the whole view model also copied its
                // CommunityMember and Levy entities onto the tracked row, marking those
                // unrelated records as modified.
                existingLevy.DueDate = communityMemberLevyViewModel.DueDate;
                existingLevy.IsPaid = communityMemberLevyViewModel.IsPaid;
                existingLevy.PaidDate = communityMemberLevyViewModel.PaidDate;
                existingLevy.ModifiedOn = DateTime.UtcNow;

                // Was routed through _context.ServiceProvider -- the service-provider
                // repository -- to update a levy. It only worked because the generic
                // methods resolve the set from their own type parameter.
                var saveResult = await _context.SaveChangesAsync();

                if (!saveResult.IsError)
                {
                    return new ValidationResponse();
                }
                else
                {
                    string errorMessage = "Failed to update the CommunityMemberLevy";
                    _logger.LogError(errorMessage);
                    return new ValidationResponse(errorMessage);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "An error occurred while updating the CommunityMemberLevy");
                return new ValidationResponse("An error occurred while updating the CommunityMemberLevy");
            }
        }
    }
}
