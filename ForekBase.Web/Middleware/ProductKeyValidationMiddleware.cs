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
            if (path.StartsWith("/license") ||
                path.StartsWith("/auth") ||
                path.StartsWith("/css") ||
                path.StartsWith("/js") ||
                path.StartsWith("/images") ||
                path.Contains(".") ) // static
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
    }

    public static class ProductKeyValidationMiddlewareExtensions
    {
        public static IApplicationBuilder UseProductKeyValidation(this IApplicationBuilder app)
            => app.UseMiddleware<ProductKeyValidationMiddleware>();
    }
}