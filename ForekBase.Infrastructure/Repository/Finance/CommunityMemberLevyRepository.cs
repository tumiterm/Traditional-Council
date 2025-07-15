//     Copyright © Forek ICT.
// </copyright>
// Created By:      IF Oliphant (on IFOliphantPC)
// Created Date:    21/Jun/2025 03:31 AM
// Purpose:         Defines the CommunityMemberLevyRepository.

#region Usings
using ForekBase.Application.Common.Interfaces.Finance;
using ForekBase.Domain.Entities.Finance;
using ForekBase.Infrastructure.Data;
using System;
using System.Threading.Tasks;
#endregion

namespace ForekBase.Infrastructure.Repository.Finance
{
    /// <summary>
    /// Represents a repository specifically for performing operations on the CommunityMember-Levy Repository.
    /// </summary>
    public class CommunityMemberLevyRepository : Repository<CommunityMemberLevy>, ICommunityMemberLevyRepository
    {
        /// <summary>
        /// The application database context.
        /// </summary>
        private readonly ApplicationDbContext _context;

        /// <summary>
        /// Initializes a new instance of the <see cref="CommunityMemberLevyRepository"/> class
        /// with the specified database context.
        /// </summary>
        /// <param name="context">The application's database context used for data operations.</param>
        public CommunityMemberLevyRepository(ApplicationDbContext context) : base(context)
        {
            _context = context ?? throw new ArgumentException(nameof(context));
        }

        /// <summary>
        /// Updates an existing CommunityMember-Levy model in the repository.
        /// </summary>
        /// <param name="communityMemberLevy">The CommunityMember-Levy model to be updated.</param>
        public async Task<CommunityMemberLevy> Update(CommunityMemberLevy communityMemberLevy)
        {
            _context.CommunityMemberLevies.Update(communityMemberLevy);

            await _context.SaveChangesAsync();

            return communityMemberLevy;
        }
    }
}
