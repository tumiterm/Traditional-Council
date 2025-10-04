// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Created By:      IF Oliphant (on IFOliphantPC)
// Created Date:    22/Sept/2025 22:09 PM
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
    /// Represents an action within a controller, 
    /// typically used for mapping or tracking application endpoints.
    /// </summary>
    [Table("ControllerAction", Schema = "Authentication")]
    public class ControllerAction : IEntity
    {
        /// <summary>
        /// Gets or sets the name of the action.
        /// </summary>
        /// <summary>
        /// Gets or sets the name of the controller that contains the action.
        /// </summary>
        public string ControllerName { get; set; }

        /// <summary>
        /// Gets or sets the name of the action method.
        /// </summary>
        /// <summary>
        /// Gets or sets the name of the action method.
        /// </summary>
        public string ActionName { get; set; }

        /// <summary>
        /// Gets or sets the HTTP method (e.g., GET, POST, PUT, DELETE) 
        /// that the action responds to.
        /// </summary>
        public string HttpMethod { get; set; }

        /// <summary>
        /// Gets or sets the default permission required to access the action.
        /// Defaults to <see cref="ePermission.View"/>.
        /// </summary>
        public ePermission DefaultRequiredPermission { get; set; } = ePermission.View;
        public bool IsSecured { get; set; } = true;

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
