// <copyright file="ITraditionalCouncilMembers.cs" company="Forek ICT Services">
//     Copyright © Forek ICT Services.
// </copyright>
// Created By:      Itumeleng Oliphant - (on DESKTOP-72504AI)
// Created Date:    15/04/2025 16:06 PM
// Purpose:         Defines the ITraditionalCouncilMembers service

#region Usings
using ForekBase.Domain.Entities.Common;
using ForekBase.Domain.Entities.ViewModels;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
#endregion

namespace ForekBase.Application.Service.CouncilMembers
{
    /// <summary>
    /// Provides methods for managing TraditionalCouncilMembers entities.
    /// </summary>
    public interface ITraditionalCouncilMembersService
    {
        /// <summary>
        /// Retrieves a specific TraditionalCouncilMember by its unique identifier.
        /// </summary>
        /// <param name="id">The unique identifier of the TraditionalCouncilMember.</param>
        /// <returns>A task that represents the asynchronous operation. The task result contains the <see cref="TraditionalCouncilMemberViewModel"/> of the specified TraditionalCouncilMember.</returns>
        Task<TraditionalCouncilMemberViewModel> GetTraditionalCouncilMemberAsync(Guid id);

        /// <summary>
        /// Retrieves all TraditionalCouncilMembers.
        /// </summary>
        /// <returns>A task that represents the asynchronous operation. The task result contains a collection of <see cref="TraditionalCouncilMemberViewModel"/> instances.</returns>
        Task<IEnumerable<TraditionalCouncilMemberViewModel>> GetAllTraditionalCouncilMembersAsync();

        /// <summary>
        /// Creates a new TraditionalCouncilMember.
        /// </summary>
        /// <param name="createTraditionalCouncilMemberViewModel">The data required to create a new TraditionalCouncilMember.</param>
        /// <returns>A task that represents the asynchronous operation. The task result contains a <see cref="ValidationResponse"/> indicating the result of the creation.</returns>
        Task<ValidationResponse> CreateTraditionalCouncilMemberAsync(TraditionalCouncilMemberViewModel createTraditionalCouncilMemberViewModel);

        /// <summary>
        /// Updates an existing TraditionalCouncilMember.
        /// </summary>
        /// <param name="traditionalCouncilMemberViewModel">The updated data for the TraditionalCouncilMember.</param>
        /// <returns>A task that represents the asynchronous operation. The task result contains a <see cref="ValidationResponse"/> indicating the result of the update.</returns>
        Task<ValidationResponse> UpdateTraditionalCouncilMemberAsync(TraditionalCouncilMemberViewModel traditionalCouncilMemberViewModel);

        /// <summary>
        /// Deletes a TraditionalCouncilMember by its unique identifier.
        /// </summary>
        /// <param name="id">The unique identifier of the TraditionalCouncilMember to delete.</param>
        /// <returns>A task that represents the asynchronous operation. The task result contains a <see cref="ValidationResponse"/> indicating the result of the deletion.</returns>
        Task<ValidationResponse> DeleteTraditionalCouncilMemberAsync(Guid id);
    }
}
