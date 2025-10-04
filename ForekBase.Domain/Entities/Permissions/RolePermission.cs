// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Created By:      IF Oliphant (on IFOliphantPC)
// Created Date:    22/Sept/2025 22:10 PM
// Purpose:         Defines the ControllerAction Class

#region Usings
using ForekBase.Domain.Entities.Common;
using ForekBase.Domain.Entities.Enums;
using System;
using System.ComponentModel.DataAnnotations.Schema;
#endregion

namespace ForekBase.Domain.Entities.Permissions
{
    /// <summary>
    /// Represents the association between a role and a controller action.
    /// Defines which actions a given role is permitted to execute.
    /// </summary>
    [Table("RolePermission", Schema = "Authentication")]
    public class RolePermission : IEntity
    {
        /// <summary>
        /// Gets or sets the unique identifier of the role.
        /// </summary>
        public Guid RoleId { get; set; }

        /// <summary>
        /// Gets or sets the role that is assigned the permission.
        /// </summary>
        public Role Role { get; set; }

        /// <summary>
        /// Gets or sets the unique identifier of the controller action.
        /// </summary>
        public Guid ControllerActionId { get; set; }

        /// <summary>
        /// Gets or sets the controller action that the role has permission to access.
        /// </summary>
        public ControllerAction ControllerAction { get; set; }

        /// <summary>
        /// Gets or sets the permissions allowed.
        /// </summary>
        public ePermission AllowedPermissions { get; set; }

        #region IEntity

        /// <summary>
        /// Gets or sets the unique identifier.
        /// </summary>
        public Guid Id { get; set; } = Guid.NewGuid();

        /// <summary>
        /// Gets or sets the name.
        /// </summary>
        public string Name { get; set; }

        /// <summary>
        /// The username or identifier of the user who created the entity.
        /// </summary>
        public string CreatedBy { get; set; } = "System";

        /// <summary>
        /// The date and time when the entity record was created.
        /// </summary>
        public DateTime CreatedOn { get; set; } = DateTime.UtcNow;

        /// <summary>
        /// The username or identifier of the user who last modified the record.
        /// </summary>
        public string ModifiedBy { get; set; } = "System";

        /// <summary>
        /// The date and time when the record was last modified.
        /// </summary>

        public DateTime ModifiedOn { get; set; } = DateTime.UtcNow;

        /// <summary>
        /// Indicates whether the record is currently active.
        /// </summary>
        public bool IsActive { get; set; } = true;

        /// <summary>
        /// The version identifier for tracking changes or updates to the record.
        /// </summary>
        public string Version { get; set; } = "1.0.0";
        #endregion
    }
}
