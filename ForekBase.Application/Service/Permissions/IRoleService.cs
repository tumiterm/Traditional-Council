using ForekBase.Domain.Entities.Common;
using ForekBase.Domain.Entities.ViewModels;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ForekBase.Application.Service.Permissions
{
    /// <summary>
    /// Provides contract methods for managing roles within the application.
    /// </summary>
    public interface IRoleService
    {
        /// <summary>
        /// Adds a new role to the system.
        /// </summary>
        /// <param name="roleViewModel">The role details to add.</param>
        /// <returns>A <see cref="ValidationResponse"/> indicating the result of the operation.</returns>
        Task<ValidationResponse> AddRoleAsync(RoleViewModel roleViewModel);

        /// <summary>
        /// Updates an existing role in the system.
        /// </summary>
        /// <param name="roleViewModel">The updated role details.</param>
        /// <returns>A <see cref="ValidationResponse"/> indicating the result of the operation.</returns>
        Task<ValidationResponse> UpdateRoleAsync(RoleViewModel roleViewModel);

        /// <summary>
        /// Deletes a role from the system.
        /// </summary>
        /// <param name="roleViewModel">The role to delete.</param>
        /// <returns>A <see cref="ValidationResponse"/> indicating the result of the operation.</returns>
        Task<ValidationResponse> DeleteRoleAsync(RoleViewModel roleViewModel);

        /// <summary>
        /// Retrieves all roles in the system.
        /// </summary>
        /// <returns>A collection of <see cref="RoleViewModel"/> representing all roles.</returns>
        Task<IEnumerable<RoleViewModel>> GetAllRolesAsync();

        /// <summary>
        /// Retrieves a role by its unique identifier.
        /// </summary>
        /// <param name="Id">The unique identifier of the role.</param>
        /// <returns>The <see cref="RoleViewModel"/> if found; otherwise, null.</returns>
        Task<RoleViewModel> GetRoleByIdAsync(Guid Id);

    }
}
