// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Purpose:         Defines the CouncilContext class

#region Usings
using ForekBase.Application.Common.Interfaces;
using Microsoft.AspNetCore.Http;
using System;
using System.Threading;
#endregion

namespace ForekBase.Infrastructure.Security
{
    /// <summary>
    /// Resolves the council the signed-in user is confined to, from their <c>councilId</c>
    /// claim.
    /// </summary>
    /// <remarks>
    /// Deliberately a near-copy of <see cref="TenantContext"/>: the same claim-reading, the
    /// same counted <see cref="AsyncLocal{T}"/> suppression, for the same reason — the
    /// suppression has to flow to the <c>ApplicationDbContext</c> that builds the query
    /// filters, which may be a different scope's instance. The one difference that matters is
    /// that an absent claim here means "not confined to one council", whereas an absent tenant
    /// claim means "no tenant", which matches nothing.
    /// </remarks>
    public sealed class CouncilContext : ICouncilContext
    {
        /// <summary>Claim carrying the council, as written by AuthController at sign-in.</summary>
        private const string CouncilClaimType = "councilId";

        /// <summary>
        /// Suppression depth for the current logical call context. Counted rather than
        /// boolean so nested suppressions restore correctly.
        /// </summary>
        private static readonly AsyncLocal<int> SuppressionDepth = new();

        private readonly IHttpContextAccessor _httpContextAccessor;

        /// <summary>
        /// Initializes a new instance of the <see cref="CouncilContext"/> class.
        /// </summary>
        /// <param name="httpContextAccessor">Accessor for the current request, if any.</param>
        /// <exception cref="ArgumentNullException">Thrown if <paramref name="httpContextAccessor"/> is null.</exception>
        public CouncilContext(IHttpContextAccessor httpContextAccessor)
        {
            _httpContextAccessor = httpContextAccessor ?? throw new ArgumentNullException(nameof(httpContextAccessor));
        }

        /// <inheritdoc />
        public Guid? CurrentCouncilId
        {
            get
            {
                var value = _httpContextAccessor.HttpContext?.User?.FindFirst(CouncilClaimType)?.Value;

                return Guid.TryParse(value, out var councilId) && councilId != Guid.Empty
                    ? councilId
                    : null;
            }
        }

        /// <inheritdoc />
        public bool IsCouncilScoped => CurrentCouncilId != null;

        /// <inheritdoc />
        public bool IsFilterSuppressed => SuppressionDepth.Value > 0;

        /// <inheritdoc />
        public IDisposable SuppressFilter()
        {
            SuppressionDepth.Value++;
            return new SuppressionHandle();
        }

        /// <summary>Restores council filtering when disposed.</summary>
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
