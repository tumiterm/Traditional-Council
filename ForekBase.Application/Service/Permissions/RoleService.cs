// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Created By:      IF Oliphant (on IFOliphantPC)
// Created Date:    24/Sept/2025
// Purpose:         Defines the RoleService class.

#region Usings
using AutoMapper;
using ForekBase.Application.Common.GuardClauses;
using ForekBase.Application.Common.Interfaces;
using ForekBase.Domain.Entities.Common;
using ForekBase.Domain.Entities.Permissions;
using ForekBase.Domain.Entities.ViewModels;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
#endregion

namespace ForekBase.Application.Service.Permissions
{
    /// <summary>
    /// Service responsible for managing Role operations (CRUD and queries).
    /// </summary>
    public class RoleService : IRoleService
    {
        #region Private Fields
        private readonly IUnitOfWork _context;
        private readonly ILogger<RoleService> _logger;
        private readonly IMapper _mapper;
        private readonly IPermissionCache _permissionCache;
        #endregion

        /// <summary>
        /// Initializes a new instance of the <see cref="RoleService"/> class.
        /// </summary>
        /// <param name="context">Provides access to repositories via Unit of Work.</param>
        /// <param name="logger">The logger instance.</param>
        /// <param name="mapper">The AutoMapper instance.</param>
        public RoleService(IUnitOfWork context, ILogger<RoleService> logger, IMapper mapper, IPermissionCache permissionCache)
        {
            _context = context ?? throw new ArgumentNullException(nameof(context));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
            _mapper = mapper ?? throw new ArgumentNullException(nameof(mapper));
            _permissionCache = permissionCache ?? throw new ArgumentException(nameof(permissionCache));
            _permissionCache = permissionCache;
        }

        /// <summary>
        /// Adds a new role to the system including its permissions.
        /// </summary>
        /// <param name="roleViewModel">The role data to persist.</param>
        /// <returns>A validation response indicating success or failure.</returns>
        public async Task<ValidationResponse> AddRoleAsync(RoleViewModel roleViewModel)
        {
            Guard.AgainstNull(roleViewModel, nameof(roleViewModel));
            Guard.AgainstNullOrEmpty(roleViewModel.Name, nameof(roleViewModel.Name));

            try
            {
                var duplicate = await _context.Role.DoesEntityExistAsync<Role>(r => r.Name == roleViewModel.Name);
                if (duplicate)
                {
                    string msg = $"Role with name '{roleViewModel.Name}' already exists.";
                    _logger.LogWarning(msg);
                    return new ValidationResponse(msg);
                }

                var role = _mapper.Map<Role>(roleViewModel);
                if (role.Id == Guid.Empty)
                    role.Id = Guid.NewGuid();

                await _context.Role.CreateEntityAsync(role);

                if (roleViewModel.PermissionIds != null && roleViewModel.PermissionIds.Any())
                {
                    foreach (var permissionId in roleViewModel.PermissionIds
                             .Where(p => p != Guid.Empty)
                             .Distinct())
                    {
                        var rp = new RolePermission
                        {
                            Id = Guid.NewGuid(),
                            RoleId = role.Id,
                            ControllerActionId = permissionId,
                            Name = $"RolePermission-{role.Name}-{permissionId}"
                        };
                        await _context.RolePermission.CreateEntityAsync(rp);
                    }
                }

                var saveResult = await _context.SaveChangesAsync();
                if (!saveResult.IsError)
                    return new ValidationResponse();
                _permissionCache.Invalidate();

                _logger.LogWarning("Failed to save new role {RoleName}: {Error}", role.Name, saveResult.ErrorDescription);
                return saveResult;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Unexpected error while adding role {RoleName}", roleViewModel.Name);
                return new ValidationResponse("An error occurred while adding the role.");
            }
        }

        /// <summary>
        /// Updates an existing role and synchronizes its permissions.
        /// </summary>
        /// <param name="roleViewModel">The updated role data.</param>
        /// <returns>A validation response indicating success or failure.</returns>
        public async Task<ValidationResponse> UpdateRoleAsync(RoleViewModel roleViewModel)
        {
            Guard.AgainstNull(roleViewModel, nameof(roleViewModel));
            Guard.AgainstEmptyGuid(roleViewModel.Id, nameof(roleViewModel.Id));
            Guard.AgainstNullOrEmpty(roleViewModel.Name, nameof(roleViewModel.Name));

            try
            {
                var role = await _context.Role.GetEntityAsync<Role>(
                    r => r.Id == roleViewModel.Id,
                    includes: "RolePermissions,UserRoles");

                if (role == null)
                {
                    _logger.LogWarning("Role {RoleId} not found.", roleViewModel.Id);
                    return new ValidationResponse("Role not found.");
                }

                var nameConflict = await _context.Role.DoesEntityExistAsync<Role>(
                    r => r.Name == roleViewModel.Name && r.Id != roleViewModel.Id);
                if (nameConflict)
                    return new ValidationResponse($"Another role with name '{roleViewModel.Name}' already exists.");

                // Map scalar properties
                role.Name = roleViewModel.Name;
                role.IsActive = roleViewModel.IsActive;
                role.ModifiedOn = DateTime.UtcNow;

                // Permission sync
                var existing = role.RolePermissions?
                                   .Select(rp => rp.ControllerActionId)
                                   .ToHashSet() ?? new HashSet<Guid>();

                var incoming = (roleViewModel.PermissionIds ?? Array.Empty<Guid>())
                               .Where(p => p != Guid.Empty)
                               .Distinct()
                               .ToHashSet();

                var toAdd = incoming.Except(existing);
                var toRemove = existing.Except(incoming);

                foreach (var addId in toAdd)
                {
                    var rp = new RolePermission
                    {
                        Id = Guid.NewGuid(),
                        RoleId = role.Id,
                        ControllerActionId = addId,
                        Name = $"RolePermission-{role.Name}-{addId}"
                    };
                    await _context.RolePermission.CreateEntityAsync(rp);
                }

                if (toRemove.Any() && role.RolePermissions != null)
                {
                    foreach (var rp in role.RolePermissions
                                 .Where(rp => toRemove.Contains(rp.ControllerActionId))
                                 .ToList())
                    {
                        await _context.RolePermission.DeleteEntityAsync(rp, performExistenceCheck: false);
                    }
                }

                await _context.Role.UpdateEntityAsync(role);

                var saveResult = await _context.SaveChangesAsync();
                if (!saveResult.IsError)
                    return new ValidationResponse();
                _permissionCache.Invalidate();

                _logger.LogWarning("Failed to update role {RoleId}: {Error}", role.Id, saveResult.ErrorDescription);
                return saveResult;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Unexpected error while updating role {RoleId}", roleViewModel.Id);
                return new ValidationResponse("An error occurred while updating the role.");
            }
        }

