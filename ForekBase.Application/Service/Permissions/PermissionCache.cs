// <copyright file="PermissionCache.cs" company="Forek ICT Services">
//     Copyright © Forek ICT Services.
// </copyright>
// Created By:      Itumeleng Oliphant - (on DESKTOP-72504AI)
// Created Date:    24/Sept/2025 13:11 PM
// Purpose:         Defines the PermissionCache.

#region Usings
using ForekBase.Application.Common.Interfaces;
using ForekBase.Domain.Entities.Permissions;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Caching.Memory;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
#endregion

namespace ForekBase.Application.Service.Permissions
{
    /// <summary>
    /// Defines caching operations for permissions, controller actions, and user roles.
    /// Provides methods to retrieve and invalidate cached permission-related data.
    /// </summary>
    public class PermissionCache : IPermissionCache
    {
        #region Fields
        private readonly IMemoryCache _cache;
        private readonly IUnitOfWork _unitOfWork;

        public Task<bool> AuthorizeAsync(HttpContext httpContext)
        {
            throw new NotImplementedException();
        }

        public Task EnsureInitializedAsync()
        {
            throw new NotImplementedException();
        }
        #endregion

        /// <summary>
        /// Retrieves the cached controller action for the specified controller and action name.
        /// </summary>
        /// <param name="controller">The name of the controller.</param>
        /// <param name="action">The name of the action.</param>
        /// <returns>
        /// A task that represents the asynchronous operation. 
        /// The task result contains the <see cref="ControllerAction"/> if found; otherwise, <c>null</c>.
        /// </returns>
        //public async Task<ControllerAction> GetControllerActionAsync(string controller, string action)
        //{
        //    string key = $"ControllerAction:{controller}:{action}";

        //    return await _cache.GetOrCreateAsync(key, async entry =>
        //    {
        //        entry.AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(10);
        //        return await _db.ControllerActions.FirstOrDefaultAsync(ca =>
        //            ca.ControllerName == controller && ca.ActionName == action);
        //    });
        //}

        /// <summary>
        /// Retrieves the cached role permissions for the specified controller action.
        /// </summary>
        /// <param name="controllerActionId">The unique identifier of the controller action.</param>
        /// <returns>
        /// A task that represents the asynchronous operation. 
        /// The task result contains a list of <see cref="RolePermission"/> objects if found; otherwise, <c>null</c>.
        /// </returns>
        //public async Task<List<RolePermission>> GetRolePermissionsForActionAsync(Guid controllerActionId)
        //{
        //    string key = $"RolePermissions:{controllerActionId}";

        //    return await _cache.GetOrCreateAsync(key, async entry =>
        //    {
        //        entry.AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(10);
        //        return await _db.RolePermissions
        //            .Include(rp => rp.Role)
        //            .Where(rp => rp.ControllerActionId == controllerActionId)
        //            .ToListAsync();
        //    });
        //}

        /// <summary>
        /// Retrieves the cached roles assigned to the specified user.
        /// </summary>
        /// <param name="username">The username of the user.</param>
        /// <returns>
        /// A task that represents the asynchronous operation. 
        /// The task result contains an array of role names if found; otherwise, <c>null</c>.
        /// </returns>
        //public async Task<string[]> GetUserRolesAsync(string username)
        //{
        //    string key = $"UserRoles:{username}";

        //    return await _cache.GetOrCreateAsync(key, async entry =>
        //    {
        //        entry.AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(10);
        //        return await _db.Users
        //            .Where(u => u.Username == username)
        //            .SelectMany(u => u.UserRoles.Select(ur => ur.Role.Name))
        //            .ToArrayAsync();
        //    });
        //}

        public void Invalidate()
        {
            throw new NotImplementedException();
        }


        /// <summary>
        /// Invalidates the cached controller action entry for the specified controller and action name.
        /// </summary>
        /// <param name="controller">The name of the controller.</param>
        /// <param name="action">The name of the action.</param>
        public void InvalidateControllerAction(string controller, string action)
        => _cache.Remove($"ControllerAction:{controller}:{action}");

        /// <summary>
        /// Invalidates the cached role permissions for the specified controller action.
        /// </summary>
        /// <param name="controllerActionId">The unique identifier of the controller action.</param>
        public void InvalidateRolePermissions(Guid controllerActionId)
         => _cache.Remove($"RolePermissions:{controllerActionId}");

        /// <summary>
        /// Invalidates the cached roles for the specified user.
        /// </summary>
        /// <param name="username">The username of the user.</param>
        public void InvalidateUserRoles(string username)
         => _cache.Remove($"UserRoles:{username}");

        public void OnReload(Action callback)
        {
            throw new NotImplementedException();
        }
    }
}
