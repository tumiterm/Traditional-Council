// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Purpose:         Defines the CouncillorChange Class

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
    /// One recorded change to a councillor's standing or political affiliation.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Requirements 24, 25, 28, 30 and 31. The councillor record holds today's facts; this
    /// holds how they got there, which is what makes "the complete term of office and
    /// representation history" answerable.
    /// </para>
    /// <para>
    /// Ward changes are <b>not</b> here: <see cref="CouncillorWard"/> already records them
    /// with effective dates, and duplicating that would give two accounts of one fact. A
    /// councillor's history is this table and their ward assignments read together.
    /// </para>
    /// <para>
    /// <b>Shared</b>, like the councillor it belongs to. A change of office is a public fact
    /// about a public officeholder, and a tenant-scoped history would fragment across the
    /// councils that share them - the duplication this module set out to avoid.
    /// </para>
    /// <para>
    /// Nothing updates or deletes a row here. Requirement 55 forbids removing historical
    /// councillor records, and the service only ever appends.
    /// </para>
    /// </remarks>
    [Table("CouncillorChange", Schema = "MasterData")]
    [Index(nameof(CouncillorId), nameof(EffectiveOn))]
    public class CouncillorChange : IEntity
    {
        /// <summary>Gets or sets the unique identifier for the change.</summary>
        public Guid Id { get; set; } = Guid.NewGuid();

        /// <summary>Gets or sets the councillor the change is about.</summary>
        public Guid CouncillorId { get; set; }

        /// <summary>Gets or sets the councillor this change belongs to.</summary>
        public Councillor Councillor { get; set; }

        /// <summary>Gets or sets what changed.</summary>
        public eCouncillorChangeType ChangeType { get; set; }

        /// <summary>Gets or sets the value before the change, as displayed.</summary>
        [MaxLength(150)]
        public string? PreviousValue { get; set; }

        /// <summary>Gets or sets the value after the change, as displayed.</summary>
        [MaxLength(150)]
        public string? NewValue { get; set; }

        /// <summary>Gets or sets why the change was made.</summary>
        /// <remarks>
        /// Required by the service for anything that takes a councillor out of office: a
        /// removal with no recorded reason cannot be answered for afterwards.
        /// </remarks>
        [MaxLength(512)]
        public string? Reason { get; set; }

        /// <summary>Gets or sets the date the change took effect.</summary>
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
