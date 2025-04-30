//     Copyright © Forek ICT.
// </copyright>
// Created By:      IF Oliphant (on IFOliphantPC)
// Created Date:    29/Apr/2025 13:41 PM
// Purpose:         Defines the HearingRepository.

#region Usings
using ForekBase.Application.Common.Interfaces;
using ForekBase.Application.Common.Interfaces.Legal;
using ForekBase.Domain.Entities;
using ForekBase.Infrastructure.Data;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
#endregion

namespace ForekBase.Infrastructure.Repository.Legal
{
    /// <summary>
    /// Represents a repository specifically for performing operations on the Hearing Repository.
    /// </summary>
    public class HearingRepository : Repository<Hearing>, IHearingRepository
    {
        /// <summary>
        /// The application database context.
        /// </summary>
        private readonly ApplicationDbContext _context;

        public HearingRepository(ApplicationDbContext context) : base(context)
        {
            _context = context;
        }

        /// <summary>
        /// Updates an existing hearing model in the repository.
        /// </summary>
        /// <param name="family">The hearing model to be updated.</param>
        public async Task<Hearing> Update(Hearing hearing)
        {
            _context.Hearing.Update(hearing);

            await _context.SaveChangesAsync();

            return hearing;
        }
    }
}
