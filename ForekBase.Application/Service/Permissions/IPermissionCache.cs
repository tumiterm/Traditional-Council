// <copyright file="IPermissionCache.cs" company="Forek ICT Services">
//     Copyright © Forek ICT Services.
// </copyright>
// Created By:      Itumeleng Oliphant - (on DESKTOP-72504AI)
// Created Date:    24/Sept/2025 13:10 PM
// Purpose:         Defines the IPermissionCache.

#region Usings
using System;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
#endregion

namespace ForekBase.Application.Service.Permissions
{
    /// <summary>
    /// Provides a fast in-memory cache of role/action permissions.
    /// </summary>
    public interface IPermissionCache
    {
        /// <summary>
        /// Ensures the cache is fully loaded (idempotent).
        /// </summary>
        Task EnsureInitializedAsync();

        /// <summary>
        /// Authorizes the current request based on cached configuration.
        /// </summary>
        /// <param name="httpContext">The request context.</param>
        /// <returns>True if authorized; otherwise false.</returns>
        Task<bool> AuthorizeAsync(HttpContext httpContext);

        /// <summary>
        /// Invalidates the cached permission graph (triggers reload on next request).
        /// </summary>
        void Invalidate();

        /// <summary>
        /// Registers a callback to be invoked after a cache rebuild (optional).
        /// </summary>
        void OnReload(Action callback);
    }
}
