// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Purpose:         Defines the ChiefSuccession Class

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
    /// A named successor to a traditional leadership position.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Requirements 71, 72, 73 and 74. The position is the <b>traditional council</b>, not
    /// the outgoing chief: a chieftaincy outlives the person holding it, and the register is
    /// of the position's leaders over time.
    /// </para>
    /// <para>
    /// <see cref="Status"/> is the point of the entity. Requirement 73 asks the system to
    /// distinguish a proposed successor from a recognised one, and conflating the two is
    /// how a contested succession quietly becomes a fact in the record. A successor is
    /// Proposed until the recognising authority says otherwise, and may end up Declined or
    /// Disputed instead.
    /// </para>
    /// <para>
    /// <see cref="SuccessorChiefId"/> is nullable because a proposed successor often has no
    /// chief record yet - they are a name put forward by the royal house, and only become a
    /// <see cref="Chief"/> on recognition.
    /// </para>
    /// </remarks>
    [Table("ChiefSuccession", Schema = "MasterData")]
    [Index(nameof(TraditionalCouncilId), nameof(Status))]
    public class ChiefSuccession : IEntity
    {
        /// <summary>Gets or sets the unique identifier for the succession record.</summary>
        public Guid Id { get; set; } = Guid.NewGuid();

        /// <summary>Gets or sets the leadership position - the traditional council.</summary>
        public Guid TraditionalCouncilId { get; set; }

        /// <summary>Gets or sets the council whose leadership this concerns.</summary>
        public TraditionalCouncil TraditionalCouncil { get; set; }

        /// <summary>Gets or sets the leader being succeeded, where there is one.</summary>
        /// <remarks>Null where the position was already vacant.</remarks>
        public Guid? OutgoingChiefId { get; set; }

        /// <summary>Gets or sets the outgoing leader.</summary>
        public Chief? OutgoingChief { get; set; }

        /// <summary>
        /// Gets or sets the successor's own chief record, once they have one.
        /// </summary>
        /// <remarks>
        /// Null while the successor is only proposed: they are a name from the royal house
        /// and become a <see cref="Chief"/> when recognised.
        /// </remarks>
        public Guid? SuccessorChiefId { get; set; }

        /// <summary>Gets or sets the successor's chief record.</summary>
        public Chief? SuccessorChief { get; set; }

        /// <summary>Gets or sets the successor's name as put forward.</summary>
        [Required, MaxLength(200)]
        public string SuccessorName { get; set; }

        /// <summary>
        /// Gets or sets the basis of the claim - the customary ground on which this person
        /// succeeds. Optional.
        /// </summary>
        [MaxLength(512)]
        public string? BasisOfClaim { get; set; }

        /// <summary>Gets or sets where the succession stands.</summary>
        public eSuccessionStatus Status { get; set; } = eSuccessionStatus.Proposed;

        /// <summary>Gets or sets when the successor was put forward.</summary>
        public DateTime ProposedOn { get; set; }

        /// <summary>Gets or sets when recognition was granted, where it has been.</summary>
        public DateTime? RecognisedOn { get; set; }

        /// <summary>
        /// Gets or sets the authority that recognised, declined or is considering the
        /// succession. Optional.
        /// </summary>
        [MaxLength(150)]
        public string? RecognisedBy { get; set; }

        /// <summary>Gets or sets any further detail. Optional.</summary>
        /// <remarks>
        /// Requirement 72 also asks for supporting documentation. Documents are Phase D,
        /// which does them once for the whole module rather than only here.
        /// </remarks>
        [MaxLength(1000)]
        public string? Notes { get; set; }

        #region IEntity

        /// <summary>A short label for the record, for the generic repository.</summary>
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
