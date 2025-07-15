//     Copyright © Forek ICT.
// </copyright>
// Created By:      IF Oliphant (on IFOliphantPC)
// Created Date:    21/Jun/2025 03:20 AM
// Purpose:         Defines the LevyRepository.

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
    /// Represents a repository specifically for performing operations on the Levy Repository.
    /// </summary>
    public class LevyRepository : Repository<Levy>, ILevyRepository
    {
        /// <summary>
        /// The application database context.
        /// </summary>
        private readonly ApplicationDbContext _context;

        /// <summary>
        /// Initializes a new instance of the <see cref="LevyRepository"/> class
        /// with the specified database context.
        /// </summary>
        /// <param name="context">The application's database context used for data operations.</param>
        public LevyRepository(ApplicationDbContext context) : base(context)
        {
            _context = context ?? throw new ArgumentException(nameof(context));
        }

        /// <summary>
        /// Updates an existing Levy model in the repository.
        /// </summary>
        /// <param name="levy">The Levy model to be updated.</param>
        public async Task<Levy> Update(Levy levy)
        {
            _context.Levies.Update(levy);

            await _context.SaveChangesAsync();

            return levy;
        }
    }
}
