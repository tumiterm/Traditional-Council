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

            // Deactivate removed - but only the grants this screen is responsible for.
            //
            // A grant a council membership earned (requirement 30) is not the account's own,
            // and taking it away here would mean this screen silently undoing what a member's
            // access screen decided - and, worse, taking away the record of what the seat
            // carried, which is the only thing that lets a lifted suspension give it back.
            // Membership-earned grants are set on the member's screen and withdrawn by the
            // membership's own standing.
            var heldByMembership = existingAssignments
                .Where(e => e.IsActive && e.TraditionalCouncilMemberId != null)
                .Select(e => e.RoleId)
                .ToHashSet();

            foreach (var old in existingAssignments.Where(e =>
                !requestedIds.Contains(e.RoleId) && e.IsActive && e.TraditionalCouncilMemberId == null))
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

            // Only the account's own revoked grants are candidates for revival. A grant a
            // membership earned is that membership's to revive, through
            // SetMembershipGrantsAsync: reviving one here would hand it back the provenance
            // and it would vanish again the next time the membership's standing changed,
            // which is not what anybody ticking a box on the account screen means.
            var revokedByRole = existingAssignments
                .Where(e => !e.IsActive && e.TraditionalCouncilMemberId == null)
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

            // Said rather than left as a puzzle. Unticking a role the member's seat earned
            // does nothing here, and a screen that appears to have obeyed and has not is
            // worse than one that explains itself.
            var untickedMembershipRoles = heldByMembership.Where(r => !requestedIds.Contains(r)).ToList();

            if (untickedMembershipRoles.Count > 0)
            {
                return new ValidationResponse
                {
                    Message =
                        $"Roles updated. {untickedMembershipRoles.Count} "
                        + (untickedMembershipRoles.Count == 1 ? "role is" : "roles are")
                        + " held through this person's council membership and "
                        + (untickedMembershipRoles.Count == 1 ? "was" : "were")
                        + " left in place; change those on the member's access screen.",
                };
            }

            return new ValidationResponse();
        }

        /// <inheritdoc />
        public async Task<IReadOnlyList<UserRole>> GetMembershipGrantsAsync(Guid membershipId)
        {
            if (membershipId == Guid.Empty)
            {
                return Array.Empty<UserRole>();
            }

            var grants = await _uow.UserRole.GetAllAsync<UserRole>(
                ur => ur.TraditionalCouncilMemberId == membershipId,
                includes: "Role");

            return grants.OrderByDescending(g => g.ModifiedOn).ToList();
        }

        /// <inheritdoc />
        public async Task<ValidationResponse> SetMembershipGrantsAsync(
            Guid userId, Guid membershipId, IEnumerable<Guid> roleIds, string actor)
        {
            if (userId == Guid.Empty) return new ValidationResponse("User ID invalid.");
            if (membershipId == Guid.Empty) return new ValidationResponse("Council membership invalid.");

            var targetUser = await _uow.UserAccount.GetEntityAsync<UserAccount>(u => u.Id == userId);
            if (targetUser == null) return new ValidationResponse("User not found.");

            var requestedIds = (roleIds ?? Array.Empty<Guid>())
                .Where(g => g != Guid.Empty)
                .Distinct()
                .ToList();

            if (requestedIds.Count > 0)
            {
                var known = await _uow.Role.GetAllAsync<Role>(r => r.IsActive && requestedIds.Contains(r.Id));

                if (known.Count() != requestedIds.Count)
                {
                    return new ValidationResponse("One of the roles selected no longer exists.");
                }
            }

            var all = await _uow.UserRole.GetAllAsync<UserRole>(ur => ur.UserId == userId);

            // A role the account already holds in its own right is not granted again. The
            // filtered unique index would refuse the second live row, and it is right to:
            // the person already has the access, and recording it twice would mean a
            // membership ending appeared to take away a grant that was never the seat's.
            var heldOutright = all
                .Where(e => e.IsActive && e.TraditionalCouncilMemberId == null)
                .Select(e => e.RoleId)
                .ToHashSet();

            var mine = all.Where(e => e.TraditionalCouncilMemberId == membershipId).ToList();
            var timestamp = DateTime.UtcNow;
            var refused = new List<Guid>();

            // Withdraw what is no longer asked for.
            foreach (var drop in mine.Where(e => e.IsActive && !requestedIds.Contains(e.RoleId)))
            {
                drop.IsActive = false;

                // Not withdrawn *with* the membership - somebody decided this. A lifted
                // suspension must not hand it back.
                drop.WithdrawnWithMembership = false;
                drop.ModifiedBy = actor;
                drop.ModifiedOn = timestamp;
                await _uow.UserRole.Update(drop);
            }

            var liveMine = mine.Where(e => e.IsActive).Select(e => e.RoleId).ToHashSet();

            var revokedMine = mine
                .Where(e => !e.IsActive)
                .GroupBy(e => e.RoleId)
                .ToDictionary(g => g.Key, g => g.OrderByDescending(e => e.ModifiedOn).First());

            foreach (var addId in requestedIds.Where(r => !liveMine.Contains(r)))
            {
                if (heldOutright.Contains(addId))
                {
                    refused.Add(addId);
                    continue;
                }

                if (revokedMine.TryGetValue(addId, out var revoked))
                {
                    revoked.IsActive = true;

                    // Granted by hand, so it is no longer a suspension's leftover.
                    revoked.WithdrawnWithMembership = false;
                    revoked.ModifiedBy = actor;
                    revoked.ModifiedOn = timestamp;
                    await _uow.UserRole.Update(revoked);
                    continue;
                }

                await _uow.UserRole.CreateEntityAsync(new UserRole
                {
                    Id = Guid.NewGuid(),
                    UserId = userId,
                    RoleId = addId,
                    TraditionalCouncilMemberId = membershipId,
                    Name = $"UserRole-{userId}-{addId}",
                    CreatedBy = actor,
                });
            }

            var save = await _uow.SaveChangesAsync();

            if (save.IsError)
            {
                _logger.LogWarning(
                    "Failed updating membership {MembershipId} roles for user {UserId}: {Error}",
                    membershipId, userId, save.ErrorDescription);

                return save;
            }

            _permissionCache.Invalidate();

            if (refused.Count > 0)
            {
                return new ValidationResponse
                {
                    Message =
                        $"Access updated. {refused.Count} "
                        + (refused.Count == 1 ? "role was" : "roles were")
                        + " already held on the account in "
                        + (refused.Count == 1 ? "its" : "their")
                        + " own right, so "
                        + (refused.Count == 1 ? "it was" : "they were")
                        + " not granted again through the membership.",
                };
            }

            return new ValidationResponse();
        }
    }
}
