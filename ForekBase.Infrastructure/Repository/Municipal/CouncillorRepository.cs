//     Copyright © Forek ICT.
// </copyright>
// Created By:      IF Oliphant (on IFOliphantPC)
// Created Date:    28/May/2025 16:36 PM
// Purpose:         Defines the CouncillorRepository.

#region Usings
using ForekBase.Application.Common.Interfaces.Municipal;
using ForekBase.Domain.Entities;
using ForekBase.Infrastructure.Data;
using System.Threading.Tasks;
#endregion

namespace ForekBase.Infrastructure.Repository.Municipal
{
    public class CouncillorRepository : Repository<Councillor>, ICouncillorRepository
    {
        /// <summary>
        /// The application database context.
        /// </summary>
        private readonly ApplicationDbContext _context;

        public CouncillorRepository(ApplicationDbContext context) : base(context)
        {
            _context = context;
        }

        /// <summary>
        /// Updates an existing councillor model in the repository.
        /// </summary>
        /// <param name="councillor">The councillor model to be updated.</param>
        public async Task<Councillor> Update(Councillor councillor)
        {
            _context.Councillor.Update(councillor);

            await _context.SaveChangesAsync();

            return councillor;
        }
    }
}