        /// <summary>
        /// Deletes a role if it is not assigned to any users.
        /// </summary>
        /// <param name="roleViewModel">The role (Id required).</param>
        /// <returns>A validation response indicating success or failure.</returns>
        public async Task<ValidationResponse> DeleteRoleAsync(RoleViewModel roleViewModel)
        {
            Guard.AgainstNull(roleViewModel, nameof(roleViewModel));
            Guard.AgainstEmptyGuid(roleViewModel.Id, nameof(roleViewModel.Id));

            try
            {
                var role = await _context.Role.GetEntityAsync<Role>(
                    r => r.Id == roleViewModel.Id,
                    includes: "RolePermissions,UserRoles");

                if (role == null)
                    return new ValidationResponse("Role not found.");

                if (role.UserRoles != null && role.UserRoles.Any())
                    return new ValidationResponse("Cannot delete a role that is assigned to users.");

                if (role.RolePermissions != null)
                {
                    foreach (var rp in role.RolePermissions.ToList())
                        await _context.RolePermission.DeleteEntityAsync(rp, performExistenceCheck: false);
                }

                await _context.Role.DeleteEntityAsync(role, performExistenceCheck: false);

                var saveResult = await _context.SaveChangesAsync();
                if (!saveResult.IsError)
                    return new ValidationResponse();
                _permissionCache.Invalidate();

                _logger.LogWarning("Failed to delete role {RoleId}: {Error}", role.Id, saveResult.ErrorDescription);
                return saveResult;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Unexpected error while deleting role {RoleId}", roleViewModel.Id);
                return new ValidationResponse("An error occurred while deleting the role.");
            }
        }

        /// <summary>
        /// Retrieves all roles including permission and user assignment counts.
        /// </summary>
        /// <returns>A collection of role view models.</returns>
        public async Task<IEnumerable<RoleViewModel>> GetAllRolesAsync()
        {
            try
            {
                var roles = await _context.Role.GetAllAsync<Role>(includes: "RolePermissions,UserRoles");
                if (roles == null || !roles.Any())
                {
                    _logger.LogInformation("No roles found.");
                    return Enumerable.Empty<RoleViewModel>();
                }

                return roles.Select(r => new RoleViewModel
                {
                    Id = r.Id,
                    Name = r.Name,
                    IsActive = r.IsActive,
                    CreatedBy = r.CreatedBy,
                    CreatedOn = r.CreatedOn,
                    ModifiedBy = r.ModifiedBy,
                    ModifiedOn = r.ModifiedOn,
                    Version = r.Version,
                    PermissionIds = r.RolePermissions?.Select(rp => rp.ControllerActionId).ToList() ?? new List<Guid>(),
                    UserCount = r.UserRoles?.Count ?? 0,
                    PermissionCount = r.RolePermissions?.Count ?? 0
                }).ToList();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Unexpected error while retrieving roles.");
                return Enumerable.Empty<RoleViewModel>();
            }
        }

        /// <summary>
        /// Retrieves a role by its identifier.
        /// </summary>
        /// <param name="Id">The role identifier.</param>
        /// <returns>The matching role view model or null.</returns>
        public async Task<RoleViewModel> GetRoleByIdAsync(Guid Id)
        {
            if (Id == Guid.Empty)
                return null;

            try
            {
                var role = await _context.Role.GetEntityAsync<Role>(
                    r => r.Id == Id,
                    includes: "RolePermissions,UserRoles");

                if (role == null)
                    return null;

                return new RoleViewModel
                {
                    Id = role.Id,
                    Name = role.Name,
                    IsActive = role.IsActive,
                    CreatedBy = role.CreatedBy,
                    CreatedOn = role.CreatedOn,
                    ModifiedBy = role.ModifiedBy,
                    ModifiedOn = role.ModifiedOn,
                    Version = role.Version,
                    PermissionIds = role.RolePermissions?.Select(rp => rp.ControllerActionId).ToList() ?? new List<Guid>(),
                    UserCount = role.UserRoles?.Count ?? 0,
                    PermissionCount = role.RolePermissions?.Count ?? 0
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Unexpected error while retrieving role {RoleId}", Id);
                return null;
            }
        }
    }
}
