//     Copyright © Forek ICT.
// </copyright>
// Created By:      IF Oliphant (on IFOliphantPC)
// Created Date:    21/Apr/2025 17:41 PM
// Purpose:         Defines the CommunityMemberRepository.

#region Usings
using ForekBase.Application.Common.Interfaces.Community;
using ForekBase.Domain.Entities;
using ForekBase.Infrastructure.Data;
using System.Threading.Tasks;
#endregion

namespace ForekBase.Infrastructure.Repository.Community
{
    /// <summary>
    /// Represents a repository specifically for performing operations on the CommunityMember Repository.
    /// </summary>
    public class CommunityMemberRepository : Repository<CommunityMember>, ICommunityMembersRepository
    {

        /// <summary>
        /// The application database context.
        /// </summary>
        private readonly ApplicationDbContext _context;

        public CommunityMemberRepository(ApplicationDbContext context) : base(context)
        {
            _context = context;
        }

        /// <summary>
        /// Updates an existing community member model in the repository.
        /// </summary>
        /// <param name="communityMember">The community member model to be updated.</param>
        public async Task<CommunityMember> Update(CommunityMember communityMember)
        {
            _context.Members.Update(communityMember);

            await _context.SaveChangesAsync();

            return communityMember;
        }
    }
}
