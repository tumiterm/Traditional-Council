// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Purpose:         Defines the CouncilResponsibility Class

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
    /// One responsibility, carried either by a council position or by a particular member.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Requirements 18 and 24. Requirement 24 is the responsibilities that come with a
    /// position - the secretary keeps the minutes, whoever the secretary is. Requirement 18 is
    /// the ones given to a person on top of that.
    /// </para>
    /// <para>
    /// Both are the same thing, so they are one table with two possible parents and a check
    /// constraint saying exactly one is set. Two tables would have meant two screens and two
    /// queries to answer the only question anyone actually asks - <i>what is this member
    /// responsible for?</i> - which is the union of the two. Holding them apart would have
    /// made the common case harder to serve than the storage was worth.
    /// </para>
    /// <para>
    /// The previous answer to both requirements was <c>Notes</c>, a free-text column on the
    /// membership. A paragraph of prose is not an assignable, listable responsibility.
    /// </para>
    /// </remarks>
    [Table("CouncilResponsibility", Schema = "MasterData")]
    [Index(nameof(CouncilPositionId))]
    [Index(nameof(TraditionalCouncilMemberId))]
    public class CouncilResponsibility : IEntity
    {
        /// <summary>Gets or sets the unique identifier for the responsibility.</summary>
        public Guid Id { get; set; } = Guid.NewGuid();

        /// <summary>
        /// Gets or sets the position this responsibility comes with, where it belongs to a
        /// position.
        /// </summary>
        /// <remarks>
        /// Requirement 24. Exactly one of this and
        /// <see cref="TraditionalCouncilMemberId"/> is set; a check constraint enforces it.
        /// </remarks>
        public Guid? CouncilPositionId { get; set; }

        /// <summary>Gets or sets the position this responsibility comes with.</summary>
        public CouncilPosition? CouncilPosition { get; set; }

        /// <summary>
        /// Gets or sets the member this responsibility was given to, where it belongs to a
        /// person.
        /// </summary>
        /// <remarks>Requirement 18.</remarks>
        public Guid? TraditionalCouncilMemberId { get; set; }

        /// <summary>Gets or sets the member this responsibility was given to.</summary>
        public TraditionalCouncilMembers? TraditionalCouncilMember { get; set; }

        /// <summary>Gets or sets what the member or position is responsible for.</summary>
        [Required]
        [MaxLength(300)]
        public string Description { get; set; }

        /// <summary>Gets or sets further detail, where the description is not enough.</summary>
        [MaxLength(1000)]
        public string? Detail { get; set; }

        /// <summary>
        /// Gets or sets the date the responsibility was taken on.
        /// </summary>
        /// <remarks>
        /// Meaningful for a member's own responsibility. For a position's, it is simply when
        /// the responsibility was recorded against the position.
        /// </remarks>
        public DateTime AssignedOn { get; set; } = DateTime.UtcNow.Date;

        /// <summary>Gets or sets the date the member stopped carrying it, where they have.</summary>
        /// <remarks>
        /// Null while the responsibility still stands. Ending one rather than deleting it
        /// keeps the record of who was answerable for what, and when.
        /// </remarks>
        public DateTime? EndedOn { get; set; }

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
