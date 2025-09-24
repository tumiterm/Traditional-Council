#region Usings
using ForekBase.Domain.Entities.Permissions;
using System.Threading.Tasks;
#endregion

namespace ForekBase.Application.Common.Interfaces
{
    /// <summary>
    /// Repository contract for managing <see cref="UserRole"/> entities (user-role assignments).
    /// </summary>
    public interface IUserRoleRepository : IRepository<UserRole>
    {
        /// <summary>
        /// Updates an existing <see cref="UserRole"/> assignment.
        /// </summary>
        /// <param name="userRole">The populated user-role entity containing updated values.</param>
        /// <returns>The updated <see cref="UserRole"/>.</returns>
        Task<UserRole> Update(UserRole userRole);
    }
}