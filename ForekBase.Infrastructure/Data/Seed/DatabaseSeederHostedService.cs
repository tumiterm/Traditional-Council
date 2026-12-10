// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Purpose:         Defines the DatabaseSeederHostedService class

#region Usings
using ForekBase.Application.Common.Interfaces;
using ForekBase.Application.Service.Permissions;
using ForekBase.Domain.Constants;
using ForekBase.Domain.Entities;
using ForekBase.Domain.Entities.Authentication;
using ForekBase.Domain.Entities.Enums;
using ForekBase.Domain.Entities.Events;
using ForekBase.Domain.Entities.Permissions;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography;
using System.Threading;
using System.Threading.Tasks;
#endregion

namespace ForekBase.Infrastructure.Data.Seed
{
    /// <summary>
    /// Creates the minimum data an empty database needs before anyone can sign in: the
    /// default tenant, the <c>SuperAdmin</c> role, that role's grants over every known
    /// controller action, and a bootstrap administrator.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Without this, a freshly migrated database has no rows in <c>Role</c>,
    /// <c>UserRole</c> or <c>RolePermission</c>. Every secured action therefore has no
    /// grant, <c>PermissionCache</c> fails closed, and the application answers 403 to
    /// every request — the login page included. The system was previously only usable
    /// after undocumented manual SQL.
    /// </para>
    /// <para>
    /// <b>Registration order matters.</b> This must be registered after
    /// <c>ControllerActionDiscoveryHostedService</c>, because it grants the
    /// <c>SuperAdmin</c> role the actions that service discovers. The default host starts
    /// hosted services sequentially in registration order.
    /// </para>
    /// <para>
    /// Every step is idempotent, so running on an established database changes nothing
    /// except to grant <c>SuperAdmin</c> any newly discovered action. Set
    /// <c>Seed:Enabled</c> to <see langword="false"/> to switch it off once the system is
    /// established.
    /// </para>
    /// </remarks>
    public sealed class DatabaseSeederHostedService : IHostedService
    {
        #region Fields

        /// <summary>Name of the role granted every action.</summary>
        internal const string SuperAdminRoleName = "SuperAdmin";

        private const string SeedActor = "Seed";
        private const int GeneratedPasswordLength = 20;

        private readonly IServiceProvider _serviceProvider;
        private readonly IConfiguration _configuration;
        private readonly ILogger<DatabaseSeederHostedService> _logger;

        #endregion

        /// <summary>
        /// Initializes a new instance of the <see cref="DatabaseSeederHostedService"/> class.
        /// </summary>
        /// <param name="serviceProvider">Root provider, used to create a scope for the unit of work.</param>
        /// <param name="configuration">Supplies the <c>Seed</c> configuration section.</param>
        /// <param name="logger">Logger for seeding results.</param>
        /// <exception cref="ArgumentNullException">Thrown if any argument is null.</exception>
        public DatabaseSeederHostedService(
            IServiceProvider serviceProvider,
            IConfiguration configuration,
            ILogger<DatabaseSeederHostedService> logger)
        {
            _serviceProvider = serviceProvider ?? throw new ArgumentNullException(nameof(serviceProvider));
            _configuration = configuration ?? throw new ArgumentNullException(nameof(configuration));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        }

