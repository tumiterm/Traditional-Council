using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace ForekBase.Domain.Entities.ViewModels
{
    /// <summary>
    /// View model used for creating, updating, displaying and deleting Roles.
    /// Acts as a DTO boundary between UI / Razor Pages layer and the application service layer.
    /// </summary>
    public class RoleViewModel
    {
        /// <summary>
        /// Gets or sets the unique identifier of the role.
        /// For new roles this may be Guid.Empty and will be generated server-side.
        /// </summary>
        public Guid Id { get; set; }

        /// <summary>
        /// Gets or sets the name of the role.
        /// Must be unique (enforced in service / persistence layer).
        /// </summary>
        [Required]
        [StringLength(100, MinimumLength = 2)]
        public string Name { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the role is active.
        /// Deactivating (instead of deleting) preserves historical integrity of assignments.
        /// </summary>
        public bool IsActive { get; set; } = true;

        /// <summary>
        /// Gets or sets the list of permission (controller action) identifiers assigned to this role.
        /// Used during create / update to persist granted permissions.
        /// </summary>
        public ICollection<Guid> PermissionIds { get; set; } = new List<Guid>();

        /// <summary>
        /// Gets or sets the (optional) user-friendly list of permissions for UI presentation (e.g. multi-select).
        /// This is populated when returning the model to the UI for editing.
        /// </summary>
        public IEnumerable<SelectViewModel>? AvailablePermissions { get; set; }

        /// <summary>
        /// Gets or sets a count of users currently assigned to this role (read model convenience).
        /// </summary>
        public int UserCount { get; set; }

        /// <summary>
        /// Gets or sets a count of permissions currently granted to this role (read model convenience).
        /// </summary>
        public int PermissionCount { get; set; }

        #region Audit

        /// <summary>
        /// Gets or sets the username or identifier of the user who created the role.
        /// </summary>
        public string? CreatedBy { get; set; }

        /// <summary>
        /// Gets or sets the date and time (UTC) when the role was created.
        /// </summary>
        public DateTime? CreatedOn { get; set; }

        /// <summary>
        /// Gets or sets the username or identifier of the user who last modified the role.
        /// </summary>
        public string? ModifiedBy { get; set; }

        /// <summary>
        /// Gets or sets the date and time (UTC) when the role was last modified.
        /// </summary>
        public DateTime? ModifiedOn { get; set; }

        /// <summary>
        /// Gets or sets the version token (for concurrency / informational display).
        /// </summary>
        public string? Version { get; set; }

        #endregion
    }
}
