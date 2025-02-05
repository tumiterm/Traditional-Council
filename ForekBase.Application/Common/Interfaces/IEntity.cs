// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Created By:      IF Oliphant (on IFOliphantPC)
// Created Date:    01/01/2025 15:39 PM
// Purpose:         Defines the Base Class

using System;

namespace ForekBase.Application.Common.Interfaces
{

    /// <summary>
    /// Represents the base interface for entities, providing common properties for tracking and managing entity state.
    /// </summary>
    public interface IEntity
    {

        /// <summary>
        /// Gets or sets a value indicating whether the entity is active.
        /// </summary>
        bool IsActive { get; set; }

        /// <summary>
        /// Gets or sets the user who created the entity.
        /// </summary>
        string CreatedBy { get; set; }

        /// <summary>
        /// Gets or sets the user who last updated the entity.
        /// This is nullable to indicate that an entity may not yet have been updated.
        /// </summary>
        string? UpdatedBy { get; set; }

        /// <summary>
        /// Gets or sets the date and time when the entity was created.
        /// </summary>
        DateTime CreatedOn { get; set; }

        /// <summary>
        /// Gets or sets the date and time when the entity was last modified.
        /// This is nullable to indicate that an entity may not yet have been modified.
        /// </summary>
        DateTime? ModifiedOn { get; set; }
    }
}
