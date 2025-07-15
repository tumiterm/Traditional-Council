//     Copyright © Forek ICT.
// </copyright>
// Created By:      IF Oliphant (on IFOliphantPC)
// Created Date:    15/Jun/2025 13:55 PM
// Purpose:         Defines the CemeteryRepository.

#region Usings
using ForekBase.Application.Common.Interfaces.Burial;
using ForekBase.Domain.Entities;
using ForekBase.Infrastructure.Data;
using System.Threading.Tasks;
#endregion

namespace ForekBase.Infrastructure.Repository.Burial
{
    public class CemeteryRepository : Repository<Cemetery>, ICemeteryRepository
    {
        /// <summary>
        /// The application database context.
        /// </summary>
        private readonly ApplicationDbContext _context;

        public CemeteryRepository(ApplicationDbContext context) : base(context)
        {
            _context = context;
        }

        /// <summary>
        /// Updates an existing cemetery model in the repository.
        /// </summary>
        /// <param name="cemetery">The cemetery model to be updated.</param>
        public async Task<Cemetery> Update(Cemetery cemetery)
        {
            _context.Cemeteries.Update(cemetery);

            await _context.SaveChangesAsync();

            return cemetery;
        }
    }
}
