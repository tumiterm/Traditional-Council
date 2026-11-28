// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Purpose:         Defines the ControllerActionDiscoveryHostedService class

#region Usings
using ForekBase.Application.Common.Interfaces;
using ForekBase.Domain.Entities.Permissions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc.ActionConstraints;
using Microsoft.AspNetCore.Mvc.Controllers;
using Microsoft.AspNetCore.Mvc.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
#endregion

namespace ForekBase.Infrastructure.Security
{
    /// <summary>
    /// Reconciles the <c>Authentication.ControllerAction</c> permission table with the
    /// MVC actions that actually exist in the running application.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Actions are read from <see cref="IActionDescriptorCollectionProvider"/> — the
    /// framework's own model of the application — rather than by reflecting over types.
    /// The previous reflection scan used
    /// <c>GetMethods(Instance | Public)</c> with the heuristic
    /// <c>m.ReturnType != typeof(void)</c>, which matched every inherited member of
    /// <c>Controller</c> and <c>object</c> (<c>View</c>, <c>Json</c>, <c>ToString</c>,
    /// <c>GetHashCode</c>, property getters…) and so inserted hundreds of rows that
    /// could never correspond to a route. It also missed the real HTTP verbs for
    /// conventionally routed actions and depended on
    /// <c>Assembly.GetEntryAssembly()</c>, which is null under the EF Core design-time
    /// tooling.
    /// </para>
    /// <para>
    /// <c>IsSecured</c> is authoritative from code: an action is public only if it
    /// carries an <see cref="IAllowAnonymous"/> attribute (which includes both
    /// <c>[AllowAnonymous]</c> and <c>[AllowAnonymousDb]</c>). Restoring this is what
    /// unblocks sign-in — the assignment was previously commented out, so every endpoint
    /// including the login page fell through to <c>IsSecured = true</c> with no role
    /// grants and was denied.
    /// </para>
    /// <para>
    /// Grants are never touched here. Newly discovered secured actions start with no
    /// <c>RolePermission</c> rows and are therefore denied until a role is granted them,
    /// which is the intended fail-closed default.
    /// </para>
    /// </remarks>
    public sealed class ControllerActionDiscoveryHostedService : IHostedService
    {
        #region Fields

        /// <summary>Verb placeholder for actions that accept any HTTP method.</summary>
        internal const string AnyHttpMethod = "*";

        private readonly IServiceProvider _serviceProvider;
        private readonly ILogger<ControllerActionDiscoveryHostedService> _logger;

        #endregion

        /// <summary>
        /// Initializes a new instance of the
        /// <see cref="ControllerActionDiscoveryHostedService"/> class.
        /// </summary>
        /// <param name="serviceProvider">Root provider, used to create a scope for the unit of work.</param>
        /// <param name="logger">Logger for discovery results.</param>
        /// <exception cref="ArgumentNullException">Thrown if any argument is null.</exception>
        public ControllerActionDiscoveryHostedService(
            IServiceProvider serviceProvider,
            ILogger<ControllerActionDiscoveryHostedService> logger)
        {
            _serviceProvider = serviceProvider ?? throw new ArgumentNullException(nameof(serviceProvider));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        }

