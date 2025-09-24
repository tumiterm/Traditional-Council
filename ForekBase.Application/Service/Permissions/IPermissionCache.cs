// <copyright file="IPermissionCache.cs" company="Forek ICT Services">
//     Copyright © Forek ICT Services.
// </copyright>
// Created By:      Itumeleng Oliphant - (on DESKTOP-72504AI)
// Created Date:    24/Sept/2025 13:10 PM
// Purpose:         Defines the IPermissionCache.

#region Usings
using ForekBase.Domain.Entities.Permissions;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
#endregion

namespace ForekBase.Application.Service.Permissions
{
    /// <summary>
    /// Defines caching operations for permissions, controller actions, and user roles.
    /// Provides methods to retrieve and invalidate cached permission-related data.
    /// </summary>
    public interface IPermissionCache
    {
        /// <summary>
        /// Retrieves the cached controller action for the specified controller and action name.
        /// </summary>
        /// <param name="controller">The name of the controller.</param>
        /// <param name="action">The name of the action.</param>
        /// <returns>
        /// A task that represents the asynchronous operation. 
        /// The task result contains the <see cref="ControllerAction"/> if found; otherwise, <c>null</c>.
        /// </returns>
        Task<ControllerAction?> GetControllerActionAsync(string controller, string action);

        /// <summary>
        /// Retrieves the cached roles assigned to the specified user.
        /// </summary>
        /// <param name="username">The username of the user.</param>
        /// <returns>
        /// A task that represents the asynchronous operation. 
        /// The task result contains an array of role names if found; otherwise, <c>null</c>.
        /// </returns>
        Task<string[]?> GetUserRolesAsync(string username);

        /// <summary>
        /// Retrieves the cached role permissions for the specified controller action.
        /// </summary>
        /// <param name="controllerActionId">The unique identifier of the controller action.</param>
        /// <returns>
        /// A task that represents the asynchronous operation. 
        /// The task result contains a list of <see cref="RolePermission"/> objects if found; otherwise, <c>null</c>.
        /// </returns>
        Task<List<RolePermission>?> GetRolePermissionsForActionAsync(int controllerActionId);

        /// <summary>
        /// Invalidates the cached controller action entry for the specified controller and action name.
        /// </summary>
        /// <param name="controller">The name of the controller.</param>
        /// <param name="action">The name of the action.</param>
        void InvalidateControllerAction(string controller, string action);

        /// <summary>
        /// Invalidates the cached roles for the specified user.
        /// </summary>
        /// <param name="username">The username of the user.</param>
        void InvalidateUserRoles(string username);

        /// <summary>
        /// Invalidates the cached role permissions for the specified controller action.
        /// </summary>
        /// <param name="controllerActionId">The unique identifier of the controller action.</param>
        void InvalidateRolePermissions(Guid controllerActionId);
    }
}
