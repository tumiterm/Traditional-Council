// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Purpose:         Defines the CouncilLeadershipChange Class

#region Using Directive
using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using ForekBase.Domain.Entities.Common;
using Microsoft.EntityFrameworkCore;
#endregion

namespace ForekBase.Domain.Entities
{
    /// <summary>
    /// One occasion on which a traditional council's leadership position changed hands.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Requirements 26, 27, 70 and 74. The history belongs to the <b>position</b>, not to a
    /// person: a council outlives every chief who leads it, so a record hanging off
    /// <see cref="Chief"/> could never answer "who has led this council, and when".
    /// <see cref="ChiefChange"/> answers the other question — what happened to one leader —
    /// and the two are deliberately separate.
    /// </para>
    /// <para>
    /// Both chief columns are nullable and the pair of them says what happened:
    /// </para>
    /// <list type="bullet">
    /// <item>outgoing set, incoming null — the position was <b>vacated</b>;</item>
    /// <item>outgoing null, incoming set — a leader was <b>installed</b> into a vacant seat;</item>
    /// <item>both set — a <b>handover</b>, recorded as one event.</item>
    /// </list>
    /// <para>
    /// Append-only. Nothing in the application updates or deletes a row of this table.
    /// </para>
    /// </remarks>
    [Table("CouncilLeadershipChange", Schema = "MasterData")]
    [Index(nameof(TraditionalCouncilId), nameof(EffectiveOn))]
    public class CouncilLeadershipChange : IEntity
    {
        /// <summary>
        /// Gets or sets the council whose leadership position this concerns.
        /// </summary>
        public Guid TraditionalCouncilId { get; set; }

        /// <summary>
        /// Gets or sets the council whose leadership position this concerns.
        /// </summary>
        public TraditionalCouncil TraditionalCouncil { get; set; }

        /// <summary>
        /// Gets or sets the chief who left the position, where one did.
        /// </summary>
        public Guid? OutgoingChiefId { get; set; }

        /// <summary>
        /// Gets or sets the chief who left the position, where one did.
        /// </summary>
        public Chief OutgoingChief { get; set; }

        /// <summary>
        /// Gets or sets the chief who took the position, where one did.
        /// </summary>
        public Guid? IncomingChiefId { get; set; }

        /// <summary>
        /// Gets or sets the chief who took the position, where one did.
        /// </summary>
        public Chief IncomingChief { get; set; }

        /// <summary>
        /// Gets or sets why the position changed hands.
        /// </summary>
        /// <remarks>
        /// Carried over from the status change or the recognition that caused it, so the
        /// council's history and the leader's history give the same reason rather than two
        /// accounts of one event.
        /// </remarks>
        [MaxLength(512)]
        public string Reason { get; set; }

        /// <summary>
        /// Gets or sets the date the change took effect.
        /// </summary>
        /// <remarks>
        /// Distinct from <see cref="CreatedOn"/>, which is when the clerk typed it. A
        /// handover is frequently recorded weeks after the fact.
        /// </remarks>
        public DateTime EffectiveOn { get; set; }

        #region IEntity

        /// <inheritdoc />
        public Guid Id { get; set; } = Guid.NewGuid();

        /// <inheritdoc />
        [MaxLength(200)]
        public string Name { get; set; }

        /// <inheritdoc />
        public string CreatedBy { get; set; } = "System";

        /// <inheritdoc />
        public DateTime CreatedOn { get; set; } = DateTime.UtcNow;

        /// <inheritdoc />
        public string ModifiedBy { get; set; } = "System";

        /// <inheritdoc />
        public DateTime ModifiedOn { get; set; } = DateTime.UtcNow;

        /// <inheritdoc />
        public bool IsActive { get; set; } = true;

        /// <inheritdoc />
        public string Version { get; set; } = "1.0.0";

        #endregion
    }
}
