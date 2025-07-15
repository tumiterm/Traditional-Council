//     Copyright © Forek ICT.
// </copyright>
// Created By:      IF Oliphant (on IFOliphantPC)
// Created Date:    04/Jul/2025 00:09 AM
// Purpose:         Defines the SpazaHawkerRepository.

#region Usings
using ForekBase.Application.Common.Interfaces.Trading;
using ForekBase.Domain.Entities.Trading;
using ForekBase.Infrastructure.Data;
using System.Threading.Tasks;
#endregion

namespace ForekBase.Infrastructure.Repository.Trading
{
    /// <summary>
    /// Concrete implementation of the <see cref="ISpazaHawkerRepository"/> interface for managing <see cref="SpazaHawker"/> entities.
    /// Inherits base repository functionality from <see cref="Repository{SpazaHawker}"/>.
    /// </summary>
    public class SpazaHawkerRepository : Repository<SpazaHawker>, ISpazaHawkerRepository
    {
        /// <summary>
        /// The application database context.
        /// </summary>
        private readonly ApplicationDbContext _context;

        /// <summary>
        /// Initializes a new instance of the <see cref="SpazaHawkerRepository"/> class with the specified database context.
        /// </summary>
        /// <param name="context">The application's database context.</param>
        public SpazaHawkerRepository(ApplicationDbContext context) : base(context)
        {
            _context = context;
        }

        /// <summary>
        /// Updates the specified <see cref="SpazaHawker"/> entity in the database.
        /// </summary>
        /// <param name="spazaHawker">The spazaHawker entity containing updated values.</param>
        /// <returns>A task that represents the asynchronous operation. 
        /// The task result contains the updated <see cref="SpazaHawker"/>.</returns>
        public async Task<SpazaHawker> Update(SpazaHawker spazaHawker)
        {
            _context.SpazaHawkers.Update(spazaHawker);

            await _context.SaveChangesAsync();

            return spazaHawker;
        }
    }
}
