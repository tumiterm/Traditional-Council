// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Purpose:         Defines the ICouncilMunicipalWardService interface

#region Usings
using ForekBase.Domain.Entities.Common;
using ForekBase.Domain.Entities.ViewModels;
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
#endregion

namespace ForekBase.Application.Service.Municipal
{
    /// <summary>
    /// Manages which municipal electoral wards a traditional council's communities fall
    /// within.
    /// </summary>
    /// <remarks>
    /// This is what decides which of the shared councillor records a council can see, so it
    /// is not optional bookkeeping: a council that has declared no wards sees no councillors.
    /// </remarks>
    public interface ICouncilMunicipalWardService
    {
        /// <summary>
        /// Declares that a council's communities fall within a municipal ward.
        /// </summary>
        /// <param name="traditionalCouncilId">The council.</param>
        /// <param name="wardId">The municipal electoral ward.</param>
        /// <param name="notes">An optional note - which villages fall in this ward, say.</param>
        /// <param name="cancellationToken">A token to observe while waiting.</param>
        Task<ValidationResponse> DeclareAsync(Guid traditionalCouncilId, Guid wardId, string notes = null, CancellationToken cancellationToken = default);

        /// <summary>
        /// Withdraws a declared ward.
        /// </summary>
        /// <param name="id">The relationship's identifier.</param>
        /// <param name="cancellationToken">A token to observe while waiting.</param>
        Task<ValidationResponse> WithdrawAsync(Guid id, CancellationToken cancellationToken = default);

        /// <summary>
        /// Lists the municipal wards this council has declared.
        /// </summary>
        /// <param name="cancellationToken">A token to observe while waiting.</param>
        Task<IEnumerable<CouncilMunicipalWardViewModel>> GetDeclaredWardsAsync(CancellationToken cancellationToken = default);
    }
}
