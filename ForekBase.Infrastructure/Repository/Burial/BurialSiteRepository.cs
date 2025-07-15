//     Copyright © Forek ICT.
// </copyright>
// Created By:      IF Oliphant (on IFOliphantPC)
// Created Date:    15/Jun/2025 17:35 PM
// Purpose:         Defines the BurialSiteRepository.

#region Usings
using ForekBase.Application.Common.Interfaces.Burial;
using ForekBase.Domain.Entities;
using ForekBase.Infrastructure.Data;
using System.Threading.Tasks;
#endregion

namespace ForekBase.Infrastructure.Repository.Burial
{
    /// <summary>
    /// Represents a repository specifically for performing operations on the Burial-Site Repository.
    /// </summary>
    public class BurialSiteRepository : Repository<BurialSite>, IBurialSiteRepository
    {
        /// <summary>
        /// The application database context.
        /// </summary>
        private readonly ApplicationDbContext _context;

        public BurialSiteRepository(ApplicationDbContext context) : base(context)
        {
            _context = context;
        }

        /// <summary>
        /// Updates an existing burialSite model in the repository.
        /// </summary>
        /// <param name="burialSite">The burialSite model to be updated.</param>
        public async Task<BurialSite> Update(BurialSite burialSite)
        {
            _context.BurialSites.Update(burialSite);

            await _context.SaveChangesAsync();

            return burialSite;
        }
    }
}
