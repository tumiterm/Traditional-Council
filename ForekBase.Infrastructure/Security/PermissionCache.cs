using ForekBase.Application.Common.Interfaces;
using ForekBase.Application.Service.Permissions;
using ForekBase.Domain.Entities.Permissions;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Primitives;
using System;
using System.Collections.Concurrent;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using static System.Collections.Specialized.BitVector32;

namespace ForekBase.Infrastructure.Security
{
    /// <summary>
    /// In-memory cache of ControllerAction -> AllowedRoleIds for fast authorization checks.
    /// </summary>
    public sealed class PermissionCache : IPermissionCache
    {
        private readonly IServiceScopeFactory _serviceScopeFactory;
        private readonly ICurrentUserContext _currentUser;
        private readonly ILogger<PermissionCache> _logger;
        private volatile bool _initialized;
        private int _reloading;
        private Action _reloadCallback;

        // Key = (controller:action:httpMethod) lowercased
        private ConcurrentDictionary<string, ConcurrentDictionary<Guid, byte>> _actionRoles =
            new(StringComparer.OrdinalIgnoreCase);

        // Endpoints explicitly marked anonymous (IsSecured = false)
        private ConcurrentDictionary<string, byte> _publicEndpoints =
            new(StringComparer.OrdinalIgnoreCase);

        public PermissionCache(IServiceScopeFactory serviceScopeFactory, ICurrentUserContext currentUser, ILogger<PermissionCache> logger)
        {
            _serviceScopeFactory = serviceScopeFactory ?? throw new ArgumentNullException(nameof(serviceScopeFactory));
            _currentUser = currentUser ?? throw new ArgumentNullException(nameof(currentUser));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        }

        public async Task EnsureInitializedAsync()
        {
            if (_initialized) return;
            await ReloadInternalAsync();
        }

        public void Invalidate()
        {
            _initialized = false;
            _logger.LogInformation("Permission cache invalidated.");
        }

        public void OnReload(Action callback) => _reloadCallback = callback;

        public async Task<bool> AuthorizeAsync(HttpContext httpContext)
        {
            await EnsureInitializedAsync();

            var routeValues = httpContext.GetRouteData()?.Values;
            if (!routeValues.TryGetValue("controller", out var cObj) ||
                !routeValues.TryGetValue("action", out var aObj))
            {
                // Non MVC endpoint (e.g. static files); allow
                return true;
            }

            string controller = cObj?.ToString() ?? string.Empty;
            string action = aObj?.ToString() ?? string.Empty;
            string method = httpContext.Request.Method;

            string key = BuildKey(controller, action, method);

            if (_publicEndpoints.ContainsKey(key))
                return true;

            if (!_currentUser.IsAuthenticated)
                return false;

            var userId = _currentUser.GetUserId();
            if (userId == Guid.Empty)
                return false;

            using (var scope = _serviceScopeFactory.CreateScope())
            {
                var uow = scope.ServiceProvider.GetRequiredService<IUnitOfWork>();

                var userRolez = await uow.UserRole.GetAllByAsync<UserRole, Guid>(
                    filter: ur => ur.UserId == userId,
                    selector: ur => ur.RoleId);

                if (userRolez == null || userRolez.Count == 0)
                    return false;

                if (_actionRoles.TryGetValue(key, out var allowedRoleMapz))
                {
                    foreach (var rid in userRolez)
                    {
                        if (allowedRoleMapz.ContainsKey(rid))
                            return true;
                    }
                    return false;
                }
            }

            _logger.LogWarning("No authorization mapping found for endpoint {EndpointKey}. Access denied.", key);
            return false;
        }

        private async Task ReloadInternalAsync()
        {
            if (Interlocked.Exchange(ref _reloading, 1) == 1)
            {
                while (!_initialized)
                    await Task.Delay(25);
                return;
            }

            try
            {
                _logger.LogInformation("Loading permission cache...");

                using (var scope = _serviceScopeFactory.CreateScope())
                {
                    var uow = scope.ServiceProvider.GetRequiredService<IUnitOfWork>();

                    var controllerActions = await uow.ControllerAction.GetAllAsync<ControllerAction>();
                    var rolePermissions = await uow.RolePermission.GetAllAsync<RolePermission>();
                    var roles = await uow.Role.GetAllAsync<Role>();

                    var tempActionRoles = new ConcurrentDictionary<string, ConcurrentDictionary<Guid, byte>>(StringComparer.OrdinalIgnoreCase);
                    var tempPublic = new ConcurrentDictionary<string, byte>(StringComparer.OrdinalIgnoreCase);

                    foreach (var ca in controllerActions ?? Enumerable.Empty<ControllerAction>())
                    {
                        string httpMethod = string.IsNullOrWhiteSpace(ca.HttpMethod) ? "GET" : ca.HttpMethod.ToUpperInvariant();
                        var key = BuildKey(ca.ControllerName, ca.ActionName, httpMethod);

                        if (ca.IsActive && !ca.IsSecured)
                        {
                            tempPublic[key] = 1;
                            continue;
                        }

                        var granted = rolePermissions?
                            .Where(rp => rp.ControllerActionId == ca.Id)
                            .Select(rp => rp.RoleId)
                            .Distinct()
                            .ToList();

                        if (granted != null && granted.Count > 0)
                        {
                            var map = new ConcurrentDictionary<Guid, byte>();
                            foreach (var gid in granted)
                                map.TryAdd(gid, 1);
                            tempActionRoles[key] = map;
                        }
                    }

                    _actionRoles = tempActionRoles;
                    _publicEndpoints = tempPublic;
                }

                _initialized = true;
                _logger.LogInformation("Permission cache loaded. Secured endpoints: {Secured} Public endpoints: {Public}",
                    _actionRoles.Count, _publicEndpoints.Count);

                _reloadCallback?.Invoke();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to load permission cache.");
                throw;
            }
            finally
            {
                Interlocked.Exchange(ref _reloading, 0);
            }
        }

        private static string BuildKey(string controller, string action, string method)
            => $"{controller}:{action}:{method}".ToLowerInvariant();
    }






























}