// <copyright file="CommunityMemberOpportunityService.cs" company="Forek ICT Services">
//     Copyright © Forek ICT Services.
// </copyright>
// Created By:      Itumeleng Oliphant - (on DESKTOP-72504AI)
// Created Date:    11/Jun/2025 13:45 PM
// Purpose:         Defines the CommunityMemberOpportunityService.

#region Usings
using AutoMapper;
using ForekBase.Application.Common.Interfaces;
using ForekBase.Domain.Entities;
using ForekBase.Domain.Entities.Common;
using ForekBase.Domain.Entities.ViewModels.Projects;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
#endregion

namespace ForekBase.Application.Service.Projects
{
    /// <summary>
    /// Service responsible for managing project community member-opportunities operations.
    /// </summary>
    public class CommunityMemberOpportunityService : ICommunityMemberOpportunityService
    {
        #region Private Fields
        private readonly IUnitOfWork _context;
        private readonly ILogger<ProjectSubcontractorService> _logger;
        private readonly IMapper _mapper;
        #endregion

        /// <summary>
        /// Initializes a new instance of the <see cref="CommunityMemberOpportunityService"/> class.
        /// </summary>
        /// <param name="context">The database context.</param>
        /// <param name="logger">The logger instance.</param>
        /// <param name="mapper">The auto mapper instance.</param>
        public CommunityMemberOpportunityService(IUnitOfWork context, ILogger<ProjectSubcontractorService> logger, IMapper mapper)
        {
            _context = context ?? throw new ArgumentNullException(nameof(context));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
            _mapper = mapper ?? throw new ArgumentNullException(nameof(mapper));
        }

        /// <summary>
        /// Asynchronously adds a new community member-opportunities to the database.
        /// </summary>
        /// <param name="communityMemberOpportunityViewModel">The view model containing the community member-opportunities details to add.</param>
        /// <returns>A <see cref="ValidationResponse"/> indicating success or containing an error message if the operation fails.</returns>
        /// <exception cref="Exception">Thrown if an unexpected error occurs during the operation.</exception>
        public async Task<ValidationResponse> AddCommunityMemberOpportunityAsync(CommunityMemberOpportunityViewModel communityMemberOpportunityViewModel)
        {
            if (communityMemberOpportunityViewModel == null)
            {
                string errorMessage = string.Format("Input data is null");
                _logger.LogError(errorMessage);
                return new ValidationResponse(errorMessage);
            }

            var exists = await _context.CommunityMemberOpportunity.DoesEntityExistAsync<CommunityMemberOpportunity>(co => co.Id == communityMemberOpportunityViewModel.Id && co.CommunityMemberId == communityMemberOpportunityViewModel.CommunityMemberId);

            if (exists)
            {
                string errorMessage = "member is already involved and assigned to this project";
                _logger.LogError(errorMessage);
                return new ValidationResponse(errorMessage);
            }

            try
            {
                var communityMemberOpportunity = _mapper.Map<CommunityMemberOpportunity>(communityMemberOpportunityViewModel);
                communityMemberOpportunity.Id = Guid.NewGuid();

                await _context.ProjectSubcontractor.CreateEntityAsync(communityMemberOpportunity);

                var validationResponse = await _context.SaveChangesAsync();

                if (!validationResponse.IsError)
                {
                    return new ValidationResponse();
                }
                else
                {
                    string errorMessage = "Failed to save member-opportunity assignment";
                    _logger.LogError(errorMessage);
                    return new ValidationResponse(errorMessage);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "An error occurred while assigning the member an opportunity");
                return new ValidationResponse("An error occurred while assigning the member an opportunity");
            }
        }

        /// <summary>
        /// Asynchronously deletes a communityMemberOpportunity from the database.
        /// </summary>
        /// <param name="communityMemberOpportunityViewModel">The view model containing the communityMemberOpportuty details, including the ID of the communityMemberOpportunity to delete.</param>
        /// <returns>A <see cref="ValidationResponse"/> indicating success or containing an error message if the operation fails.</returns>
        /// <exception cref="Exception">Thrown if an unexpected error occurs during the operation.</exception>
        public async Task<ValidationResponse> DeleteCommunityMemberOpportunityAsync(CommunityMemberOpportunityViewModel communityMemberOpportunityViewModel)
        {
            if (communityMemberOpportunityViewModel == null)
            {
                string errorMessage = string.Format("Input data is null");
                _logger.LogError(errorMessage);
                return new ValidationResponse(errorMessage);
            }

            if (communityMemberOpportunityViewModel.Id == Guid.Empty)
            {
                string errorMessage = "Invalid communityMemberOpportunity ID";
                _logger.LogError(errorMessage);
                return new ValidationResponse(errorMessage);
            }

            try
            {
                var communityMemberOpportunity = await _context.CommunityMemberOpportunity.GetEntityAsync<CommunityMemberOpportunity>(psc => psc.Id == communityMemberOpportunityViewModel.Id);

                if (communityMemberOpportunity == null)
                {
                    string errorMessage = "communityMemberOpportunity not found";
                    _logger.LogError(errorMessage);
                    return new ValidationResponse(errorMessage);
                }

                await _context.CommunityMemberOpportunity.DeleteEntityAsync(communityMemberOpportunity);
                var saveResult = await _context.SaveChangesAsync();

                if (!saveResult.IsError)
                {
                    return new ValidationResponse();
                }
                else
                {
                    string errorMessage = "Failed to delete the communityMemberOpportunity";
                    _logger.LogError(errorMessage);
                    return new ValidationResponse(errorMessage);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "An error occurred while deleting the communityMemberOpportunity");
                return new ValidationResponse("An error occurred while deleting the communityMemberOpportunity");
            }
        }

