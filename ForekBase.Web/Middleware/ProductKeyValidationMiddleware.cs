using ForekBase.Application.Common.Interfaces.Licensing;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using System;
using System.Threading.Tasks;

namespace ForekBase.Web.Middleware
{
    public class ProductKeyValidationMiddleware
    {
        private readonly RequestDelegate _next;
        private readonly ILogger<ProductKeyValidationMiddleware> _logger;

        public ProductKeyValidationMiddleware(RequestDelegate next, ILogger<ProductKeyValidationMiddleware> logger)
        {
            _next = next;
            _logger = logger;
        }

        public async Task Invoke(HttpContext context, IProductKeyService productKeyService, IConfiguration config)
        {
            var skip = config.GetValue<bool>("License:SkipValidation");
            if (skip)
            {
                await _next(context);
                return;
            }

            var path = context.Request.Path.Value?.ToLowerInvariant() ?? "";

            // Licence activation and sign-in must stay reachable, or an unlicensed tenant
            // could never reach the page that licenses it.
            if (path.StartsWith("/license") ||
                path.StartsWith("/auth") ||
                path.StartsWith("/health") ||
                IsStaticAsset(context, path))
            {
                await _next(context);
                return;
            }

            if (!await productKeyService.HasValidActiveAsync())
            {
                if (!path.StartsWith("/license/activate"))
                {
                    _logger.LogDebug("No valid product key. Redirecting to activation page.");
                    context.Response.Redirect("/License/Activate");
                    return;
                }
            }

            await _next(context);
        }

        /// <summary>
        /// Determines whether the request targets a static asset rather than an MVC action.
        /// </summary>
        /// <remarks>
        /// Replaces a <c>path.Contains(".")</c> test, which let <i>any</i> dotted path skip
        /// licence enforcement entirely — including real actions reached with a dot in a
        /// route value, for example an email address or a filename as an id.
        /// <para>
        /// A request that routing matched to an endpoint is an application request, whatever
        /// its path looks like. Only unmatched requests under the known asset folders are
        /// treated as static.
        /// </para>
        /// </remarks>
        private static bool IsStaticAsset(HttpContext context, string path)
        {
            // Matched by routing, so it is an MVC endpoint and must be licence-checked.
            if (context.GetEndpoint() is not null)
            {
                return false;
            }

            return path.StartsWith("/css")
                   || path.StartsWith("/js")
                   || path.StartsWith("/images")
                   || path.StartsWith("/lib")
                   || path.StartsWith("/basetheme")
                   || path.StartsWith("/favicon.ico");
        }
    }

    public static class ProductKeyValidationMiddlewareExtensions
    {
        public static IApplicationBuilder UseProductKeyValidation(this IApplicationBuilder app)
            => app.UseMiddleware<ProductKeyValidationMiddleware>();
    }
}