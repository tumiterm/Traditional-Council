// Created By:      IF Oliphant (on IFOliphantPC)\
// Created Date:    29/04/2025 07:24 PM
// Purpose:         Defines the Hearing Class
// <copyright>
//     Copyright © Forek ICT.
// </copyright>

#region Usings
using ForekBase.Domain.Entities.Common;
using System;
using System.ComponentModel.DataAnnotations.Schema;
#endregion

namespace ForekBase.Domain.Entities
{
    [Table("Hearing", Schema = "Legal")]

    public class Hearing : IEntity
    {
        public DateTime HearingDate { get; set; }
        public string Outcome { get; set; }
        public Guid DisputeId { get; set; }
        public DisciplinaryAction DisciplinaryAction { get; set; }
        #region IEntity

        /// <summary>
        /// Gets or sets the unique identifier for the Village.
        /// </summary>
        public Guid Id { get; set; } = Guid.NewGuid();

        /// <summary>
        /// Gets or sets the name of the Village.
        /// </summary>
        public string Name { get; set; }

        /// <summary>
        /// The username or identifier of the user who created the village record.
        /// </summary>
        public string CreatedBy { get; set; } = "System";

        /// <summary>
        /// The date and time when the village record was created.
        /// </summary>
        public DateTime CreatedOn { get; set; } = DateTime.UtcNow;

        /// <summary>
        /// The username or identifier of the user who last modified the village record.
        /// </summary>
        public string ModifiedBy { get; set; } = "System";

        /// <summary>
        /// The date and time when the village record was last modified.
        /// </summary>

        public DateTime ModifiedOn { get; set; } = DateTime.UtcNow;

        /// <summary>
        /// Indicates whether the village record is currently active.
        /// </summary>
        public bool IsActive { get; set; } = true;

        /// <summary>
        /// The version identifier for tracking changes or updates to the village record.
        /// </summary>
        public string Version { get; set; } = "1.0.0";
        #endregion
    }
}
