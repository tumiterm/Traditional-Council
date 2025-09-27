//     Copyright © Forek ICT.
// </copyright>
// Created By:      IF Oliphant (on IFOliphantPC)
// Created Date:    27/Sept/2025 04:47 AM
// Purpose:         Defines the RoleRepository.

#region Usings
using ForekBase.Application.Common.Interfaces;
using ForekBase.Domain.Entities.Permissions;
using ForekBase.Infrastructure.Data;
using System.Threading.Tasks;
#endregion

namespace ForekBase.Infrastructure.Repository.Authentication
{
    /// <summary>
    /// Represents a repository specifically for performing operations on the role Repository.
    /// </summary>
    public class RoleRepository : Repository<Role>, IRoleRepository
    {
        /// <summary>
        /// The application database context.
        /// </summary>
        private readonly ApplicationDbContext _context;

        public RoleRepository(ApplicationDbContext context) : base(context)
        {
            _context = context;
        }

        /// <summary>
        /// Updates an existing role model in the repository.
        /// </summary>
        /// <param name="role">The role model to be updated.</param>
        public async Task<Role> Update(Role role)
        {
            _context.Role.Update(role);

            await _context.SaveChangesAsync();

            return role;
        }
    }
}
