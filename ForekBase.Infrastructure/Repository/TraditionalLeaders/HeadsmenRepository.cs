//     Copyright © Forek ICT.
// </copyright>
// Created By:      IF Oliphant (on IFOliphantPC)
// Created Date:    30/May/2025 03:31 AM
// Purpose:         Defines the HeadsmenRepository.

#region Usings
using ForekBase.Application.Common.Interfaces.TraditionalLeaders;
using ForekBase.Domain.Entities;
using ForekBase.Infrastructure.Data;
using System.Threading.Tasks;
#endregion

namespace ForekBase.Infrastructure.Repository.TraditionalLeaders
{
    /// <summary>
    /// Represents a repository specifically for performing operations on the Headsmen Repository.
    /// </summary>
    public class HeadsmenRepository : Repository<Headsman>, IHeadsmenRepository
    {
        /// <summary>
        /// The application database context.
        /// </summary>
        private readonly ApplicationDbContext _context;

        public HeadsmenRepository(ApplicationDbContext context) : base(context)
        {
            _context = context;
        }

        /// <summary>
        /// Updates an existing headsman model in the repository.
        /// </summary>
        /// <param name="headsman">The headsman model to be updated.</param>
        public async Task<Headsman> Update(Headsman headsman)
        {
            _context.Headsmen.Update(headsman);

            await _context.SaveChangesAsync();

            return headsman;
        }
    }
}
