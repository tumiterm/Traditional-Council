// <copyright file="IYardBurialApprovalService.cs" company="Forek ICT Services">
//     Copyright © Forek ICT Services.
// </copyright>
// Purpose:         Defines the IYardBurialApprovalService.

#region Usings
using ForekBase.Domain.Entities.Common;
using ForekBase.Domain.Entities.ViewModels;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
#endregion

namespace ForekBase.Application.Service.Burial
{
    /// <summary>
    /// Handles requests to bury outside a council cemetery, and the decisions on them.
    /// </summary>
    /// <remarks>
    /// There was no service for this at all. The table, the repository and the unit-of-work
    /// property existed; nothing ever wrote a row.
    /// </remarks>
    public interface IYardBurialApprovalService
    {
        /// <summary>
        /// Retrieves the active requests, pending ones first and then by planned burial date.
        /// </summary>
        /// <param name="status">
        /// Limit to one status, or null for every active request.
        /// </param>
        /// <returns>
        /// A task carrying the matching <see cref="YardBurialApprovalViewModel"/> requests.
        /// </returns>
        Task<IEnumerable<YardBurialApprovalViewModel>> GetApprovalsAsync(
            Domain.Entities.Enums.eYardBurialApprovalStatus? status = null);

        /// <summary>
        /// Retrieves one request by its identifier.
        /// </summary>
        /// <param name="id">The request identifier.</param>
        /// <returns>
        /// A task carrying the request, or null when there is no such request.
        /// </returns>
        Task<YardBurialApprovalViewModel> GetApprovalByIdAsync(Guid id);

        /// <summary>
        /// Retrieves the request raised for a death report, if there is one.
        /// </summary>
        /// <param name="deathReportId">The death report to look up.</param>
        /// <returns>
        /// A task carrying the request, or null when the death needs no decision.
        /// </returns>
        Task<YardBurialApprovalViewModel> GetApprovalByDeathReportIdAsync(Guid deathReportId);

        /// <summary>
        /// Approves a pending request.
        /// </summary>
        /// <param name="id">The request identifier.</param>
        /// <param name="comments">An optional note from the decision-maker.</param>
        /// <returns>
        /// A <see cref="ValidationResponse"/> indicating success or carrying the reason it
        /// failed.
        /// </returns>
        Task<ValidationResponse> ApproveAsync(Guid id, string comments);

        /// <summary>
        /// Rejects a pending request.
        /// </summary>
        /// <param name="id">The request identifier.</param>
        /// <param name="comments">
        /// The reason for the rejection. Required: a family told only "rejected" has nothing to
        /// act on.
        /// </param>
        /// <returns>
        /// A <see cref="ValidationResponse"/> indicating success or carrying the reason it
        /// failed.
        /// </returns>
        Task<ValidationResponse> RejectAsync(Guid id, string comments);

        /// <summary>
        /// Counts the requests still awaiting a decision.
        /// </summary>
        /// <returns>A task carrying the number of pending requests.</returns>
        Task<int> GetPendingCountAsync();
    }
}
