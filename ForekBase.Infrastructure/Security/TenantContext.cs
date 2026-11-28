// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Purpose:         Defines the TenantContext class

#region Usings
using ForekBase.Application.Common.Interfaces;
using Microsoft.AspNetCore.Http;
using System;
using System.Threading;
#endregion

namespace ForekBase.Infrastructure.Security
{
    /// <summary>
    /// Resolves the current tenant from the signed-in user's <c>tenantId</c> claim.
    /// </summary>
    /// <remarks>
    /// Suppression is held in an <see cref="AsyncLocal{T}"/> rather than an instance field so
    /// that it flows to everything running inside the <c>using</c> block — including the
    /// <c>ApplicationDbContext</c>, which reads it while building its query filters and may
    /// be a different scope's instance.
    /// </remarks>
    public sealed class TenantContext : ITenantContext
    {
        /// <summary>Claim carrying the tenant, as written by AuthController at sign-in.</summary>
        private const string TenantClaimType = "tenantId";

        /// <summary>
        /// Suppression depth for the current logical call context. Counted rather than
        /// boolean so nested suppressions restore correctly.
        /// </summary>
        private static readonly AsyncLocal<int> SuppressionDepth = new();

        private readonly IHttpContextAccessor _httpContextAccessor;

        /// <summary>
        /// Initializes a new instance of the <see cref="TenantContext"/> class.
        /// </summary>
        /// <param name="httpContextAccessor">Accessor for the current request, if any.</param>
        /// <exception cref="ArgumentNullException">Thrown if <paramref name="httpContextAccessor"/> is null.</exception>
        public TenantContext(IHttpContextAccessor httpContextAccessor)
        {
            _httpContextAccessor = httpContextAccessor ?? throw new ArgumentNullException(nameof(httpContextAccessor));
        }

        /// <inheritdoc />
        public Guid? CurrentTenantId
        {
            get
            {
                var value = _httpContextAccessor.HttpContext?.User?.FindFirst(TenantClaimType)?.Value;

                return Guid.TryParse(value, out var tenantId) && tenantId != Guid.Empty
                    ? tenantId
                    : null;
            }
        }

        /// <inheritdoc />
        public bool IsFilterSuppressed => SuppressionDepth.Value > 0;

        /// <inheritdoc />
        public IDisposable SuppressFilter()
        {
            SuppressionDepth.Value++;
            return new SuppressionHandle();
        }

        /// <summary>Restores tenant filtering when disposed.</summary>
        private sealed class SuppressionHandle : IDisposable
        {
            private bool _disposed;

            /// <inheritdoc />
            public void Dispose()
            {
                if (_disposed)
                {
                    return;
                }

                _disposed = true;

                if (SuppressionDepth.Value > 0)
                {
                    SuppressionDepth.Value--;
                }
            }
        }
    }
}
