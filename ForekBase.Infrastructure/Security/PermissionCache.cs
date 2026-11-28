// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Purpose:         Defines the PermissionCache class

#region Usings
using ForekBase.Application.Common.Interfaces;
using ForekBase.Application.Service.Permissions;
using ForekBase.Domain.Entities.Permissions;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Claims;
using System.Threading;
using System.Threading.Tasks;
#endregion

namespace ForekBase.Infrastructure.Security
{
    /// <summary>
    /// In-memory cache of <c>controller:action:verb</c> to the set of role ids allowed to
    /// invoke it, used for per-request authorization.
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>Must be registered as a singleton.</b> It was previously registered scoped while
    /// holding its state in instance fields, so a fresh instance per request meant
    /// <see cref="EnsureInitializedAsync"/> re-read every <c>ControllerAction</c>,
    /// <c>RolePermission</c> and <c>Role</c> row from SQL on every single HTTP request —
    /// three full table reads per request, plus a fourth for the user's roles. Nothing was
    /// ever actually cached.
    /// </para>
    /// <para>
    /// Being a singleton, this type must not depend on scoped services such as
    /// <c>ICurrentUserContext</c> or <c>IUnitOfWork</c> (a captive dependency). The
    /// request principal is read from the <see cref="HttpContext"/> passed to
    /// <see cref="AuthorizeAsync"/>, and database work happens inside a scope created
    /// per operation.
    /// </para>
    /// <para>
    /// The permission graph is held as an immutable <see cref="Snapshot"/> swapped
    /// atomically, so readers never observe a half-rebuilt graph. The user-to-roles lookup
    /// is cached briefly so role changes take effect without a restart.
    /// </para>
    /// </remarks>
    public sealed class PermissionCache : IPermissionCache
    {
        #region Fields

        /// <summary>How long a user's role set is cached before being re-read.</summary>
        private static readonly TimeSpan UserRoleCacheDuration = TimeSpan.FromSeconds(60);

        private readonly IServiceScopeFactory _serviceScopeFactory;
        private readonly IMemoryCache _memoryCache;
        private readonly ILogger<PermissionCache> _logger;
        private readonly SemaphoreSlim _reloadGate = new(1, 1);

        private volatile Snapshot _snapshot = Snapshot.Empty;
        private Action _reloadCallback;

        /// <summary>
        /// Bumped by <see cref="Invalidate"/> and mixed into user-role cache keys, which
        /// abandons every previously cached role set without enumerating the cache.
        /// </summary>
        private int _generation;

        #endregion

        /// <summary>
        /// Initializes a new instance of the <see cref="PermissionCache"/> class.
        /// </summary>
        /// <param name="serviceScopeFactory">Factory used to resolve a scoped unit of work.</param>
        /// <param name="memoryCache">Shared cache holding per-user role sets.</param>
        /// <param name="logger">Logger for cache and authorization events.</param>
        /// <exception cref="ArgumentNullException">Thrown if any argument is null.</exception>
        public PermissionCache(
            IServiceScopeFactory serviceScopeFactory,
            IMemoryCache memoryCache,
            ILogger<PermissionCache> logger)
        {
            _serviceScopeFactory = serviceScopeFactory ?? throw new ArgumentNullException(nameof(serviceScopeFactory));
            _memoryCache = memoryCache ?? throw new ArgumentNullException(nameof(memoryCache));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        }

        /// <summary>
        /// Ensures the permission graph is loaded. Idempotent and safe to call concurrently.
        /// </summary>
        public async Task EnsureInitializedAsync()
        {
            if (_snapshot.IsLoaded)
            {
                return;
            }

            await _reloadGate.WaitAsync().ConfigureAwait(false);
            try
            {
                // Another caller may have loaded it while this one waited.
                if (_snapshot.IsLoaded)
                {
                    return;
                }

                _snapshot = await LoadSnapshotAsync().ConfigureAwait(false);
            }
            finally
            {
                _reloadGate.Release();
            }

            _reloadCallback?.Invoke();
        }

        /// <summary>
        /// Discards the cached permission graph and every cached user-role set. The graph is
        /// rebuilt on the next authorization check.
        /// </summary>
        public void Invalidate()
        {
            _snapshot = Snapshot.Empty;
            Interlocked.Increment(ref _generation);
            _logger.LogInformation("Permission cache invalidated.");
        }

        /// <summary>
        /// Registers a callback invoked after each successful rebuild.
        /// </summary>
        /// <param name="callback">The callback to invoke.</param>
        public void OnReload(Action callback) => _reloadCallback = callback;

