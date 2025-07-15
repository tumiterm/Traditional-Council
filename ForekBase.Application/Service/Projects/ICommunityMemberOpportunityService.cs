// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Created By:      IF Oliphant (on IFOliphantPC)
// Created Date:    11/Jun/2025 13:34 PM
// Purpose:         Defines the ICommunityMemberOpportunityService.

#region Usings
using ForekBase.Domain.Entities.Common;
using ForekBase.Domain.Entities.ViewModels.Projects;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
#endregion

namespace ForekBase.Application.Service.Projects
{
    /// <summary>
    /// Defines the contract for community members-opportunity-related business logic operations.
    /// </summary>
    public interface ICommunityMemberOpportunityService
    {
        /// <summary>
        /// Adds a new community members-opportunity asynchronously.
        /// </summary>
        /// <param name="communityMemberOpportunityViewModel">The community members-opportunity view model containing its details to add.</param>
        /// <returns>
        /// A <see cref="ValidationResponse"/> indicating the result of the operation, including any validation errors.
        /// </returns>
        Task<ValidationResponse> AddCommunityMemberOpportunityAsync(CommunityMemberOpportunityViewModel communityMemberOpportunityViewModel);

        /// <summary>
        /// Updates an existing community members-opportunity asynchronously.
        /// </summary>
        /// <param name="communityMemberOpportunityViewModel">The community members-opportunity view model containing updated its details.</param>
        /// <returns>
        /// A <see cref="ValidationResponse"/> indicating the result of the operation, including any validation errors.
        /// </returns>
        Task<ValidationResponse> UpdateCommunityMemberOpportunityAsync(CommunityMemberOpportunityViewModel communityMemberOpportunityViewModel);

        /// <summary>
        /// Deletes an existing community members-opportunity asynchronously.
        /// </summary>
        /// <param name="communityMemberOpportunityViewModel">The community members-opportunity view model representing the community members-opportunity to delete.</param>
        /// <returns>
        /// A <see cref="ValidationResponse"/> indicating the result of the operation, including any validation errors.
        /// </returns>
        Task<ValidationResponse> DeleteCommunityMemberOpportunityAsync(CommunityMemberOpportunityViewModel communityMemberOpportunityViewModel);

        /// <summary>
        /// Retrieves all community members-opportunity asynchronously.
        /// </summary>
        /// <returns>
        /// A task that represents the asynchronous operation. The task result contains a collection of <see cref="CommunityMemberOpportunityViewModel"/>.
        /// </returns>
        Task<IEnumerable<CommunityMemberOpportunityViewModel>> GetAllCommunityMembersOpportunitysAsync();

        /// <summary>
        /// Retrieves a specific community member-opportunity by its unique identifier asynchronously.
        /// </summary>
        /// <param name="Id">The unique identifier of the community member-opportunity.</param>
        /// <returns>
        /// A task that represents the asynchronous operation. The task result contains the matching <see cref="CommunityMemberOpportunityViewModel"/>, if found.
        /// </returns>
        Task<CommunityMemberOpportunityViewModel> GetCommunityMemberOpportunityByIdAsync(Guid Id);

        /// <summary>
        /// Retrieves a specific community member-opportunity by its the community member asynchronously.
        /// </summary>
        /// <param name="Id">The unique identifier of the community member-opportunity.</param>
        /// <returns>
        /// A task that represents the asynchronous operation. The task result contains the matching <see cref="CommunityMemberOpportunityViewModel"/>, if found.
        /// </returns>
        Task<List<CommunityMemberOpportunityViewModel>> GetOpportunityByCommunityMemberIdAsync(Guid Id);
    }
}
