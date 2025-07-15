//     Copyright © Forek ICT.
// </copyright>
// Created By:      IF Oliphant (on IFOliphantPC)
// Created Date:    25/May/2025 16:58 PM
// Purpose:         Defines the TraditionaCouncilMembersRepository.

#region Usings
using ForekBase.Application.Common.Interfaces;
using ForekBase.Application.Common.Interfaces.CouncilMembers;
using ForekBase.Domain.Entities;
using ForekBase.Infrastructure.Data;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
#endregion

namespace ForekBase.Infrastructure.Repository.CouncilMembers
{
    /// <summary>
    /// Represents a repository specifically for performing operations on the TraditionaCouncilMembers Repository.
    /// </summary>
    public class TraditionaCouncilMembersRepository : Repository<TraditionalCouncilMembers>, ICouncilMembersRepository
    {
        /// <summary>
        /// The application database context.
        /// </summary>
        private readonly ApplicationDbContext _context;

        public TraditionaCouncilMembersRepository(ApplicationDbContext context) : base(context)
        {
            _context = context;
        }

        /// <summary>
        /// Updates an existing traditionalCouncilMembers model in the repository.
        /// </summary>
        /// <param name="traditionalCouncilMembers">The council model to be updated.</param>
        public async Task<TraditionalCouncilMembers> Update(TraditionalCouncilMembers traditionalCouncilMembers)
        {
            _context.CouncilMembers.Update(traditionalCouncilMembers);

            await _context.SaveChangesAsync();

            return traditionalCouncilMembers;
        }

    }
}