        /// <summary>
        /// Determines whether the current request is permitted.
        /// </summary>
        /// <param name="httpContext">The request to authorize.</param>
        /// <returns><see langword="true"/> if permitted; otherwise <see langword="false"/>.</returns>
        /// <exception cref="ArgumentNullException">Thrown if <paramref name="httpContext"/> is null.</exception>
        public async Task<bool> AuthorizeAsync(HttpContext httpContext)
        {
            ArgumentNullException.ThrowIfNull(httpContext);

            await EnsureInitializedAsync().ConfigureAwait(false);

            // No matched endpoint: there is nothing to authorize and routing will 404.
            if (httpContext.GetEndpoint() is null)
            {
                return true;
            }

            var routeValues = httpContext.GetRouteData()?.Values;
            var controller = routeValues is not null && routeValues.TryGetValue("controller", out var c)
                ? c?.ToString()
                : null;
            var action = routeValues is not null && routeValues.TryGetValue("action", out var a)
                ? a?.ToString()
                : null;

            if (string.IsNullOrWhiteSpace(controller) || string.IsNullOrWhiteSpace(action))
            {
                // A matched non-MVC endpoint (for example a SignalR hub) has no row in the
                // permission table, so it cannot be role-checked here. Previously these
                // were allowed unconditionally, which left every such endpoint open; they
                // now at least require an authenticated user. Role-level control for these
                // belongs on the endpoint itself via an authorization policy.
                var authenticated = IsAuthenticated(httpContext);
                if (!authenticated)
                {
                    _logger.LogDebug(
                        "Denied anonymous request to non-MVC endpoint {Path}.", httpContext.Request.Path);
                }

                return authenticated;
            }

            var snapshot = _snapshot;
            var method = httpContext.Request.Method;

            var exactKey = BuildKey(controller, action, method);
            var anyVerbKey = BuildKey(controller, action, ControllerActionDiscoveryHostedService.AnyHttpMethod);

            if (snapshot.PublicEndpoints.Contains(exactKey) || snapshot.PublicEndpoints.Contains(anyVerbKey))
            {
                return true;
            }

            if (!snapshot.ActionRoles.TryGetValue(exactKey, out var allowedRoles) &&
                !snapshot.ActionRoles.TryGetValue(anyVerbKey, out allowedRoles))
            {
                // Fail closed: an action nobody has been granted is denied. A newly added
                // endpoint lands here until a role is granted it.
                _logger.LogWarning("No authorization mapping for endpoint {EndpointKey}. Access denied.", exactKey);
                return false;
            }

            if (!IsAuthenticated(httpContext))
            {
                return false;
            }

            var userId = GetUserId(httpContext);
            if (userId == Guid.Empty)
            {
                _logger.LogWarning("Authenticated principal carries no usable user id claim. Access denied.");
                return false;
            }

            var userRoles = await GetUserRoleIdsAsync(userId).ConfigureAwait(false);
            if (userRoles.Count == 0)
            {
                _logger.LogDebug("User {UserId} has no active roles. Access denied for {EndpointKey}.", userId, exactKey);
                return false;
            }

            foreach (var roleId in userRoles)
            {
                if (allowedRoles.Contains(roleId))
                {
                    return true;
                }
            }

            return false;
        }

        #region Private Methods

