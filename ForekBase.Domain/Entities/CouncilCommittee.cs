// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Purpose:         Defines the CouncilCommittee Class

#region Usings
using ForekBase.Domain.Entities.Common;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
#endregion

namespace ForekBase.Domain.Entities
{
    /// <summary>
    /// A committee or subcommittee of one traditional council.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Module 03 requirement 22, which had been Missing because no committee existed anywhere
    /// in the codebase.
    /// </para>
    /// <para>
    /// <b>A committee belongs to a council, unlike a position.</b> Council positions are a
    /// vocabulary shared across a tenant - every council has a chairperson, and they are the
    /// same kind of thing - so <c>CouncilPosition</c> has no council on it. A committee is not
    /// a vocabulary: the Finance Committee of one council is a different body from the Finance
    /// Committee of another, with its own members and its own terms of reference. So this
    /// carries <see cref="TraditionalCouncilId"/>, and it is in the Phase H council allow-list.
    /// </para>
    /// <para>
    /// <b>A subcommittee is a committee with a parent</b> rather than a table of its own. The
    /// two differ in nothing but where they sit, and a second table would have duplicated every
    /// rule and every screen. Nesting is deliberately limited to one level - a subcommittee may
    /// not itself have subcommittees - because nothing asks for deeper nesting, and a
    /// self-referencing table with no depth limit is how you end up with a committee that is
    /// its own grandparent and a screen that recurses forever.
    /// </para>
    /// <para>
    /// <b>Disbanding is not deleting.</b> <see cref="DisbandedOn"/> records that a committee
    /// has stopped existing while its membership history stays readable, the same way a
    /// membership ends rather than vanishing. A disbanded committee takes no new members.
    /// </para>
    /// </remarks>
    [Table("CouncilCommittee", Schema = "MasterData")]
    [Index(nameof(TraditionalCouncilId), nameof(Name))]
    public class CouncilCommittee : IEntity
    {
        /// <summary>Gets or sets the unique identifier for the committee.</summary>
        public Guid Id { get; set; } = Guid.NewGuid();

        /// <summary>Gets or sets the council the committee belongs to.</summary>
        public Guid TraditionalCouncilId { get; set; }

        /// <summary>Gets or sets the council the committee belongs to.</summary>
        public TraditionalCouncil TraditionalCouncil { get; set; }

        /// <summary>
        /// Gets or sets the committee this one is a subcommittee of, where it is one.
        /// </summary>
        /// <remarks>
        /// Null for a committee of the council itself. A subcommittee's parent must belong to
        /// the same council, and may not itself be a subcommittee.
        /// </remarks>
        public Guid? ParentCommitteeId { get; set; }

        /// <summary>Gets or sets the committee this one is a subcommittee of.</summary>
        public CouncilCommittee ParentCommittee { get; set; }

        /// <summary>Gets or sets this committee's subcommittees.</summary>
        public ICollection<CouncilCommittee> Subcommittees { get; set; }
            = new List<CouncilCommittee>();

        /// <summary>Gets or sets the committee's name.</summary>
        [Required]
        [MaxLength(200)]
        public string Name { get; set; }

        /// <summary>Gets or sets what the committee is for.</summary>
        /// <remarks>
        /// The terms of reference in the council's own words. Optional, because a council may
        /// well establish a committee before it has written them down, and refusing the record
        /// until the prose exists would only mean the committee is not recorded at all.
        /// </remarks>
        [MaxLength(2000)]
        public string? TermsOfReference { get; set; }

        /// <summary>Gets or sets the date the council established the committee.</summary>
        public DateTime EstablishedOn { get; set; }

        /// <summary>
        /// Gets or sets the date the committee was disbanded, where it has been.
        /// </summary>
        /// <remarks>Null while the committee still exists.</remarks>
        public DateTime? DisbandedOn { get; set; }

        /// <summary>Gets or sets why the committee was disbanded.</summary>
        [MaxLength(512)]
        public string? DisbandReason { get; set; }

        /// <summary>Gets or sets the members who sit, or have sat, on the committee.</summary>
        public ICollection<CouncilCommitteeMember> Members { get; set; }
            = new List<CouncilCommitteeMember>();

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
