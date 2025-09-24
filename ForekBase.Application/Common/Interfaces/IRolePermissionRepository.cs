#region Usings
using ForekBase.Domain.Entities.Permissions;
using System.Threading.Tasks;
#endregion

namespace ForekBase.Application.Common.Interfaces
{
    /// <summary>
    /// Repository contract for managing <see cref="RolePermission"/> entities.
    /// </summary>
    public interface IRolePermissionRepository : IRepository<RolePermission>
    {
        /// <summary>
        /// Updates an existing <see cref="RolePermission"/>.
        /// </summary>
        /// <param name="rolePermission">The populated role-permission entity containing updated values.</param>
        /// <returns>The updated <see cref="RolePermission"/>.</returns>
        Task<RolePermission> Update(RolePermission rolePermission);
    }
}