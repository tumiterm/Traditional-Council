//     Copyright © Forek ICT.
// </copyright>
// Created By:      IF Oliphant (on IFOliphantPC)
// Created Date:    27/Sept/2025 04:54 AM
// Purpose:         Defines the RolePermissionRepository.

#region Usings
using ForekBase.Application.Common.Interfaces;
using ForekBase.Domain.Entities.Permissions;
using ForekBase.Infrastructure.Data;
using System.Threading.Tasks;
#endregion

namespace ForekBase.Infrastructure.Repository.Authentication
{
    /// <summary>
    /// Represents a repository specifically for performing operations on the RolePermission Repository.
    /// </summary>
    public class RolePermissionRepository : Repository<RolePermission>, IRolePermissionRepository
    {
        /// <summary>
        /// The application database context.
        /// </summary>
        private readonly ApplicationDbContext _context;

        public RolePermissionRepository(ApplicationDbContext context) : base(context)
        {
            _context = context;
        }

        /// <summary>
        /// Updates an existing rolePermission model in the repository.
        /// </summary>
        /// <param name="rolePermission">The rolePermission model to be updated.</param>
        public async Task<RolePermission> Update(RolePermission rolePermission)
        {
            _context.RolePermission.Update(rolePermission);

            await _context.SaveChangesAsync();

            return rolePermission;
        }
    }
}
