// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Created By:      IF Oliphant (on IFOliphantPC)
// Created Date:    21/Jun/2025 02:59 AM
// Purpose:         Defines the IPaymentRepository Interface

#region Usings
using ForekBase.Domain.Entities.Finance;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
#endregion

namespace ForekBase.Application.Common.Interfaces.Finance
{
    /// <summary>
    /// Repository for <see cref="Payment"/> entities, extending the generic
    /// <see cref="IRepository{T}"/> with operations the generic contract cannot express.
    /// </summary>
    /// <remarks>
    /// The previous <c>Update(Payment)</c> member has been removed. It duplicated
    /// <see cref="IRepository{T}.UpdateEntityAsync{TEntity}"/> and called
    /// <c>SaveChangesAsync</c> on the context directly, committing outside the unit of work —
    /// which matters more here than elsewhere, because a payment and the levy it settles must
    /// commit together. Nothing referenced it.
    /// </remarks>
    public interface IPaymentRepository : IRepository<Payment>
    {
        /// <summary>
        /// Returns one page of payments, newest first, with the member and levy loaded,
        /// together with the total number of payments.
        /// </summary>
        /// <param name="pageNumber">The 1-based page to return.</param>
        /// <param name="pageSize">The maximum number of payments to return.</param>
        /// <param name="cancellationToken">A token to observe while querying.</param>
        /// <returns>The payments on the requested page and the total count.</returns>
        /// <remarks>
        /// Exists because the generic repository offers no <c>Skip</c>/<c>Take</c>, so the
        /// payments list had to read the entire ledger.
        /// </remarks>
        Task<(IReadOnlyList<Payment> Items, int TotalCount)> GetPagedAsync(
            int pageNumber,
            int pageSize,
            CancellationToken cancellationToken = default);
    }
}
