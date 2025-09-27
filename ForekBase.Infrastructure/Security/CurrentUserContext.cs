using ForekBase.Application.Common.Interfaces;
using Microsoft.AspNetCore.Http;
using System;
using System.Security.Claims;

namespace ForekBase.Infrastructure.Security
{
    /// <summary>
    /// Default implementation of <see cref="ICurrentUserContext"/> reading from the current HTTP context.
    /// </summary>
    public sealed class CurrentUserContext : ICurrentUserContext
    {
        private readonly IHttpContextAccessor _httpContextAccessor;

        public CurrentUserContext(IHttpContextAccessor httpContextAccessor)
        {
            _httpContextAccessor = httpContextAccessor ?? throw new ArgumentNullException(nameof(httpContextAccessor));
        }

        public ClaimsPrincipal Principal => _httpContextAccessor.HttpContext?.User ?? new ClaimsPrincipal();

        public bool IsAuthenticated => Principal?.Identity?.IsAuthenticated == true;

        public Guid GetUserId()
        {
            // Try common claim types
            var val = Principal?.FindFirst(ClaimTypes.NameIdentifier)?.Value
                      ?? Principal?.FindFirst("sub")?.Value
                      ?? Principal?.FindFirst("user_id")?.Value;

            return Guid.TryParse(val, out var id) ? id : Guid.Empty;
        }
    }
}