        /// <summary>
        /// Seeds the database if seeding is enabled.
        /// </summary>
        /// <param name="cancellationToken">Token observed while seeding.</param>
        public async Task StartAsync(CancellationToken cancellationToken)
        {
            if (!_configuration.GetValue("Seed:Enabled", true))
            {
                _logger.LogInformation("Database seeding is disabled (Seed:Enabled = false).");
                return;
            }

            try
            {
                using var scope = _serviceProvider.CreateScope();
                var uow = scope.ServiceProvider.GetRequiredService<IUnitOfWork>();

                // Seeding creates the tenant itself and platform-wide roles, so it has to
                // run outside tenant filtering.
                using var _ = scope.ServiceProvider.GetRequiredService<ITenantContext>().SuppressFilter();

                var tenantCreated = await EnsureDefaultTenantAsync(uow).ConfigureAwait(false);
                var role = await EnsureSuperAdminRoleAsync(uow).ConfigureAwait(false);
                var grantsAdded = await GrantAllActionsToRoleAsync(uow, role).ConfigureAwait(false);
                var adminCreated = await EnsureBootstrapAdministratorAsync(uow, role).ConfigureAwait(false);

                var hasChanges = tenantCreated || grantsAdded > 0 || adminCreated;
                if (hasChanges)
                {
                    var save = await uow.SaveChangesAsync().ConfigureAwait(false);
                    if (save.IsError)
                    {
                        _logger.LogError("Database seeding failed to save: {Error}", save.ErrorDescription);
                        return;
                    }
                }

                // After the save, not before. This reads the tenants back out of the database
                // to seed positions per tenant, so a tenant still sitting unsaved in the
                // change tracker is invisible to it - which is exactly the tenant that needs
                // them, on the first run of an empty database.
                var positionsAdded = await EnsureCouncilPositionsAsync(scope).ConfigureAwait(false);

                // Same reasoning, for the same reason: a tenant created after the migration
                // that introduced the ceremonies table would have an empty list, and a council
                // with no ceremonies can register no event at all.
                var ceremoniesAdded = await EnsureCeremonyTypesAsync(scope).ConfigureAwait(false);

                // Grants just changed, so drop the cached permission graph.
                if (grantsAdded > 0 || adminCreated || tenantCreated)
                {
                    scope.ServiceProvider.GetService<IPermissionCache>()?.Invalidate();
                }

                _logger.LogInformation(
                    "Database seeding complete. Default tenant created: {TenantCreated}, " +
                    "grants added to {Role}: {Grants}, bootstrap administrator created: {AdminCreated}, " +
                    "council positions seeded: {Positions}, ceremonies seeded: {Ceremonies}.",
                    tenantCreated, SuperAdminRoleName, grantsAdded, adminCreated, positionsAdded,
                    ceremoniesAdded);
            }
            catch (Exception ex)
            {
                // Never prevent startup. The permission cache fails closed, so a failed
                // seed denies access rather than opening it.
                _logger.LogError(ex, "Error during database seeding.");
            }
        }

        /// <summary>Does nothing; seeding is startup-only.</summary>
        public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;

        #region Private Methods

        /// <summary>
        /// Ensures the sentinel tenant that unlicensed accounts are attached to exists.
        /// </summary>
        /// <returns><see langword="true"/> if it was created.</returns>
        private async Task<bool> EnsureDefaultTenantAsync(IUnitOfWork uow)
        {
            var tenantId = LicensingConstants.DefaultUnlicensedTenantId;

            var exists = await uow.Tenant.DoesEntityExistAsync<Tenant>(t => t.Id == tenantId).ConfigureAwait(false);
            if (exists)
            {
                return false;
            }

            await uow.Tenant.CreateEntityAsync(new Tenant
            {
                Id = tenantId,
                Name = "Unlicensed (Pending Activation)",
                Status = eTenantStatus.Active,
                IsActive = true,
                CreatedBy = SeedActor,
                ModifiedBy = SeedActor,
            }).ConfigureAwait(false);

            _logger.LogInformation("Created default unlicensed tenant {TenantId}.", tenantId);
            return true;
        }

