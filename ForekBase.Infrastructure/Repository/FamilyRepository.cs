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

    /// <summary>
    /// Represents a repository specifically for performing operations on the Family Repository.
    /// </summary>
    public class FamilyRepository : Repository<Family>, IFamilyRepository
    {

        /// <summary>
        /// The application database context.
        /// </summary>
        private readonly ApplicationDbContext _context;

        public FamilyRepository(ApplicationDbContext context) : base(context)
        {
            _context = context;
        }

        /// <summary>
        /// Updates an existing family model in the repository.
        /// </summary>
        /// <param name="family">The family model to be updated.</param>
        public async Task<Family> Update(Family family)
        {
             _context.Families.Update(family);

            await _context.SaveChangesAsync();

            return family;
        }
    }
}
