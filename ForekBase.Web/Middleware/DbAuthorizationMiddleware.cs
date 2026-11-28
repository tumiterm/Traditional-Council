// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Created By:      IF Oliphant (on IFOliphantPC)
// Created Date:    28/Sept/2025 07:54 AM
// Purpose:         Defines the DbAuthorizationMiddleware class

#region Usings
using ForekBase.Application.Service.Permissions;
using ForekBase.Application.Common.Security;
using System.Net;
#endregion
namespace ForekBase.Web.Middleware
{
    /// <summary>
    /// Centralized DB-driven authorization middleware.
    /// </summary>
    public sealed class DbAuthorizationMiddleware
    {
        #region Private Fields
        private readonly RequestDelegate _next;
        private readonly ILogger<DbAuthorizationMiddleware> _logger;
        #endregion

        /// <summary>
        /// Initializes a new instance of the DbAuthorizationMiddleware class with the specified request delegate and
        /// logger.
        /// </summary>
        /// <param name="next">The next middleware delegate in the HTTP request pipeline. Cannot be null.</param>
        /// <param name="logger">The logger used to record middleware operations and authorization events. Cannot be null.</param>
        /// <exception cref="ArgumentNullException">Thrown if either next or logger is null.</exception>
        public DbAuthorizationMiddleware(RequestDelegate next, ILogger<DbAuthorizationMiddleware> logger)
        {
            _next = next ?? throw new ArgumentNullException(nameof(next));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        }

        /// <summary>
        /// Processes an HTTP request by evaluating authorization policies and invoking the next middleware in the
        /// pipeline if access is permitted.
        /// </summary>
        /// <remarks>Requests for static resources (such as CSS, JavaScript, images) and health checks are
        /// excluded from authorization checks. Endpoints marked with the AllowAnonymousDbAttribute are also excluded.
        /// If authorization fails or an error occurs during evaluation, the response status is set to 403 Forbidden and
        /// the request is not passed to subsequent middleware.</remarks>
        /// <param name="context">The HTTP context for the current request. Provides access to request and response information.</param>
        /// <param name="permissionCache">The permission cache used to evaluate whether the current request is authorized.</param>
        /// <returns>A task that represents the asynchronous operation of processing the HTTP request.</returns>
        public async Task InvokeAsync(HttpContext context, IPermissionCache permissionCache)
        {
            var path = context.Request.Path.Value;
            if (string.IsNullOrWhiteSpace(path) ||
                path.StartsWith("/css", StringComparison.OrdinalIgnoreCase) ||
                path.StartsWith("/js", StringComparison.OrdinalIgnoreCase) ||
                path.StartsWith("/images", StringComparison.OrdinalIgnoreCase) ||
                path.StartsWith("/health", StringComparison.OrdinalIgnoreCase))
            {
                await _next(context);
                return;
            }

            var endpoint = context.GetEndpoint();
            if (endpoint?.Metadata.GetMetadata<AllowAnonymousDbAttribute>() != null)
            {
                await _next(context);
                return;
            }

            bool authorized;
            try
            {
                authorized = await permissionCache.AuthorizeAsync(context);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Authorization evaluation failed. Denying access.");
                context.Response.StatusCode = (int)HttpStatusCode.Forbidden;
                await context.Response.WriteAsync("Access denied.");
                return;
            }

            if (!authorized)
            {
                context.Response.StatusCode = (int)HttpStatusCode.Forbidden;
                await context.Response.WriteAsync("Access denied.");
                return;
            }

            await _next(context);
        }
    }
}