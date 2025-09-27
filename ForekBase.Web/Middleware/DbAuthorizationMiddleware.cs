using ForekBase.Application.Service.Permissions;
using ForekBase.Web.Security;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using System;
using System.Net;
using System.Threading.Tasks;

namespace ForekBase.Web.Middleware
{
    /// <summary>
    /// Centralized DB-driven authorization middleware.
    /// </summary>
    public sealed class DbAuthorizationMiddleware
    {
        private readonly RequestDelegate _next;
        private readonly ILogger<DbAuthorizationMiddleware> _logger;

        public DbAuthorizationMiddleware(RequestDelegate next, ILogger<DbAuthorizationMiddleware> logger)
        {
            _next = next ?? throw new ArgumentNullException(nameof(next));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        }

        public async Task InvokeAsync(HttpContext context, IPermissionCache permissionCache)
        {
            // Skip static files, diagnostics, health endpoints etc. (tune as needed)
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