        /// <summary>
        /// Asynchronously retrieves all community-members opportunities from the database.
        /// </summary>
        /// <returns>An <see cref="IEnumerable{CommunityMemberOpportunityViewModel}"/> containing all community-members opportunities, or an empty collection if none are found.</returns>
        /// <exception cref="Exception">Thrown if an unexpected error occurs during the retrieval process.</exception>
        public async Task<IEnumerable<CommunityMemberOpportunityViewModel>> GetAllCommunityMembersOpportunitysAsync()
        {
            try
            {
                var communityMembersOpportunities = await _context.CommunityMemberOpportunity.GetAllAsync<CommunityMemberOpportunity>(includes: "CommunityMember,Opportunity");

                if (communityMembersOpportunities == null || !communityMembersOpportunities.Any())
                {
                    _logger.LogInformation("No projectSubcontractors found");
                    return Enumerable.Empty<CommunityMemberOpportunityViewModel>();
                }

                return _mapper.Map<IEnumerable<CommunityMemberOpportunityViewModel>>(communityMembersOpportunities);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "An error occurred while retrieving projectSubcontractors");
                throw;
            }
        }

        /// <summary>
        /// Asynchronously retrieves a community-members opportunities by its unique identifier.
        /// </summary>
        /// <param name="id">The unique identifier of the community-members opportunities to retrieve.</param>
        /// <returns>A <see cref="CommunityMemberOpportunityViewModel"/> representing the community-members opportunities, or null if not found.</returns>
        /// <exception cref="Exception">Thrown if an unexpected error occurs during the retrieval process.</exception>
        public async Task<CommunityMemberOpportunityViewModel> GetCommunityMemberOpportunityByIdAsync(Guid id)
        {
            if (id == Guid.Empty)
            {
                string errorMessage = "Invalid community-members opportunities ID";
                _logger.LogError(errorMessage);
                return null;
            }

            try
            {
                var communityMemberOpportunity = await _context.CommunityMemberOpportunity.GetEntityAsync<CommunityMemberOpportunity>(cmo => cmo.Id == id);

                if (communityMemberOpportunity == null)
                {
                    _logger.LogInformation("community-members opportunities not found for ID: {Id}", id);
                    return null;
                }

                return _mapper.Map<CommunityMemberOpportunityViewModel>(communityMemberOpportunity);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "An error occurred while retrieving the community-members opportunities");
                throw;
            }
        }

        /// <summary>
        /// Asynchronously updates an existing community-members opportunities in the database.
        /// </summary>
        /// <param name="communityMemberOpportunityViewModel">The view model containing the updated community-members opportunities details.</param>
        /// <returns>A <see cref="ValidationResponse"/> indicating success or containing an error message if the operation fails.</returns>
        /// <exception cref="Exception">Thrown if an unexpected error occurs during the operation.</exception>
        public async Task<ValidationResponse> UpdateCommunityMemberOpportunityAsync(CommunityMemberOpportunityViewModel communityMemberOpportunityViewModel)
        {
            if (communityMemberOpportunityViewModel == null)
            {
                string errorMessage = "Input data is null";
                _logger.LogError(errorMessage);
                return new ValidationResponse(errorMessage);
            }

            if (communityMemberOpportunityViewModel.Id == Guid.Empty)
            {
                string errorMessage = "Invalid community-members opportunity ID";
                _logger.LogError(errorMessage);
                return new ValidationResponse(errorMessage);
            }

            try
            {

                var communityMemberOpportunity = await _context.CommunityMemberOpportunity.GetEntityAsync<CommunityMemberOpportunity>(cmo => cmo.Id == communityMemberOpportunityViewModel.Id);

                if (communityMemberOpportunity == null)
                {
                    string errorMessage = "community-members opportunity not found";
                    _logger.LogError(errorMessage);
                    return new ValidationResponse(errorMessage);
                }

                _mapper.Map(communityMemberOpportunityViewModel, communityMemberOpportunity);
                await _context.ProjectSubcontractor.UpdateEntityAsync(communityMemberOpportunity);
                var saveResult = await _context.SaveChangesAsync();

                if (!saveResult.IsError)
                {
                    return new ValidationResponse();
                }
                else
                {
                    string errorMessage = string.Format("Failed to update the community-members opportunity");
                    _logger.LogError(errorMessage);
                    return new ValidationResponse(errorMessage);
                }
            }
            catch (Exception ex)
            {
                string errorMessage = string.Format("An error occurred while updating the community-members opportunity");
                _logger.LogError(ex, errorMessage);
                return new ValidationResponse(errorMessage);
            }
        }

        public async Task<List<CommunityMemberOpportunityViewModel>> GetOpportunityByCommunityMemberIdAsync(Guid id)
        {

            if (id == Guid.Empty)
            {
                string errorMessage = "Invalid community-members opportunities ID";
                _logger.LogError(errorMessage);
                return null;
            }

            try
            {
                var communityMemberOpportunity = await _context.CommunityMemberOpportunity.GetAllAsync<CommunityMemberOpportunity>(cmo => cmo.CommunityMemberId == id, includes: "CommunityMember,Opportunity");

                if (communityMemberOpportunity == null)
                {
                    _logger.LogInformation("community-members opportunities not found for ID: {Id}", id);
                    return null;
                }

                var list = _mapper.Map<IEnumerable<CommunityMemberOpportunityViewModel>>(communityMemberOpportunity);

                return list.ToList();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "An error occurred while retrieving the community-members opportunities");
                throw;
            }
        }
    }
}
