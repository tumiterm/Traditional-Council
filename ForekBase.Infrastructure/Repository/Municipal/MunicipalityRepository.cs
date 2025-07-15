//     Copyright © Forek ICT.
// </copyright>
// Created By:      IF Oliphant (on IFOliphantPC)
// Created Date:    28/May/2025 16:10 PM
// Purpose:         Defines the MunicipalityRepository.

#region Usings
using ForekBase.Application.Common.Interfaces.Municipal;
using ForekBase.Domain.Entities;
using ForekBase.Infrastructure.Data;
using System.Threading.Tasks;
#endregion
namespace ForekBase.Infrastructure.Repository.Municipal
{
    /// <summary>
    /// Represents a repository specifically for performing operations on the Municipality Repository.
    /// </summary>
    public class MunicipalityRepository : Repository<Municipality>, IMunicipalityRepository
    {
        /// <summary>
        /// The application database context.
        /// </summary>
        private readonly ApplicationDbContext _context;

        public MunicipalityRepository(ApplicationDbContext context) : base(context)
        {
            _context = context;
        }

        /// <summary>
        /// Updates an existing municipality model in the repository.
        /// </summary>
        /// <param name="municipality">The municipality model to be updated.</param>
        public async Task<Municipality> Update(Municipality municipality)
        {
            _context.Municipalities.Update(municipality);

            await _context.SaveChangesAsync();

            return municipality;
        }
    }
}
