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

        public UserRoleService(IUnitOfWork uow, ILogger<UserRoleService> logger)
        {
            _uow = uow;
            _logger = logger;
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

            // Add missing
            var existingActiveRoleIds = existingAssignments.Where(e => e.IsActive).Select(e => e.RoleId).ToHashSet();
            foreach (var addId in requestedIds.Where(r => !existingActiveRoleIds.Contains(r)))
            {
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

            //_permissionCache.Invalidate(); 
            return new ValidationResponse();
        }
    }
}
