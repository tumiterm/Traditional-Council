using ForekBase.Application.Common.Interfaces;
using ForekBase.Domain.DTOs;
using ForekBase.Domain.Entities.Authentication;
using ForekBase.Domain.Entities.Common;
using ForekBase.Domain.Entities.Permissions;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ForekBase.Application.Service.Permissions
{
    public class UserRoleService : IUserRoleService
    {
        private readonly IUnitOfWork _uow;
        private readonly ILogger<UserRoleService> _logger;
        private readonly IPermissionCache _permissionCache;

        /// <summary>
        /// Initializes a new instance of the <see cref="UserRoleService"/> class.
        /// </summary>
        /// <param name="uow">The unit of work for data access and persistence.</param>
        /// <param name="logger">The logger instance.</param>
        /// <param name="permissionCache">
        /// The permission cache, invalidated whenever a user's grants change.
        /// </param>
        /// <remarks>
        /// Phase G added the cache. The invalidation call in
        /// <see cref="ReplaceUserRolesAsync"/> was commented out because there was nothing
        /// here to call it on, which is why granting a role appeared to need a restart.
        /// </remarks>
        public UserRoleService(
            IUnitOfWork uow,
            ILogger<UserRoleService> logger,
            IPermissionCache permissionCache)
        {
            _uow = uow ?? throw new ArgumentNullException(nameof(uow));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
            _permissionCache = permissionCache ?? throw new ArgumentNullException(nameof(permissionCache));
        }

        public async Task<IReadOnlyList<Role>> GetAllActiveRolesAsync()
        {
            var roles = await _uow.Role.GetAllAsync<Role>(r => r.IsActive);
            return roles.OrderBy(r => r.Name).ToList();
        }

        public async Task<IReadOnlyList<ControllerActionDto>> GetRolePermissionsFlattenedAsync(IEnumerable<Guid> roleIds)
        {
            var ids = roleIds?.Distinct().ToList() ?? new List<Guid>();
            if (!ids.Any()) return Array.Empty<ControllerActionDto>();

            var rolePerms = await _uow.RolePermission.GetAllAsync<RolePermission>(
                rp => rp.IsActive && ids.Contains(rp.RoleId),
                includes: "ControllerAction");

            return rolePerms
                .Where(rp => rp.ControllerAction?.IsActive == true)
                .Select(rp => new ControllerActionDto
                {
                    Id = rp.ControllerActionId,
                    Controller = rp.ControllerAction.ControllerName,
                    Action = rp.ControllerAction.ActionName,
                    HttpMethod = string.IsNullOrWhiteSpace(rp.ControllerAction.HttpMethod)
                        ? "GET"
                        : rp.ControllerAction.HttpMethod.ToUpperInvariant()
                })
                .Distinct()
                .OrderBy(c => c.Controller)
                .ThenBy(c => c.Action)
                .ToList();
        }

        public async Task<IReadOnlyList<Role>> GetUserRolesAsync(Guid userId)
        {
            var userRoles = await _uow.UserRole.GetAllAsync<UserRole>(
               ur => ur.UserId == userId && ur.IsActive,
               includes: "Role");
            return userRoles.Select(ur => ur.Role).Where(r => r != null).Distinct().OrderBy(r => r.Name).ToList();
        }

        public async Task<ValidationResponse> ReplaceUserRolesAsync(Guid userId, IEnumerable<Guid> newRoleIds, string actor)
        {
            if (userId == Guid.Empty) return new ValidationResponse("User ID invalid.");
            var targetUser = await _uow.UserAccount.GetEntityAsync<UserAccount>(u => u.Id == userId);
            if (targetUser == null) return new ValidationResponse("User not found.");

            var requestedIds = (newRoleIds ?? Array.Empty<Guid>())
                .Where(g => g != Guid.Empty)
                .Distinct()
                .ToList();

            var existingAssignments = await _uow.UserRole.GetAllAsync<UserRole>(ur => ur.UserId == userId);
            // Deactivate removed
            foreach (var old in existingAssignments.Where(e => !requestedIds.Contains(e.RoleId) && e.IsActive))
            {
                old.IsActive = false;
                old.ModifiedBy = actor;
                old.ModifiedOn = DateTime.UtcNow;
                await _uow.UserRole.Update(old);
            }

            // Add missing, reviving a revoked grant rather than inserting a second one.
            //
            // This compared the request against the *active* grants only, so a role that had
            // been granted and later revoked was treated as absent and inserted again. The
            // revoked row stayed, and every grant-and-revoke cycle left another row behind -
            // unbounded, because nothing stopped it. The screens never showed the duplicates
            // because the read path runs Distinct() over the roles.
            var existingActiveRoleIds = existingAssignments.Where(e => e.IsActive).Select(e => e.RoleId).ToHashSet();

            var revokedByRole = existingAssignments
                .Where(e => !e.IsActive)
                .GroupBy(e => e.RoleId)
                .ToDictionary(g => g.Key, g => g.OrderByDescending(e => e.ModifiedOn).First());

            foreach (var addId in requestedIds.Where(r => !existingActiveRoleIds.Contains(r)))
            {
                if (revokedByRole.TryGetValue(addId, out var revoked))
                {
                    revoked.IsActive = true;
                    revoked.ModifiedBy = actor;
                    revoked.ModifiedOn = DateTime.UtcNow;
                    await _uow.UserRole.Update(revoked);

                    continue;
                }

                await _uow.UserRole.CreateEntityAsync(new UserRole
                {
                    Id = Guid.NewGuid(),
                    UserId = userId,
                    RoleId = addId,
                    Name = $"UserRole-{userId}-{addId}",
                    CreatedBy = actor
                });
            }

            var save = await _uow.SaveChangesAsync();
            if (save.IsError)
            {
                _logger.LogWarning("Failed updating roles for user {UserId}: {Error}", userId, save.ErrorDescription);
                return save;
            }

            // This was commented out, and RoleService calls it in three places for changes of
            // the same kind. The cache keys a user's grants on a generation counter that only
            // this call bumps, behind a sixty-second expiry - so a role granted or revoked
            // here took up to a minute to mean anything, and the symptom at the keyboard was
            // a grant that "needed a restart". It does not.
            _permissionCache.Invalidate();

            return new ValidationResponse();
        }
    }
}
