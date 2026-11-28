// <copyright file="ICommunityMembersService.cs" company="Forek ICT Services">
//     Copyright © Forek ICT Services.
// </copyright>
// Created By:      Itumeleng Oliphant - (on DESKTOP-72504AI)
// Created Date:    21/04/2025 17:54 PM
// Purpose:         Defines the ICommunityMembersService service

#region Usings
using ForekBase.Domain.Entities.Common;
using ForekBase.Domain.Entities.ViewModels;
using ForekBase.Domain.Entities.ViewModels.Community;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
#endregion

namespace ForekBase.Application.Service.Community
{
    /// <summary>
    /// Defines the contract for community member-related operations.
    /// </summary>
    public interface ICommunityMembersService
    {
        /// <summary>
        /// Adds a new community member to the system.
        /// </summary>
        Task<ValidationResponse> AddCommunityMemberAsync(CommunityMemberViewModel request);

        /// <summary>
        /// Retrieves all community members with their related details.
        /// </summary>
        /// <returns>A collection of community member view models.</returns>
        Task<IEnumerable<CommunityMemberViewModel>> GetAllCommunityMembersAsync();

        /// <summary>
        /// Retrieves one page of living community members, optionally filtered by a search term.
        /// </summary>
        /// <param name="pageNumber">The 1-based page number.</param>
        /// <param name="pageSize">The page size; clamped to a sane maximum.</param>
        /// <param name="searchTerm">Optional text matched against name, surname and ID number.</param>
        /// <param name="cancellationToken">A token to observe while querying.</param>
        /// <returns>The requested page together with its paging metadata.</returns>
        /// <remarks>
        /// Prefer this over <see cref="GetAllCommunityMembersAsync"/> for list screens.
        /// The unpaged call loads every living member with five eager includes.
        /// </remarks>
        Task<PagedResult<CommunityMemberViewModel>> GetCommunityMembersPagedAsync(
            int pageNumber = 1,
            int pageSize = PagedResult<CommunityMemberViewModel>.DefaultPageSize,
            string searchTerm = null,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Retrieves a community member by their unique identifier.
        /// </summary>
        /// <param name="id">The unique identifier of the community member.</param>
        /// <returns>The community member view model if found; otherwise, null.</returns>
        Task<CommunityMemberViewModel> GetCommunityMemberByIdAsync(Guid id);

        /// <summary>
        /// Retrieves a specific community member by their ID number.
        /// </summary>
        Task<CommunityMemberViewModel> GetCommunityMemberByIdNumberAsync(string idNumber);

        /// <summary>
        /// Deletes a community member from the system.
        /// </summary>
        Task<bool> DeleteCommunityMemberAsync(Guid id);

        /// <summary>
        /// Updates an existing community member asynchronously.
        /// </summary>
        /// <param name="communityMemberViewModel">The community member view model containing updated community member details.</param>
        /// <returns>
        /// A <see cref="ValidationResponse"/> indicating the result of the operation, including any validation errors.
        /// </returns>
        Task<ValidationResponse> UpdateCommunityMemberAsync(CommunityMemberViewModel communityMemberViewModel);

        /// <summary>
        /// Asynchronously retrieves a collection of all contact information.
        /// </summary>
        /// <returns>
        /// A task that represents the asynchronous operation. The task result contains a collection of <see cref="ContactViewModel"/> instances.
        /// </returns>
        Task<ICollection<ContactViewModel>> GetAllContactInfoAsync();

        /// <summary>
        /// Retrieves a simplified list of community members for dropdown usage.
        /// </summary>
        Task<IEnumerable<SelectViewModel>> GetCommunityMembersForSelectAsync(CancellationToken cancellationToken = default);

        /// <summary>
        /// Retrieves a collection of community members with partial information.
        /// </summary>
        /// <returns>
        /// A task that represents the asynchronous operation. The task result contains a collection of 
        /// <see cref="CommunityMemberPartialViewModel"/> representing community members with partial details.
        /// </returns>
        Task<ICollection<CommunityMemberPartialViewModel>> GetCommunityMembersPartialInfoAsync();
    }
}
