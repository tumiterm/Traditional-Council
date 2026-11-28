//     Copyright © Forek ICT.
// </copyright>
// Created By:      IF Oliphant (on IFOliphantPC)
// Created Date:    21/Apr/2025 17:41 PM
// Purpose:         Defines the CommunityMemberRepository.

#region Usings
using ForekBase.Application.Common.Interfaces.Community;
using ForekBase.Domain.Entities;
using ForekBase.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
#endregion

namespace ForekBase.Infrastructure.Repository.Community
{
    /// <summary>
    /// Repository for <see cref="CommunityMember"/> entities.
    /// </summary>
    public class CommunityMemberRepository : Repository<CommunityMember>, ICommunityMembersRepository
    {
        /// <summary>
        /// The application database context.
        /// </summary>
        private readonly ApplicationDbContext _context;

        /// <summary>
        /// Initializes a new instance of the <see cref="CommunityMemberRepository"/> class.
        /// </summary>
        /// <param name="context">The application database context.</param>
        /// <exception cref="ArgumentNullException">Thrown if <paramref name="context"/> is null.</exception>
        public CommunityMemberRepository(ApplicationDbContext context) : base(context)
        {
            _context = context ?? throw new ArgumentNullException(nameof(context));
        }

        /// <inheritdoc />
        public async Task<(IReadOnlyList<CommunityMember> Items, int TotalCount)> GetPagedAsync(
            int pageNumber,
            int pageSize,
            string searchTerm = null,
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

            IQueryable<CommunityMember> query = _context.Members
                .AsNoTracking()
                .Where(m => !m.IsDeceased);

            if (!string.IsNullOrWhiteSpace(searchTerm))
            {
                var term = searchTerm.Trim();

                // EF.Functions.Like keeps the filter in SQL. A plain Contains would also
                // translate, but Like makes the leading wildcard explicit and matches the
                // behaviour the search box advertises.
                var pattern = $"%{term}%";

                query = query.Where(m =>
                    EF.Functions.Like(m.FullName, pattern) ||
                    EF.Functions.Like(m.LastName, pattern) ||
                    EF.Functions.Like(m.IDNumber, pattern));
            }

            // Counted before paging, and before the includes, so the count query stays a
            // simple aggregate rather than a join across five tables.
            var totalCount = await query.CountAsync(cancellationToken);

            if (totalCount == 0)
            {
                return (Array.Empty<CommunityMember>(), 0);
            }

            var items = await query
                // A stable secondary sort, otherwise SQL Server may return rows in a
                // different order between pages when CreatedOn ties.
                .OrderByDescending(m => m.CreatedOn)
                .ThenBy(m => m.Id)
                .Skip((pageNumber - 1) * pageSize)
                .Take(pageSize)
                .Include(m => m.Address)
                .Include(m => m.ContactDetails)
                .Include(m => m.Qualification)
                .Include(m => m.Village)
                .Include(m => m.Ward)
                .ToListAsync(cancellationToken);

            return (items, totalCount);
        }
    }
}
