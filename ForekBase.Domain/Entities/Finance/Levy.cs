// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Created By:      IF Oliphant (on IFOliphantPC)
// Created Date:    20/Jun/2025 14:59 PM
// Purpose:         Defines the Levy Class

#region Usings
using ForekBase.Domain.Entities.Common;
using ForekBase.Domain.Entities.Enums;
using System;
using System.ComponentModel.DataAnnotations.Schema;
#endregion

namespace ForekBase.Domain.Entities.Finance
{
    /// <summary>
    /// Represents a fee or charge imposed by the Traditional Council or a module (e.g., annual levy, cemetery fee, circumcision fee).
    /// </summary>
    [Table("Levy", Schema = "Finance")]
    public class Levy : IEntity
    {
        /// <summary>
        /// The unique identifier of the levy.
        /// </summary>
        public Guid Id { get; set; } = Guid.NewGuid();

        /// <summary>
        /// The descriptive name of the levy.
        /// </summary>
        public eLevy Name { get; set; }

        /// <summary>
        /// The standard amount required for this levy.
        /// </summary>
        // EF defaults an unconfigured decimal to decimal(18,2) and warns that values
        // may be silently truncated. Stated explicitly for a money column.
        [Column(TypeName = "decimal(18,2)")]
        public decimal Amount { get; set; }

        /// <summary>
        /// Indicates whether this levy is recurring (e.g., annually).
        /// </summary>
        public bool IsRecurring { get; set; }

        /// <summary>
        /// The frequency of the levy, such as "Annual", "Once-Off", or "Monthly".
        /// </summary>
        public eFrequency Frequency { get; set; }

        #region IEntity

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
