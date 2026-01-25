using ForekBase.Domain.DTOs;
using ForekBase.Domain.Entities.Common;
using ForekBase.Domain.Entities.Permissions;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ForekBase.Application.Service.Permissions
{
    public interface IUserRoleService
    {
        Task<IReadOnlyList<Role>> GetAllActiveRolesAsync();
        Task<IReadOnlyList<Role>> GetUserRolesAsync(Guid userId);
        Task<IReadOnlyList<ControllerActionDto>> GetRolePermissionsFlattenedAsync(IEnumerable<Guid> roleIds);
        Task<ValidationResponse> ReplaceUserRolesAsync(Guid userId, IEnumerable<Guid> newRoleIds, string actor);
    }
}
