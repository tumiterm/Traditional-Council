#region Usings
using ForekBase.Domain.Entities.Permissions;
using System.Threading.Tasks;
#endregion

namespace ForekBase.Application.Common.Interfaces
{
    /// <summary>
    /// Repository contract for managing <see cref="Role"/> entities.
    /// Inherits generic CRUD/query capabilities from <see cref="IRepository{T}"/>.
    /// </summary>
    public interface IRoleRepository : IRepository<Role>
    {
        /// <summary>
        /// Updates an existing <see cref="Role"/>.
        /// </summary>
        /// <param name="role">The populated role entity containing updated values.</param>
        /// <returns>The updated <see cref="Role"/>.</returns>
        Task<Role> Update(Role role);
    }
}