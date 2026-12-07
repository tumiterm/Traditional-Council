// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Purpose:         Defines the CouncilCommitteeMember Class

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
    /// One seat on one committee, held by one council member, for a period.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Module 03 requirements 22 and 23 together: who sits on the committee, and in what
    /// position. The shape is <c>CouncilMemberPosition</c>'s, which is the proven one in this
    /// module - a seat with a start, an optional end and a reason, so that a committee's
    /// history is readable rather than being overwritten each time somebody leaves it.
    /// </para>
    /// <para>
    /// <b>It is held by the membership, not by the person.</b> A seat points at
    /// <c>TraditionalCouncilMembers</c>, which is what makes "only this council's members may
    /// sit on this council's committees" expressible at all, and what lets a membership ending
    /// close the committee seats it carried. Pointing at the person instead would have allowed
    /// a resident who is not on the council to sit on its committees.
    /// </para>
    /// <para>
    /// <see cref="TraditionalCouncilId"/> and <see cref="IsSingleOccupant"/> are denormalised
    /// for exactly the reason they are on <c>CouncilMemberPosition</c>: single occupancy is
    /// guaranteed by a filtered unique index, and a filtered index cannot reach into another
    /// table to find out whether this position admits one holder or many. The service writes
    /// both from the committee and the position and never from a posted form.
    /// </para>
    /// </remarks>
    [Table("CouncilCommitteeMember", Schema = "MasterData")]
    [Index(nameof(CouncilCommitteeId), nameof(ServedFrom))]
    public class CouncilCommitteeMember : IEntity
    {
        /// <summary>Gets or sets the unique identifier for the seat.</summary>
        public Guid Id { get; set; } = Guid.NewGuid();

        /// <summary>Gets or sets the committee the seat is on.</summary>
        public Guid CouncilCommitteeId { get; set; }

        /// <summary>Gets or sets the committee the seat is on.</summary>
        public CouncilCommittee CouncilCommittee { get; set; }

        /// <summary>Gets or sets the membership holding the seat.</summary>
        public Guid TraditionalCouncilMemberId { get; set; }

        /// <summary>Gets or sets the membership holding the seat.</summary>
        public TraditionalCouncilMembers TraditionalCouncilMember { get; set; }

        /// <summary>Gets or sets the position held on the committee.</summary>
        /// <remarks>Requirement 23.</remarks>
        public eCommitteePosition Position { get; set; }

        /// <summary>
        /// Gets or sets the council the committee belongs to.
        /// </summary>
        /// <remarks>
        /// Denormalised from the committee so that Phase H's council filter and the occupancy
        /// index can both read it from the row they are looking at. Written by the service.
        /// </remarks>
        public Guid TraditionalCouncilId { get; set; }

        /// <summary>
        /// Gets or sets whether only one member of the committee may hold this position.
        /// </summary>
        /// <remarks>
        /// Denormalised from <see cref="CommitteePositionRules"/> for the filtered index. The
        /// service copies it whenever a seat is created, and there is a migration guard against
        /// the two drifting apart.
        /// </remarks>
        public bool IsSingleOccupant { get; set; }

        /// <summary>Gets or sets the date the member took the seat.</summary>
        public DateTime ServedFrom { get; set; }

        /// <summary>
        /// Gets or sets the date the member left the seat, or is due to.
        /// </summary>
        /// <remarks>Null while the seat is still held.</remarks>
        public DateTime? ServedUntil { get; set; }

        /// <summary>Gets or sets why the member left the seat.</summary>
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