        /// <summary>
        /// Ensures every tenant has the standard council positions.
        /// </summary>
        /// <param name="scope">The scope seeding runs in.</param>
        /// <returns>How many position rows were added.</returns>
        /// <remarks>
        /// <para>
        /// Module 03 requirement 9 made positions configurable rows, and the migration that
        /// introduced them seeded every tenant that existed at the time. A tenant created
        /// afterwards would have none, so its council members' substantive seats could not be
        /// mirrored and its position screen would be empty - which is why this runs on every
        /// boot rather than once.
        /// </para>
        /// <para>
        /// Written against the context rather than the unit of work because the tenant
        /// discriminator is a shadow property and this has to set it per row, for tenants
        /// other than the one the request belongs to. Seeding already runs inside
        /// <c>SuppressFilter</c>, which is what permits that.
        /// </para>
        /// </remarks>
        private async Task<int> EnsureCouncilPositionsAsync(IServiceScope scope)
        {
            var db = scope.ServiceProvider.GetService<ApplicationDbContext>();

            if (db == null)
            {
                return 0;
            }

            var tenantIds = await db.Tenants.Select(t => t.Id).ToListAsync().ConfigureAwait(false);

            if (tenantIds.Count == 0)
            {
                return 0;
            }

            var existing = await db.CouncilPositions
                .Where(p => p.LegacyOrdinal != null)
                .Select(p => new
                {
                    p.LegacyOrdinal,
                    TenantId = EF.Property<Guid>(p, "TenantId"),
                })
                .ToListAsync()
                .ConfigureAwait(false);

            var held = existing
                .Select(p => (p.TenantId, p.LegacyOrdinal))
                .ToHashSet();

            var added = 0;
            var timestamp = DateTime.UtcNow;

            foreach (var tenantId in tenantIds)
            {
                foreach (var (position, name, order) in CouncilPositionRules.SeededPositions)
                {
                    var ordinal = (int)position;

                    if (held.Contains((tenantId, (int?)ordinal)))
                    {
                        continue;
                    }

                    var row = new CouncilPosition
                    {
                        Id = Guid.NewGuid(),
                        Name = name,
                        IsSingleOccupant = position.IsSingleOccupant(),
                        DisplayOrder = order,
                        IsSystem = true,
                        LegacyOrdinal = ordinal,
                        IsActive = true,
                        CreatedBy = SeedActor,
                        CreatedOn = timestamp,
                        ModifiedBy = SeedActor,
                        ModifiedOn = timestamp,
                    };

                    var entry = await db.CouncilPositions.AddAsync(row).ConfigureAwait(false);
                    entry.Property("TenantId").CurrentValue = tenantId;

                    added++;
                }
            }

            if (added > 0)
            {
                await db.SaveChangesAsync().ConfigureAwait(false);

                _logger.LogInformation(
                    "Seeded {Count} council positions across {Tenants} tenants.",
                    added, tenantIds.Count);
            }

            return added;
        }

        /// <summary>
        /// Ensures every tenant has the standard list of ceremonies.
        /// </summary>
        /// <param name="scope">The scope seeding runs in.</param>
        /// <returns>How many ceremony rows were added.</returns>
        /// <remarks>
        /// <para>
        /// The ceremonies an event can be registered under used to be an enum, so no seeding
        /// was needed and no tenant could be missing one. They are rows now, and a council
        /// with an empty list can register no event at all - so a tenant created after the
        /// migration has to be given the list, which is what this does on every boot.
        /// </para>
        /// <para>
        /// Keyed on the name rather than on the ordinal, unlike the council positions: seven
        /// of these ceremonies were never enum members and have no ordinal, and the name is
        /// what the unique index keys on in any case. A council that has renamed a seeded
        /// ceremony will therefore be given the original name back as a second row - which is
        /// why the list is seeded <c>shared</c> (a null council) and a council's own renaming
        /// is expected to happen on its own rows. Retiring a seeded ceremony is not undone:
        /// the row is still there, so it is still held.
        /// </para>
        /// <para>
        /// Written against the context rather than the unit of work for the same reason as the
        /// positions: the tenant discriminator is a shadow property that has to be set per row.
        /// </para>
        /// </remarks>
        private async Task<int> EnsureCeremonyTypesAsync(IServiceScope scope)
        {
            var db = scope.ServiceProvider.GetService<ApplicationDbContext>();

            if (db == null)
            {
                return 0;
            }

            var tenantIds = await db.Tenants.Select(t => t.Id).ToListAsync().ConfigureAwait(false);

            if (tenantIds.Count == 0)
            {
                return 0;
            }

            var existing = await db.CulturalCeremonyTypes
                .Where(c => c.IsSystem)
                .Select(c => new
                {
                    c.Name,
                    TenantId = EF.Property<Guid>(c, "TenantId"),
                })
                .ToListAsync()
                .ConfigureAwait(false);

            var held = existing
                .Select(c => (c.TenantId, c.Name))
                .ToHashSet();

            var added = 0;
            var timestamp = DateTime.UtcNow;

            foreach (var tenantId in tenantIds)
            {
                foreach (var ceremony in CulturalCeremonyRules.SeededCeremonies)
                {
                    if (held.Contains((tenantId, ceremony.Name)))
                    {
                        continue;
                    }

                    var row = new CulturalCeremonyType
                    {
                        Id = Guid.NewGuid(),
                        Name = ceremony.Name,
                        Description = ceremony.Description,
                        DisplayOrder = ceremony.DisplayOrder,
                        IsSystem = true,
                        LegacyOrdinal = (int?)ceremony.Legacy,

                        // Shared with every council in the tenant. The standard list is
                        // nobody's property in particular; a council's own additions carry
                        // that council.
                        TraditionalCouncilId = null,

                        IsActive = true,
                        CreatedBy = SeedActor,
                        CreatedOn = timestamp,
                        ModifiedBy = SeedActor,
                        ModifiedOn = timestamp,
                    };

                    var entry = await db.CulturalCeremonyTypes.AddAsync(row).ConfigureAwait(false);
                    entry.Property("TenantId").CurrentValue = tenantId;

                    added++;
                }
            }

            if (added > 0)
            {
                await db.SaveChangesAsync().ConfigureAwait(false);

                _logger.LogInformation(
                    "Seeded {Count} ceremonies across {Tenants} tenants.",
                    added, tenantIds.Count);
            }

            return added;
        }

