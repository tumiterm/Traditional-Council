// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Purpose:         Defines the CouncilMembershipChange Class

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
    /// One recorded change to a council membership - its standing, its position or its term.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Module 03 requirements 36, 47 and 65. The membership record holds today's facts; this
    /// holds how they got there. Requirement 36 is the reason it exists in this shape: a
    /// member may move from one position to another <i>without losing their previous
    /// appointment history</i>, which is only possible if the history is a separate record
    /// rather than the current state of the membership row.
    /// </para>
    /// <para>
    /// Nothing updates or deletes a row here. Requirements 71 and 72 forbid losing historical
    /// membership records, and the service only ever appends.
    /// </para>
    /// <para>
    /// The same shape as <c>ChiefChange</c> and <c>CouncillorChange</c>, with one addition:
    /// <see cref="Authority"/>. Requirement 46 makes a suspension or removal subject to the
    /// applicable procedure <i>and authority</i>, so the record has to be able to say on
    /// whose authority it happened, not only why.
    /// </para>
    /// </remarks>
    [Table("CouncilMembershipChange", Schema = "MasterData")]
    [Index(nameof(TraditionalCouncilMemberId), nameof(EffectiveOn))]
    public class CouncilMembershipChange : IEntity
    {
        /// <summary>Gets or sets the unique identifier for the change.</summary>
        public Guid Id { get; set; } = Guid.NewGuid();

        /// <summary>Gets or sets the membership the change is about.</summary>
        public Guid TraditionalCouncilMemberId { get; set; }

        /// <summary>Gets or sets the membership this change belongs to.</summary>
        public TraditionalCouncilMembers TraditionalCouncilMember { get; set; }

        /// <summary>Gets or sets what changed.</summary>
        public eCouncilMembershipChangeType ChangeType { get; set; }

        /// <summary>Gets or sets the value before the change, as displayed.</summary>
        [MaxLength(150)]
        public string? PreviousValue { get; set; }

        /// <summary>Gets or sets the value after the change, as displayed.</summary>
        [MaxLength(150)]
        public string? NewValue { get; set; }

        /// <summary>Gets or sets why the change was made.</summary>
        /// <remarks>
        /// Requirement 47. Required by the service for anything that ends a membership: a
        /// removal with no recorded reason cannot be answered for afterwards.
        /// </remarks>
        [MaxLength(512)]
        public string? Reason { get; set; }

        /// <summary>
        /// Gets or sets the authority on whose decision the change was made.
        /// </summary>
        /// <remarks>Requirement 46.</remarks>
        [MaxLength(256)]
        public string? Authority { get; set; }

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
