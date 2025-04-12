//     Copyright © Forek ICT.
// </copyright>
// Created By:      IF Oliphant (on IFOliphantPC)
// Created Date:    12/Apr/2025 16:41 AM
// Purpose:         Defines the ChiefRepository.

#region Usings
using ForekBase.Application.Common.Interfaces;
using ForekBase.Domain.Entities;
using ForekBase.Infrastructure.Data;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
#endregion

namespace ForekBase.Infrastructure.Repository
{
    /// <summary>
    /// Represents a repository specifically for performing operations on the Chief Repository.
    /// </summary>
    public class ChiefRepository : Repository<Chief>, IChiefRepository
    {

        /// <summary>
        /// The application database context.
        /// </summary>
        private readonly ApplicationDbContext _context;

        public ChiefRepository(ApplicationDbContext context) : base(context)
        {
            _context = context;
        }

        /// <summary>
        /// Updates an existing chief model in the repository.
        /// </summary>
        /// <param name="family">The chief model to be updated.</param>
        public async Task<Chief> Update(Chief chief)
        {
            _context.Chief.Update(chief);

            await _context.SaveChangesAsync();

            return chief;
        }
    }
}
