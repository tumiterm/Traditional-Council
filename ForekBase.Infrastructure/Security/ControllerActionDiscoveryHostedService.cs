
#region Usings
using ForekBase.Application.Common.Interfaces;
using ForekBase.Domain.Entities.Permissions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Routing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
#endregion

namespace ForekBase.Infrastructure.Security
{
    /// <summary>
    /// Scans controller actions at startup and persists new definitions in the ControllerAction table.
    /// </summary>
    public sealed class ControllerActionDiscoveryHostedService : IHostedService
    {
        #region Fields
        private readonly IServiceProvider _sp;
        private readonly ILogger<ControllerActionDiscoveryHostedService> _logger;
        #endregion

        public ControllerActionDiscoveryHostedService(IServiceProvider sp, ILogger<ControllerActionDiscoveryHostedService> logger)
        {
            _sp = sp;
            _logger = logger;
        }

        public async Task StartAsync(CancellationToken cancellationToken)
        {
            using var scope = _sp.CreateScope();
            var uow = scope.ServiceProvider.GetRequiredService<IUnitOfWork>();

            try
            {
                var existing = await uow.ControllerAction.GetAllAsync<ControllerAction>();
                var existingKeys = existing?.Select(e =>
                    (e.ControllerName + "|" + e.ActionName + "|" + (e.HttpMethod ?? "GET")).ToLowerInvariant())
                    .ToHashSet() ?? new HashSet<string>();

                var controllers = Assembly.GetEntryAssembly()
                    .GetTypes()
                    .Where(t => !t.IsAbstract && typeof(ControllerBase).IsAssignableFrom(t))
                    .ToList();

                int added = 0;
                foreach (var ctrl in controllers)
                {
                    var methods = ctrl.GetMethods(BindingFlags.Instance | BindingFlags.Public)
                        .Where(m => m.IsDefined(typeof(HttpMethodAttribute), true) ||
                                    m.ReturnType != typeof(void)); // Basic heuristic

                    var controllerName = ctrl.Name.Replace("Controller", "");
                    foreach (var method in methods)
                    {
                        var httpAttrs = method.GetCustomAttributes<HttpMethodAttribute>(true)
                                              .ToList();

                        var httpMethods = (httpAttrs.Count == 0
                            ? new[] { "GET" }
                            : httpAttrs.SelectMany(a => a.HttpMethods)).Distinct(StringComparer.OrdinalIgnoreCase);

                        var allowAnon = method.GetCustomAttribute<AllowAnonymousAttribute>(true) != null ||
                                        ctrl.GetCustomAttribute<AllowAnonymousAttribute>(true) != null;

                        foreach (var verb in httpMethods)
                        {
                            string key = (controllerName + "|" + method.Name + "|" + verb.ToUpperInvariant()).ToLowerInvariant();
                            if (existingKeys.Contains(key))
                                continue;

                            var entity = new ControllerAction
                            {
                                Id = Guid.NewGuid(),
                                ControllerName = controllerName,
                                ActionName = method.Name,
                                HttpMethod = verb.ToUpperInvariant(),
                                //IsSecured = !allowAnon,
                                IsActive = true,
                                Name = $"{controllerName}.{method.Name}"
                            };

                            await uow.ControllerAction.CreateEntityAsync(entity);
                            added++;
                        }
                    }
                }

                if (added > 0)
                {
                    var save = await uow.SaveChangesAsync();
                    if (save.IsError)
                        _logger.LogWarning("Action discovery saved with errors: {Error}", save.ErrorDescription);
                    else
                        _logger.LogInformation("Discovered and saved {Count} new controller actions.", added);
                }
                else
                {
                    _logger.LogInformation("No new controller actions discovered.");
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error during controller action discovery.");
            }
        }

        public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
    }
}