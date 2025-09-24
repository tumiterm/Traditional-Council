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
    [Table("ControllerAction", Schema = "Permissions")]
    public class ControllerAction : IEntity
    {
        /// <summary>
        /// Gets or sets the name of the action.
        /// </summary>
        public string ActionName { get; set; }
        public string ControllerName { get; set; }  
        public string HttpMethod { get; set; }      
        public ePermission DefaultRequiredPermission { get; set; } = ePermission.View;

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
