//     Copyright © Forek ICT.
// </copyright>
// Created By:      IF Oliphant (on IFOliphantPC)
// Created Date:    20/Apr/2025 18:41 PM
// Purpose:         Defines the TraditionalCouncilRepository.


#region Usings
using ForekBase.Application.Common.Interfaces;
using ForekBase.Infrastructure.Data;
using System.Threading.Tasks;
#endregion

namespace ForekBase.Infrastructure.Repository
{
    /// <summary>
    /// Represents a repository specifically for performing operations on the Chief Repository.
    /// </summary>
    public class TraditionalCouncilRepository : Repository<Domain.Entities.TraditionalCouncil>, ITraditionalCouncilRepository
    {
        /// <summary>
        /// The application database context.
        /// </summary>
        private readonly ApplicationDbContext _context;

        public TraditionalCouncilRepository(ApplicationDbContext context) : base(context)
        {
            _context = context;
        }

        /// <summary>
        /// Updates an existing traditionalCouncil model in the repository.
        /// </summary>
        /// <param name="traditionalCouncil">The traditionalCouncil model to be updated.</param>
        public async Task<Domain.Entities.TraditionalCouncil> Update(Domain.Entities.TraditionalCouncil traditionalCouncil)
        {
            _context.TraditionalCouncil.Update(traditionalCouncil);

            await _context.SaveChangesAsync();

            return traditionalCouncil;
        }
    }
}
