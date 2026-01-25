using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ForekBase.Domain.Entities.ViewModels
{
    public class AssignUserRolesViewModel
    {
        [Required]
        public Guid UserId { get; set; }

        public string UserDisplayName { get; set; }

        public IList<RoleItem> AvailableRoles { get; set; } = new List<RoleItem>();

        public IList<Guid> SelectedRoleIds { get; set; } = new List<Guid>();

        public IList<PermissionItem> PreviewPermissions { get; set; } = new List<PermissionItem>();

        public sealed class RoleItem
        {
            public Guid Id { get; set; }
            public string Name { get; set; }
            public bool Assigned { get; set; }
        }

        public sealed class PermissionItem
        {
            public Guid Id { get; set; }
            public string Controller { get; set; }
            public string Action { get; set; }
            public string Method { get; set; }
        }
    }
}