        /// <summary>
        /// Reads the permission graph from the database into an immutable snapshot.
        /// </summary>
        private async Task<Snapshot> LoadSnapshotAsync()
        {
            _logger.LogInformation("Loading permission cache...");

            using var scope = _serviceScopeFactory.CreateScope();
            var uow = scope.ServiceProvider.GetRequiredService<IUnitOfWork>();

            var controllerActions = await uow.ControllerAction.GetAllAsync<ControllerAction>().ConfigureAwait(false)
                                    ?? new List<ControllerAction>();
            var rolePermissions = await uow.RolePermission.GetAllAsync<RolePermission>().ConfigureAwait(false)
                                  ?? new List<RolePermission>();
            var roles = await uow.Role.GetAllAsync<Role>().ConfigureAwait(false)
                        ?? new List<Role>();

            // An inactive role must not grant anything, which the previous implementation
            // loaded but never applied.
            var activeRoleIds = roles.Where(r => r.IsActive).Select(r => r.Id).ToHashSet();

            var grantsByAction = rolePermissions
                .Where(rp => rp.IsActive && activeRoleIds.Contains(rp.RoleId))
                .GroupBy(rp => rp.ControllerActionId)
                .ToDictionary(g => g.Key, g => g.Select(rp => rp.RoleId).ToHashSet());

            var actionRoles = new Dictionary<string, HashSet<Guid>>(StringComparer.OrdinalIgnoreCase);
            var publicEndpoints = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            foreach (var controllerAction in controllerActions)
            {
                if (!controllerAction.IsActive)
                {
                    continue;
                }

                var key = BuildKey(controllerAction.ControllerName, controllerAction.ActionName, controllerAction.HttpMethod);

                if (!controllerAction.IsSecured)
                {
                    publicEndpoints.Add(key);
                    continue;
                }

                if (!grantsByAction.TryGetValue(controllerAction.Id, out var grantedRoles))
                {
                    continue;
                }

                if (actionRoles.TryGetValue(key, out var merged))
                {
                    // Duplicate rows for one endpoint: union their grants.
                    merged.UnionWith(grantedRoles);
                }
                else
                {
                    actionRoles[key] = new HashSet<Guid>(grantedRoles);
                }
            }

            var snapshot = new Snapshot(actionRoles, publicEndpoints);

            _logger.LogInformation(
                "Permission cache loaded. Secured endpoints with grants: {Secured}, public endpoints: {Public}.",
                actionRoles.Count, publicEndpoints.Count);

            return snapshot;
        }

        /// <summary>
        /// Returns the active role ids for a user, cached briefly.
        /// </summary>
        private async Task<IReadOnlyCollection<Guid>> GetUserRoleIdsAsync(Guid userId)
        {
            var cacheKey = $"permissioncache:userroles:{Volatile.Read(ref _generation)}:{userId}";

            if (_memoryCache.TryGetValue(cacheKey, out IReadOnlyCollection<Guid> cached) && cached is not null)
            {
                return cached;
            }

            using var scope = _serviceScopeFactory.CreateScope();
            var uow = scope.ServiceProvider.GetRequiredService<IUnitOfWork>();

            var roleIds = await uow.UserRole.GetAllByAsync<UserRole, Guid>(
                filter: ur => ur.UserId == userId && ur.IsActive,
                selector: ur => ur.RoleId).ConfigureAwait(false);

            IReadOnlyCollection<Guid> result = roleIds is null
                ? Array.Empty<Guid>()
                : roleIds.Distinct().ToArray();

            _memoryCache.Set(cacheKey, result, UserRoleCacheDuration);

            return result;
        }

        /// <summary>Indicates whether the request carries an authenticated identity.</summary>
        private static bool IsAuthenticated(HttpContext httpContext)
            => httpContext.User?.Identity?.IsAuthenticated == true;

        /// <summary>Reads the user id from the request principal.</summary>
        private static Guid GetUserId(HttpContext httpContext)
        {
            var principal = httpContext.User;
            var value = principal?.FindFirst(ClaimTypes.NameIdentifier)?.Value
                        ?? principal?.FindFirst("sub")?.Value
                        ?? principal?.FindFirst("user_id")?.Value;

            return Guid.TryParse(value, out var id) ? id : Guid.Empty;
        }

        /// <summary>
        /// Builds the canonical permission key. Must stay in step with
        /// <see cref="ControllerActionDiscoveryHostedService.BuildKey"/>.
        /// </summary>
        private static string BuildKey(string controller, string action, string httpMethod)
            => ControllerActionDiscoveryHostedService.BuildKey(controller, action, httpMethod);

        /// <summary>
        /// An immutable view of the permission graph, swapped in atomically on reload.
        /// </summary>
        private sealed class Snapshot
        {
            /// <summary>An unloaded snapshot that denies everything secured.</summary>
            public static readonly Snapshot Empty = new();

            private Snapshot()
            {
                ActionRoles = new Dictionary<string, HashSet<Guid>>(StringComparer.OrdinalIgnoreCase);
                PublicEndpoints = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                IsLoaded = false;
            }

            public Snapshot(Dictionary<string, HashSet<Guid>> actionRoles, HashSet<string> publicEndpoints)
            {
                ActionRoles = actionRoles;
                PublicEndpoints = publicEndpoints;
                IsLoaded = true;
            }

            /// <summary>Endpoint key to the role ids granted it.</summary>
            public Dictionary<string, HashSet<Guid>> ActionRoles { get; }

            /// <summary>Endpoint keys explicitly marked unsecured.</summary>
            public HashSet<string> PublicEndpoints { get; }

            /// <summary>Indicates whether this snapshot was built from the database.</summary>
            public bool IsLoaded { get; }
        }

        #endregion
    }
}
