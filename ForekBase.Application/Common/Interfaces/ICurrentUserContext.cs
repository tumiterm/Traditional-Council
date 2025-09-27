using System;
using System.Security.Claims;

namespace ForekBase.Application.Common.Interfaces
{
    /// <summary>
    /// Provides access to the currently authenticated user information.
    /// </summary>
    public interface ICurrentUserContext
    {
        /// <summary>
        /// Gets the authenticated user identifier (Guid) or Guid.Empty if unavailable.
        /// </summary>
        Guid GetUserId();

        /// <summary>
        /// Gets the underlying <see cref="ClaimsPrincipal"/>.
        /// </summary>
        ClaimsPrincipal Principal { get; }

        /// <summary>
        /// Indicates whether a user is authenticated.
        /// </summary>
        bool IsAuthenticated { get; }
    }
}