// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Purpose:         Defines the CouncilMemberPosition Class

#region Usings
using ForekBase.Domain.Entities.Common;
using Microsoft.EntityFrameworkCore;
using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
#endregion

namespace ForekBase.Domain.Entities
{
    /// <summary>
    /// One position held by one council member, for a period.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Requirements 19 and 39. A member used to hold exactly one position, because it was a
    /// column: two positions meant two membership rows, which collided with requirement 21's
    /// rule that one person has one current membership. The position therefore had to move
    /// off the member and into a row of its own.
    /// </para>
    /// <para>
    /// Every substantive seat is <b>mirrored</b> here from
    /// <c>TraditionalCouncilMembers.Position</c>, which stays authoritative for it. That is
    /// not duplication for its own sake: single occupancy is guaranteed by a filtered unique
    /// index, a filtered index cannot read another table, and so the rule can only be
    /// expressed over a flag denormalised onto the indexed row. Both
    /// <see cref="TraditionalCouncilId"/> and <see cref="IsSingleOccupant"/> are here for that
    /// reason. Without the mirror, a position could be one member's substantive seat and
    /// another's additional one with neither index able to see the other; with it, additional
    /// and acting holdings are checked against substantive ones in one place.
    /// </para>
    /// <para>
    /// An <b>acting</b> appointment (requirements 39 and 40) is this row with
    /// <see cref="IsActing"/> set and a <see cref="HeldUntil"/> date. An acting holder does
    /// not take the seat from a substantive one, so acting rows are excluded from the
    /// occupancy index - somebody may act in a position whose substantive holder is suspended,
    /// which is the usual reason for acting at all.
    /// </para>
    /// </remarks>
    [Table("CouncilMemberPosition", Schema = "MasterData")]
    [Index(nameof(TraditionalCouncilMemberId), nameof(HeldFrom))]
    public class CouncilMemberPosition : IEntity
    {
        /// <summary>Gets or sets the unique identifier for the holding.</summary>
        public Guid Id { get; set; } = Guid.NewGuid();

        /// <summary>Gets or sets the membership that holds the position.</summary>
        public Guid TraditionalCouncilMemberId { get; set; }

        /// <summary>Gets or sets the membership that holds the position.</summary>
        public TraditionalCouncilMembers TraditionalCouncilMember { get; set; }

        /// <summary>Gets or sets the position held.</summary>
        public Guid CouncilPositionId { get; set; }

        /// <summary>Gets or sets the position held.</summary>
        public CouncilPosition CouncilPosition { get; set; }

        /// <summary>
        /// Gets or sets the council the position is held on.
        /// </summary>
        /// <remarks>
        /// Denormalised from the membership so the occupancy index can be scoped to a council.
        /// Positions are shared across a tenant's councils, so without this a chairperson of
        /// one council would clash with the chairperson of another. Written by the service
        /// from the membership and never from a posted form.
        /// </remarks>
        public Guid TraditionalCouncilId { get; set; }

        /// <summary>
        /// Gets or sets whether only one member may hold this position at a time.
        /// </summary>
        /// <remarks>
        /// Denormalised from <see cref="CouncilPosition.IsSingleOccupant"/> for the filtered
        /// index. The service copies it whenever a holding is created, and the migration that
        /// changes a position's own flag updates every open holding of it in the same
        /// statement - a drift between the two would silently weaken the guarantee, so there
        /// is a guard for it.
        /// </remarks>
        public bool IsSingleOccupant { get; set; }

        /// <summary>
        /// Gets or sets whether this is the member's substantive position.
        /// </summary>
        /// <remarks>
        /// The one shown against their name and cached on the membership. A member holds at
        /// most one substantive position and any number of additional ones.
        /// </remarks>
        public bool IsSubstantive { get; set; }

        /// <summary>
        /// Gets or sets whether the member holds the position in an acting capacity.
        /// </summary>
        /// <remarks>Requirement 39.</remarks>
        public bool IsActing { get; set; }

        /// <summary>Gets or sets the date the member took the position.</summary>
        /// <remarks>Requirement 40, the commencement.</remarks>
        public DateTime HeldFrom { get; set; }

        /// <summary>
        /// Gets or sets the date the member gave it up, or is due to.
        /// </summary>
        /// <remarks>
        /// Requirement 40, the expiry. Null while the position is still held. An acting
        /// appointment should carry one: acting without an end date is just holding the
        /// position.
        /// </remarks>
        public DateTime? HeldUntil { get; set; }

        /// <summary>Gets or sets why the member gave the position up.</summary>
        [MaxLength(512)]
        public string? EndReason { get; set; }

        /// <inheritdoc/>
        [MaxLength(200)]
        public string Name { get; set; }

        /// <inheritdoc/>
        public string CreatedBy { get; set; } = "System";

        /// <inheritdoc/>
        public DateTime CreatedOn { get; set; } = DateTime.UtcNow;

        /// <inheritdoc/>
        public string ModifiedBy { get; set; } = "System";

        /// <inheritdoc/>
        public DateTime ModifiedOn { get; set; } = DateTime.UtcNow;

        /// <inheritdoc/>
        public bool IsActive { get; set; } = true;

        /// <inheritdoc/>
        public string Version { get; set; } = "1.0.0";
    }
}
