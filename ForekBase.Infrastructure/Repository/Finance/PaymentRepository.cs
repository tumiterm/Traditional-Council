// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Created By:      IF Oliphant (on IFOliphantPC)
// Created Date:    21/Jun/2025 02:59 AM
// Purpose:         Defines the PaymentRepository.

#region Usings
using ForekBase.Application.Common.Interfaces.Finance;
using ForekBase.Domain.Entities.Finance;
using ForekBase.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
#endregion

namespace ForekBase.Infrastructure.Repository.Finance
{
    /// <summary>
    /// Repository for <see cref="Payment"/> entities.
    /// </summary>
    public class PaymentRepository : Repository<Payment>, IPaymentRepository
    {
        /// <summary>
        /// The application database context.
        /// </summary>
        private readonly ApplicationDbContext _context;

        /// <summary>
        /// Initializes a new instance of the <see cref="PaymentRepository"/> class.
        /// </summary>
        /// <param name="context">The application database context.</param>
        /// <exception cref="ArgumentNullException">Thrown if <paramref name="context"/> is null.</exception>
        public PaymentRepository(ApplicationDbContext context) : base(context)
        {
            _context = context ?? throw new ArgumentNullException(nameof(context));
        }

        /// <inheritdoc />
        public async Task<(IReadOnlyList<Payment> Items, int TotalCount)> GetPagedAsync(
            int pageNumber,
            int pageSize,
            CancellationToken cancellationToken = default)
        {
            if (pageNumber < 1)
            {
                pageNumber = 1;
            }

            if (pageSize < 1)
            {
                pageSize = 25;
            }

            IQueryable<Payment> query = _context.Payments.AsNoTracking();

            var totalCount = await query.CountAsync(cancellationToken);

            if (totalCount == 0)
            {
                return (Array.Empty<Payment>(), 0);
            }

            var items = await query
                // Id as a tie-break keeps paging stable when payments share a timestamp.
                .OrderByDescending(p => p.PaymentDate)
                .ThenBy(p => p.Id)
                .Skip((pageNumber - 1) * pageSize)
                .Take(pageSize)
                .Include(p => p.CommunityMember)
                .Include(p => p.CommunityMemberLevy)
                    .ThenInclude(cml => cml.Levy)
                .Include(p => p.Levy)
                .ToListAsync(cancellationToken);

            return (items, totalCount);
        }
    }
}
