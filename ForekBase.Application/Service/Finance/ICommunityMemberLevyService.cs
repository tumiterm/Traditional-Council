// <copyright file="ICommunityMemberLevyService.cs" company="Forek ICT Services">
//     Copyright © Forek ICT Services.
// </copyright>
// Created By:      Itumeleng Oliphant - (on DESKTOP-72504AI)
// Created Date:    21/06/2025 04:26 AM
// Purpose:         Defines the ICommunityMemberLevyService interface

#region Usings
using ForekBase.Domain.Entities.Common;
using ForekBase.Domain.Entities.ViewModels;
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
#endregion

namespace ForekBase.Application.Service.Finance
{
    /// <summary>
    /// Defines the contract for the Community-Member Levy related business logic operations.
    /// </summary>
    public interface ICommunityMemberLevyService
    {
        /// <summary>
        /// Adds a new Community-Member Levy record asynchronously.
        /// </summary>
        /// <param name="communityMemberLevyViewModel">The Community-Member Levy view model containing Community-Member Levy details to add.</param>
        /// <returns>
        /// A <see cref="ValidationResponse"/> indicating the result of the operation, including any validation errors.
        /// </returns>
        Task<ValidationResponse> AddCommunityMemberLevyAsync(CommunityMemberLevyViewModel communityMemberLevyViewModel);

        /// <summary>
        /// Updates an existing Community-Member Levy asynchronously.
        /// </summary>
        /// <param name="communityMemberLevyViewModel">The Community-Member Levy view model containing updated Community-Member Levy details.</param>
        /// <returns>
        /// A <see cref="ValidationResponse"/> indicating the result of the operation, including any validation errors.
        /// </returns>
        Task<ValidationResponse> UpdateCommunityMemberLevyAsync(CommunityMemberLevyViewModel communityMemberLevyViewModel);

        /// <summary>
        /// Deletes an existing Community-Member Levy asynchronously.
        /// </summary>
        /// <param name="communityMemberLevyViewModel">The Community-Member Levy view model representing the Community-Member Levy to delete.</param>
        /// <returns>
        /// A <see cref="ValidationResponse"/> indicating the result of the operation, including any validation errors.
        /// </returns>
        Task<ValidationResponse> DeleteCommunityMemberLevyAsync(CommunityMemberLevyViewModel communityMemberLevyViewModel);

        /// <summary>
        /// Retrieves all CommunityMemberLevys asynchronously.
        /// </summary>
        /// <returns>
        /// A task that represents the asynchronous operation. The task result contains a collection of <see cref="CommunityMemberLevyViewModel"/>.
        /// </returns>
        Task<IEnumerable<CommunityMemberLevyViewModel>> GetAllCommunityMemberLevysAsync();

        /// <summary>
        /// Retrieves the unpaid levies assigned to one community member.
        /// </summary>
        /// <param name="communityMemberId">The member whose outstanding levies to return.</param>
        /// <param name="cancellationToken">A token to observe while querying.</param>
        /// <remarks>
        /// Filters in the database. The unpaid-levies endpoint previously read every
        /// assignment in the system and filtered them in memory.
        /// </remarks>
        Task<IEnumerable<CommunityMemberLevyViewModel>> GetUnpaidLeviesByMemberAsync(
            Guid communityMemberId,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Retrieves a specific Community-Member Levy by its unique identifier asynchronously.
        /// </summary>
        /// <param name="Id">The unique identifier of the Community-Member Levy.</param>
        /// <returns>
        /// A task that represents the asynchronous operation. The task result contains the matching <see cref="CommunityMemberLevyViewModel"/>, if found.
        /// </returns>
        Task<CommunityMemberLevyViewModel> GetCommunityMemberLevyByIdAsync(Guid Id);
    }
}