        /// <summary>
        /// Ensures the <c>SuperAdmin</c> role exists and returns it.
        /// </summary>
        private async Task<Role> EnsureSuperAdminRoleAsync(IUnitOfWork uow)
        {
            var role = await uow.Role
                .GetEntityAsync<Role>(r => r.Name == SuperAdminRoleName, asNoTracking: false)
                .ConfigureAwait(false);

            if (role is not null)
            {
                if (!role.IsActive)
                {
                    role.IsActive = true;
                    role.ModifiedOn = DateTime.UtcNow;
                    role.ModifiedBy = SeedActor;
                    _logger.LogWarning("Reactivated the {Role} role, which was inactive.", SuperAdminRoleName);
                }

                return role;
            }

            role = new Role
            {
                Id = Guid.NewGuid(),
                Name = SuperAdminRoleName,
                IsActive = true,
                CreatedBy = SeedActor,
                ModifiedBy = SeedActor,
            };

            await uow.Role.CreateEntityAsync(role).ConfigureAwait(false);
            _logger.LogInformation("Created the {Role} role.", SuperAdminRoleName);

            return role;
        }

        /// <summary>
        /// Grants the role every active controller action it does not already hold.
        /// </summary>
        /// <returns>The number of grants added.</returns>
        private async Task<int> GrantAllActionsToRoleAsync(IUnitOfWork uow, Role role)
        {
            var actions = await uow.ControllerAction.GetAllAsync<ControllerAction>(filter: ca => ca.IsActive)
                          .ConfigureAwait(false) ?? new List<ControllerAction>();

            if (actions.Count == 0)
            {
                _logger.LogWarning(
                    "No active controller actions found to grant. Action discovery may not have run yet — " +
                    "{Seeder} must be registered after {Discovery}.",
                    nameof(DatabaseSeederHostedService), nameof(Security.ControllerActionDiscoveryHostedService));
                return 0;
            }

            var existingGrants = await uow.RolePermission
                .GetAllByAsync<RolePermission, Guid>(
                    filter: rp => rp.RoleId == role.Id,
                    selector: rp => rp.ControllerActionId)
                .ConfigureAwait(false);

            var alreadyGranted = existingGrants?.ToHashSet() ?? new HashSet<Guid>();

            var added = 0;
            foreach (var action in actions)
            {
                if (alreadyGranted.Contains(action.Id))
                {
                    continue;
                }

                await uow.RolePermission.CreateEntityAsync(new RolePermission
                {
                    Id = Guid.NewGuid(),
                    RoleId = role.Id,
                    ControllerActionId = action.Id,
                    AllowedPermissions = ePermission.View | ePermission.Create | ePermission.Edit
                                         | ePermission.Delete | ePermission.Export,
                    Name = $"{SuperAdminRoleName}:{action.Name}",
                    IsActive = true,
                    CreatedBy = SeedActor,
                    ModifiedBy = SeedActor,
                }).ConfigureAwait(false);

                added++;
            }

            return added;
        }

