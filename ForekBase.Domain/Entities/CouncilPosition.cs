// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Purpose:         Defines the CouncilPosition Class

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
    /// A position on a traditional council that a member may hold.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Requirement 9, and the reason it was Partial until now. The positions used to be an
    /// enum: adding one needed a code change and a deployment, so "configure available
    /// council positions" could not honestly be called done. I argued in the Phase A
    /// assessment that a table without a screen would be no better - an enum with a slower
    /// lookup - and that remains true, which is why this arrives together with the screen
    /// that maintains it.
    /// </para>
    /// <para>
    /// <see cref="IsSingleOccupant"/> is the property the enum could not express: whether only
    /// one member of a council may hold this position at a time. It is denormalised onto
    /// <see cref="CouncilMemberPosition"/> because the uniqueness guarantee is a filtered
    /// index, and a filtered index cannot reach into another table.
    /// </para>
    /// <para>
    /// <see cref="IsSystem"/> marks the positions seeded from the specification. They may be
    /// renamed and their responsibilities changed, but they cannot be deleted, because stored
    /// memberships and history rows refer to them.
    /// </para>
    /// </remarks>
    [Table("CouncilPosition", Schema = "MasterData")]
    public class CouncilPosition : IEntity
    {
        /// <summary>Gets or sets the unique identifier for the position.</summary>
        public Guid Id { get; set; } = Guid.NewGuid();

        /// <summary>Gets or sets the position's name, as it is shown to the user.</summary>
        [Required]
        [MaxLength(120)]
        public string Name { get; set; }

        /// <summary>
        /// Gets or sets whether only one member of a council may hold this position at a time.
        /// </summary>
        /// <remarks>
        /// Requirement 20. True for the chairperson, the deputy chairperson, the secretary,
        /// the deputy secretary and the treasurer; false for an ordinary council member, of
        /// whom a council has many.
        /// </remarks>
        public bool IsSingleOccupant { get; set; }

        /// <summary>
        /// Gets or sets the order the position is listed in.
        /// </summary>
        /// <remarks>
        /// A council's composition reads in a conventional order - chairperson first, ordinary
        /// members last - which is neither alphabetical nor the order positions were created.
        /// </remarks>
        public int DisplayOrder { get; set; }

        /// <summary>
        /// Gets or sets whether this position was seeded from the specification.
        /// </summary>
        /// <remarks>
        /// A system position cannot be deleted. Memberships and history rows refer to it, and
        /// the specification names it, so removing it would make stored records unreadable.
        /// </remarks>
        public bool IsSystem { get; set; }

        /// <summary>
        /// Gets or sets the ordinal of the enum member this position replaced, where it
        /// replaced one.
        /// </summary>
        /// <remarks>
        /// Kept so the migration that moved memberships off
        /// <c>eTraditionalCouncilMemberPosition</c> can be read, re-run and audited, and so
        /// that the member's cached <c>Position</c> column can still be written for the
        /// screens that have not moved over. Null for a position someone added themselves.
        /// </remarks>
        public int? LegacyOrdinal { get; set; }

        /// <summary>Gets or sets the responsibilities that come with this position.</summary>
        /// <remarks>Requirement 24.</remarks>
        public ICollection<CouncilResponsibility> Responsibilities { get; set; }
            = new List<CouncilResponsibility>();

        /// <summary>Gets or sets the memberships that hold this position.</summary>
        public ICollection<CouncilMemberPosition> Holders { get; set; }
            = new List<CouncilMemberPosition>();

        /// <inheritdoc/>
        public string CreatedBy { get; set; } = "System";

        /// <inheritdoc/>
        public DateTime CreatedOn { get; set; } = DateTime.UtcNow;

        /// <inheritdoc/>
        public string ModifiedBy { get; set; } = "System";

        /// <inheritdoc/>
        public DateTime ModifiedOn { get; set; } = DateTime.UtcNow;

        /// <summary>
        /// Gets or sets whether the position is available for new appointments.
        /// </summary>
        /// <remarks>
        /// Retiring a position is how one is taken out of use without deleting it. Members who
        /// already hold it keep it; it simply stops being offered.
        /// </remarks>
        public bool IsActive { get; set; } = true;

        /// <inheritdoc/>
        public string Version { get; set; } = "1.0.0";
    }
}