        /// <summary>
        /// Reconciles discovered actions with the permission table.
        /// </summary>
        /// <param name="cancellationToken">Token observed while reconciling.</param>
        public async Task StartAsync(CancellationToken cancellationToken)
        {
            try
            {
                using var scope = _serviceProvider.CreateScope();
                var uow = scope.ServiceProvider.GetRequiredService<IUnitOfWork>();
                var actionProvider = scope.ServiceProvider.GetRequiredService<IActionDescriptorCollectionProvider>();

                // ControllerAction is exempt from tenant scoping, but this runs at startup
                // with no signed-in user, so filtering is suppressed explicitly rather than
                // relying on that exemption staying true.
                using var _ = scope.ServiceProvider.GetRequiredService<ITenantContext>().SuppressFilter();

                var discovered = Discover(actionProvider);
                if (discovered.Count == 0)
                {
                    _logger.LogWarning("Controller action discovery found no actions; permission table left unchanged.");
                    return;
                }

                // Tracked, so edits can be flushed in a single SaveChanges.
                var existing = await uow.ControllerAction.GetAllAsync<ControllerAction>(asNoTracking: false)
                               ?? new List<ControllerAction>();

                var existingByKey = new Dictionary<string, ControllerAction>(StringComparer.OrdinalIgnoreCase);
                foreach (var row in existing)
                {
                    // Tolerate duplicates left behind by the previous scan; first wins.
                    existingByKey.TryAdd(BuildKey(row.ControllerName, row.ActionName, row.HttpMethod), row);
                }

                int added = 0, securityCorrected = 0, reactivated = 0, deactivated = 0;

                foreach (var action in discovered.Values)
                {
                    if (existingByKey.TryGetValue(action.Key, out var row))
                    {
                        // Code is authoritative for IsSecured. Role grants, not this flag,
                        // are where an administrator expresses intent.
                        if (row.IsSecured != action.IsSecured)
                        {
                            row.IsSecured = action.IsSecured;
                            row.ModifiedOn = DateTime.UtcNow;
                            row.ModifiedBy = nameof(ControllerActionDiscoveryHostedService);
                            securityCorrected++;
                        }

                        if (!row.IsActive)
                        {
                            row.IsActive = true;
                            row.ModifiedOn = DateTime.UtcNow;
                            row.ModifiedBy = nameof(ControllerActionDiscoveryHostedService);
                            reactivated++;
                        }

                        continue;
                    }

                    await uow.ControllerAction.CreateEntityAsync(new ControllerAction
                    {
                        Id = Guid.NewGuid(),
                        ControllerName = action.Controller,
                        ActionName = action.Action,
                        HttpMethod = action.HttpMethod,
                        IsSecured = action.IsSecured,
                        IsActive = true,
                        Name = $"{action.Controller}.{action.Action}",
                        CreatedBy = nameof(ControllerActionDiscoveryHostedService),
                        ModifiedBy = nameof(ControllerActionDiscoveryHostedService),
                    });
                    added++;
                }

                // Retire rows with no matching action — largely the junk the old reflection
                // scan inserted. Deactivated rather than deleted so any grants survive and
                // the change is reversible.
                foreach (var row in existing)
                {
                    var key = BuildKey(row.ControllerName, row.ActionName, row.HttpMethod);
                    if (row.IsActive && !discovered.ContainsKey(key))
                    {
                        row.IsActive = false;
                        row.ModifiedOn = DateTime.UtcNow;
                        row.ModifiedBy = nameof(ControllerActionDiscoveryHostedService);
                        deactivated++;
                    }
                }

                if (added > 0 || securityCorrected > 0 || reactivated > 0 || deactivated > 0)
                {
                    var save = await uow.SaveChangesAsync();
                    if (save.IsError)
                    {
                        _logger.LogError("Controller action discovery failed to save: {Error}", save.ErrorDescription);
                        return;
                    }
                }

                _logger.LogInformation(
                    "Controller action discovery complete. Discovered: {Discovered}, added: {Added}, " +
                    "IsSecured corrected: {Corrected}, reactivated: {Reactivated}, retired: {Deactivated}.",
                    discovered.Count, added, securityCorrected, reactivated, deactivated);
            }
            catch (Exception ex)
            {
                // Never prevent startup; the permission cache fails closed on its own.
                _logger.LogError(ex, "Error during controller action discovery.");
            }
        }

        /// <summary>Does nothing; discovery is startup-only.</summary>
        public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;

        #region Private Methods

        /// <summary>
        /// Projects the application's MVC actions into a key-indexed set of permission rows.
        /// </summary>
        private static Dictionary<string, DiscoveredAction> Discover(IActionDescriptorCollectionProvider actionProvider)
        {
            var result = new Dictionary<string, DiscoveredAction>(StringComparer.OrdinalIgnoreCase);

            foreach (var descriptor in actionProvider.ActionDescriptors.Items.OfType<ControllerActionDescriptor>())
            {
                // Both [AllowAnonymous] and [AllowAnonymousDb] implement IAllowAnonymous,
                // on the action or on the controller.
                var isAnonymous = descriptor.EndpointMetadata.OfType<IAllowAnonymous>().Any();

                foreach (var verb in ResolveHttpMethods(descriptor))
                {
                    var action = new DiscoveredAction(
                        descriptor.ControllerName,
                        descriptor.ActionName,
                        verb,
                        IsSecured: !isAnonymous);

                    // Overloaded actions share controller/action/verb; one row represents them.
                    result[action.Key] = action;
                }
            }

            return result;
        }

        /// <summary>
        /// Returns the HTTP verbs an action is constrained to, or <see cref="AnyHttpMethod"/>
        /// when it accepts any verb.
        /// </summary>
        private static IEnumerable<string> ResolveHttpMethods(ControllerActionDescriptor descriptor)
        {
            var verbs = descriptor.ActionConstraints?
                .OfType<HttpMethodActionConstraint>()
                .SelectMany(c => c.HttpMethods)
                .Select(m => m.ToUpperInvariant())
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();

            // A conventionally routed action with no [HttpGet]/[HttpPost] answers any verb.
            // Recording a single "*" row avoids both a GET-only row that would 403 the
            // matching POST, and a row per verb that would need granting several times.
            return verbs is { Count: > 0 } ? verbs : new List<string> { AnyHttpMethod };
        }

        /// <summary>
        /// Builds the canonical permission key for a controller, action and verb.
        /// </summary>
        internal static string BuildKey(string controller, string action, string httpMethod)
            => string.Concat(
                controller ?? string.Empty, ":",
                action ?? string.Empty, ":",
                string.IsNullOrWhiteSpace(httpMethod) ? AnyHttpMethod : httpMethod)
               .ToLowerInvariant();

        /// <summary>An MVC action projected into permission-table terms.</summary>
        private readonly record struct DiscoveredAction(string Controller, string Action, string HttpMethod, bool IsSecured)
        {
            /// <summary>Canonical key for this action.</summary>
            public string Key => BuildKey(Controller, Action, HttpMethod);
        }

        #endregion
    }
}
