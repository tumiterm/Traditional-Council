// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Purpose:         Defines the ChiefChange Class

#region Usings
using ForekBase.Domain.Entities.Common;
using ForekBase.Domain.Entities.Enums;
using Microsoft.EntityFrameworkCore;
using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
#endregion

namespace ForekBase.Domain.Entities
{
    /// <summary>
    /// One recorded change to a traditional leader's standing or official title.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Requirements 67, 68, 69, 74 and 75. The chief record holds today's facts; this holds
    /// how they got there, which is what a traditional leadership register is for.
    /// </para>
    /// <para>
    /// Nothing updates or deletes a row here. Requirement 91 forbids removing historical
    /// leadership records, and the service only ever appends.
    /// </para>
    /// </remarks>
    [Table("ChiefChange", Schema = "MasterData")]
    [Index(nameof(ChiefId), nameof(EffectiveOn))]
    public class ChiefChange : IEntity
    {
        /// <summary>Gets or sets the unique identifier for the change.</summary>
        public Guid Id { get; set; } = Guid.NewGuid();

        /// <summary>Gets or sets the leader the change is about.</summary>
        public Guid ChiefId { get; set; }

        /// <summary>Gets or sets the leader this change belongs to.</summary>
        public Chief Chief { get; set; }

        /// <summary>Gets or sets what changed.</summary>
        public eChiefChangeType ChangeType { get; set; }

        /// <summary>Gets or sets the value before the change, as displayed.</summary>
        [MaxLength(150)]
        public string? PreviousValue { get; set; }

        /// <summary>Gets or sets the value after the change, as displayed.</summary>
        [MaxLength(150)]
        public string? NewValue { get; set; }

        /// <summary>Gets or sets why the change was made.</summary>
        /// <remarks>
        /// Required by the service for anything that ends a leader's term of office: a
        /// removal with no recorded reason cannot be answered for afterwards, and a
        /// traditional leadership removal is more likely than most to be questioned later.
        /// </remarks>
        [MaxLength(512)]
        public string? Reason { get; set; }

        /// <summary>Gets or sets the date the change took effect.</summary>
        /// <remarks>Requirement 69.</remarks>
        public DateTime EffectiveOn { get; set; }

        #region IEntity

        /// <summary>A short label for the change, for the generic repository.</summary>
        [MaxLength(200)]
        public string Name { get; set; }

        public string CreatedBy { get; set; } = "System";

        public DateTime CreatedOn { get; set; } = DateTime.UtcNow;

        public string ModifiedBy { get; set; } = "System";

        public DateTime ModifiedOn { get; set; } = DateTime.UtcNow;

        public bool IsActive { get; set; } = true;

        public string Version { get; set; } = "1.0.0";

        #endregion
    }
}
