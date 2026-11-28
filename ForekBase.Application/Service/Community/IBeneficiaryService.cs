// <copyright file="IBeneficiaryService.cs" company="Forek ICT Services">
//     Copyright © Forek ICT Services.
// </copyright>
// Created By:      Itumeleng Oliphant - (on DESKTOP-72504AI)
// Created Date:    23/Aug/2025 14:32 PM
// Purpose:         Defines the IBeneficiaryService service

#region Usings
using ForekBase.Domain.Entities.Common;
using ForekBase.Domain.Entities.ViewModels;
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
#endregion

namespace ForekBase.Application.Service.Community
{
    /// <summary>
    /// Defines the contract for beneficiary-related operations.
    /// </summary>
    public interface IBeneficiaryService
    {
        /// <summary>
        /// Adds a new beneficiary to the system.
        /// </summary>
        Task<ValidationResponse> AddBeneficiaryAsync(BeneficiaryViewModel beneficiaryViewModel);

        /// <summary>
        /// Retrieves a beneficiary by their unique identifier.
        /// </summary>
        /// <param name="id">The unique identifier of the beneficiary.</param>
        /// <returns>The beneficiary view model if found; otherwise, null.</returns>
        Task<BeneficiaryViewModel> GetBeneficiaryByIdAsync(Guid id);

        /// <summary>
        /// Updates an existing beneficiary asynchronously.
        /// </summary>
        /// <param name="beneficiaryViewModel">The beneficiary view model containing updated beneficiary details.</param>
        /// <returns>
        /// A <see cref="ValidationResponse"/> indicating the result of the operation, including any validation errors.
        /// </returns>
        Task<ValidationResponse> UpdateBeneficiaryAsync(BeneficiaryViewModel beneficiaryViewModel);

        /// <summary>
        /// Retrieves all beneficiaries associated with a main member.
        /// </summary>
        /// <param name="mainMemberId">The ID of the main community member.</param>
        Task<ICollection<BeneficiaryViewModel>> GetBeneficiariesByMainMemberIdAsync(Guid mainMemberId);

        /// <summary>
        /// Removes a beneficiary from a member's nominations.
        /// </summary>
        /// <param name="id">The beneficiary to remove.</param>
        /// <returns>A <see cref="ValidationResponse"/> describing the outcome.</returns>
        /// <remarks>
        /// There was previously no way to remove a beneficiary, so a mistake was permanent.
        /// Deactivates rather than deletes, keeping the nomination history.
        /// </remarks>
        Task<ValidationResponse> RemoveBeneficiaryAsync(Guid id);

        /// <summary>
        /// Returns the total share a member has allocated, and what remains.
        /// </summary>
        /// <param name="mainMemberId">The nominating member.</param>
        /// <param name="cancellationToken">A token to observe while querying.</param>
        Task<(decimal Allocated, decimal Remaining)> GetShareSummaryAsync(
            Guid mainMemberId,
            CancellationToken cancellationToken = default);

    }
}
