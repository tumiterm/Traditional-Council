//     Copyright © Forek ICT.
// </copyright>
// Created By:      IF Oliphant (on IFOliphantPC)
// Created Date:    11/Jun/2025 13:02 PM
// Purpose:         Defines the CommunityMemberOpportunityRepository.

#region Usings
using ForekBase.Application.Common.Interfaces;
using ForekBase.Domain.Entities;
using ForekBase.Infrastructure.Data;
using System.Threading.Tasks;
#endregion

namespace ForekBase.Infrastructure.Repository
{
    /// <summary>
    /// Concrete implementation of the <see cref="ICommunityMemberOpportunityRepository"/> interface for managing <see cref="CommunityMemberOpportunity"/> entities.
    /// Inherits base repository functionality from <see cref="Repository{CommunityMemberOpportunity}"/>.
    /// </summary>
    public class CommunityMemberOpportunityRepository : Repository<CommunityMemberOpportunity>, ICommunityMemberOpportunityRepository
    {
        /// <summary>
        /// The application database context.
        /// </summary>
        private readonly ApplicationDbContext _context;

        /// <summary>
        /// Initializes a new instance of the <see cref="CommunityMemberOpportunityRepository"/> class with the specified database context.
        /// </summary>
        /// <param name="context">The application's database context.</param>
        public CommunityMemberOpportunityRepository(ApplicationDbContext context) : base(context)
        {
            _context = context;
        }

        /// <summary>
        /// Updates the specified <see cref="CommunityMemberOpportunity"/> entity in the database.
        /// </summary>
        /// <param name="communityMemberOpportunity">The communityMemberOpportunity entity containing updated values.</param>
        /// <returns>A task that represents the asynchronous operation. 
        /// The task result contains the updated <see cref="CommunityMemberOpportunity"/>.</returns>
        public async Task<CommunityMemberOpportunity> Update(CommunityMemberOpportunity communityMemberOpportunity)
        {
            _context.CommunityMemberOpportunities.Update(communityMemberOpportunity);

            await _context.SaveChangesAsync();

            return communityMemberOpportunity;
        }
    }
}
