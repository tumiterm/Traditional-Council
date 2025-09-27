//     Copyright © Forek ICT.
// </copyright>
// Created By:      IF Oliphant (on IFOliphantPC)
// Created Date:    27/Sept/2025 13:01 PM
// Purpose:         Defines the TenantRepository.

#region Usings
using ForekBase.Application.Common.Interfaces;
using ForekBase.Domain.Entities;
using ForekBase.Infrastructure.Data;
using System.Threading.Tasks;
#endregion

namespace ForekBase.Infrastructure.Repository
{
    /// <summary>
    /// Represents a repository specifically for performing operations on the Tenant Repository.
    /// </summary>
    public class TenantRepository : Repository<Tenant>, ITenantRepository
    {
        /// <summary>
        /// The application database context.
        /// </summary>
        private readonly ApplicationDbContext _context;

        public TenantRepository(ApplicationDbContext context) : base(context)
        {
            _context = context;
        }

        /// <summary>
        /// Updates an existing tenant model in the repository.
        /// </summary>
        /// <param name="tenant">The tenant model to be updated.</param>
        public async Task<Tenant> Update(Tenant tenant)
        {
            _context.Tenants.Update(tenant);

            await _context.SaveChangesAsync();

            return tenant;
        }
    }
}