        /// <summary>
        /// Ensures a bootstrap administrator exists and is linked to the role.
        /// </summary>
        /// <returns><see langword="true"/> if the account was created.</returns>
        private async Task<bool> EnsureBootstrapAdministratorAsync(IUnitOfWork uow, Role role)
        {
            var username = (_configuration["Seed:AdminUsername"] ?? string.Empty).Trim().ToLowerInvariant();
            if (string.IsNullOrWhiteSpace(username))
            {
                _logger.LogWarning("Seed:AdminUsername is not configured; skipping bootstrap administrator.");
                return false;
            }

            var existing = await uow.UserAccount
                .GetEntityAsync<UserAccount>(u => u.Username == username, asNoTracking: false)
                .ConfigureAwait(false);

            if (existing is not null)
            {
                // Only repair what would otherwise lock the administrator out. The password
                // is never reset on an existing account.
                await EnsureUserInRoleAsync(uow, existing.Id, role).ConfigureAwait(false);
                return false;
            }

            var configuredPassword = _configuration["Seed:AdminPassword"];
            var password = string.IsNullOrWhiteSpace(configuredPassword)
                ? GenerateStrongPassword()
                : configuredPassword;

            var admin = new UserAccount
            {
                Id = Guid.NewGuid(),
                Username = username,
                // Goes into the ClaimTypes.Name claim at sign-in, which is what every service
                // writes to CreatedBy and ModifiedBy. It read "System" before, which is also the
                // fallback used when nobody is signed in at all - so audit rows could not tell
                // the bootstrap administrator apart from an unattended background write.
                Name = "Bootstrap",
                LastName = "Administrator",
                Role = eRole.SuperAdmin,
                TenantId = LicensingConstants.DefaultUnlicensedTenantId,
                // Must be active and verified, otherwise SignInAsync rejects it.
                IsActive = true,
                IsEmailVerified = true,
                ActivationCode = null,
                ResetPasswordCode = string.Empty,
                CreatedBy = SeedActor,
                ModifiedBy = SeedActor,
            };

            admin.Password = new PasswordHasher<UserAccount>().HashPassword(admin, password);

            await uow.UserAccount.CreateEntityAsync(admin).ConfigureAwait(false);
            await EnsureUserInRoleAsync(uow, admin.Id, role).ConfigureAwait(false);

            if (string.IsNullOrWhiteSpace(configuredPassword))
            {
                // Logged once, on creation only. There is no other way to recover it.
                _logger.LogWarning(
                    "Created bootstrap administrator {Username} with a generated password: {Password} " +
                    "— sign in and change it immediately, then set Seed:Enabled to false.",
                    username, password);
            }
            else
            {
                _logger.LogInformation(
                    "Created bootstrap administrator {Username} using the configured password.", username);
            }

            return true;
        }

        /// <summary>
        /// Ensures a user-to-role link exists and is active.
        /// </summary>
        private async Task EnsureUserInRoleAsync(IUnitOfWork uow, Guid userId, Role role)
        {
            var link = await uow.UserRole
                .GetEntityAsync<UserRole>(ur => ur.UserId == userId && ur.RoleId == role.Id, asNoTracking: false)
                .ConfigureAwait(false);

            if (link is not null)
            {
                if (!link.IsActive)
                {
                    link.IsActive = true;
                    link.ModifiedOn = DateTime.UtcNow;
                    link.ModifiedBy = SeedActor;
                }

                return;
            }

            await uow.UserRole.CreateEntityAsync(new UserRole
            {
                Id = Guid.NewGuid(),
                UserId = userId,
                RoleId = role.Id,
                Name = $"{userId}:{role.Name}",
                IsActive = true,
                CreatedBy = SeedActor,
                ModifiedBy = SeedActor,
            }).ConfigureAwait(false);
        }

        /// <summary>
        /// Generates a password that satisfies the application's complexity rule
        /// (at least 8 characters with upper case, lower case and a digit).
        /// </summary>
        private static string GenerateStrongPassword()
        {
            const string upper = "ABCDEFGHJKLMNPQRSTUVWXYZ";
            const string lower = "abcdefghijkmnopqrstuvwxyz";
            const string digits = "23456789";
            const string symbols = "!@#$%^&*-_=+";
            const string all = upper + lower + digits + symbols;

            // Guarantee one of each required class, then fill the remainder.
            var characters = new List<char>
            {
                PickRandom(upper),
                PickRandom(lower),
                PickRandom(digits),
                PickRandom(symbols),
            };

            while (characters.Count < GeneratedPasswordLength)
            {
                characters.Add(PickRandom(all));
            }

            // Fisher-Yates with a cryptographic source, so the guaranteed characters are
            // not always in the leading positions.
            for (var i = characters.Count - 1; i > 0; i--)
            {
                var j = RandomNumberGenerator.GetInt32(i + 1);
                (characters[i], characters[j]) = (characters[j], characters[i]);
            }

            return new string(characters.ToArray());
        }

        /// <summary>Picks one character uniformly at random from the supplied set.</summary>
        private static char PickRandom(string set) => set[RandomNumberGenerator.GetInt32(set.Length)];

        #endregion
    }
}
