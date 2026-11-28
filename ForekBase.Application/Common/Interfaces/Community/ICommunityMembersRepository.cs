// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Created By:      IF Oliphant (on IFOliphantPC)
// Created Date:    21/04/2025 17:39 PM
// Purpose:         Defines the ICommunityMembersRepository Interface

#region Usings
using ForekBase.Domain.Entities;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
#endregion

namespace ForekBase.Application.Common.Interfaces.Community
{
    /// <summary>
    /// Repository for <see cref="CommunityMember"/> entities, extending the generic
    /// <see cref="IRepository{T}"/> with operations the generic contract cannot express.
    /// </summary>
    /// <remarks>
    /// The previous <c>Update(CommunityMember)</c> member has been removed. It duplicated
    /// <see cref="IRepository{T}.UpdateEntityAsync{TEntity}"/> and called
    /// <c>SaveChangesAsync</c> on the context itself, committing outside the unit of work
    /// and breaking the transaction boundary for any caller that intended to batch work.
    /// Nothing referenced it.
    /// </remarks>
    public interface ICommunityMembersRepository : IRepository<CommunityMember>
    {
        /// <summary>
        /// Returns one page of living community members, newest first, optionally filtered by
        /// a free-text term, together with the total number of matches.
        /// </summary>
        /// <param name="pageNumber">The 1-based page to return.</param>
        /// <param name="pageSize">The maximum number of members to return.</param>
        /// <param name="searchTerm">
        /// Optional text matched against full name, last name and ID number. Null or
        /// whitespace returns everything.
        /// </param>
        /// <param name="cancellationToken">A token to observe while querying.</param>
        /// <returns>
        /// The members on the requested page and the total match count, so the caller can
        /// render paging without a second round trip.
        /// </returns>
        /// <remarks>
        /// Exists because the generic repository offers no <c>Skip</c>/<c>Take</c>, so the
        /// members list had to load every row with five eager includes on every request.
        /// </remarks>
        Task<(IReadOnlyList<CommunityMember> Items, int TotalCount)> GetPagedAsync(
            int pageNumber,
            int pageSize,
            string searchTerm = null,
            CancellationToken cancellationToken = default);
    }
}
