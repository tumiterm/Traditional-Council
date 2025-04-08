//     Copyright © Forek ICT.
// </copyright>
// Created By:      IF Oliphant (on IFOliphantPC)
// Created Date:    05/Apr/2025 19:03 PM
// Purpose:         Defines the FamilyRepository.

#region Usings
using ForekBase.Application.Common.Interfaces;
using ForekBase.Domain.Entities;
using ForekBase.Infrastructure.Data;
using System.Threading.Tasks;
#endregion

namespace ForekBase.Infrastructure.Repository
{
    public class VillageRepository : Repository<Village>, IVillageRepository
    {
        /// <summary>
        /// The application database context.
        /// </summary>
        private readonly ApplicationDbContext _context;

        public VillageRepository(ApplicationDbContext context) : base(context)
        {
            _context = context;
        }

        /// <summary>
        /// Updates an existing village model in the repository.
        /// </summary>
        /// <param name="village">The village model to be updated.</param>
        public async Task<Village> Update(Village village)
        {
            _context.Villages.Update(village);

            await _context.SaveChangesAsync();

            return village;
        }

        
    }
}
