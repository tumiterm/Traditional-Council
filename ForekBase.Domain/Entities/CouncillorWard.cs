// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Purpose:         Defines the CouncillorWard Class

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
    /// One municipal electoral ward a councillor represents, for a period.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Replaces <c>Councillor.ForcedWardFK</c>, which was a non-nullable Guid with no foreign
    /// key and no navigation: it could hold a ward in another municipality, or a value that
    /// was not a ward at all, and a PR councillor was forced to carry one anyway.
    /// </para>
    /// <para>
    /// A relationship with effective dates rather than a column, so that a change of ward is
    /// recorded rather than overwritten - the councillor who held a ward last term is still
    /// answerable for it. <see cref="EndedOn"/> null means the assignment is current.
    /// </para>
    /// <para>
    /// <b>Shared, not tenant-scoped</b>, like <see cref="Councillor"/> and <see cref="Ward"/>.
    /// A ward councillor commonly represents communities under more than one traditional
    /// council, so the assignment cannot belong to one of them.
    /// </para>
    /// <para>
    /// <see cref="IsSubstantive"/> separates the officeholder from someone acting in their
    /// place. Only substantive assignments are held to one-per-ward, so an acting councillor
    /// does not collide with the person they are standing in for.
    /// </para>
    /// </remarks>
    [Table("CouncillorWard", Schema = "Location")]
    [Index(nameof(CouncillorId), nameof(WardId), nameof(StartedOn), IsUnique = true)]
    public class CouncillorWard : IEntity
    {
        /// <summary>Gets or sets the unique identifier for the assignment.</summary>
        public Guid Id { get; set; } = Guid.NewGuid();

        /// <summary>Gets or sets the councillor.</summary>
        public Guid CouncillorId { get; set; }

        /// <summary>Gets or sets the councillor this assignment belongs to.</summary>
        public Councillor Councillor { get; set; }

        /// <summary>Gets or sets the municipal electoral ward.</summary>
        public Guid WardId { get; set; }

        /// <summary>Gets or sets the ward this assignment covers.</summary>
        public Ward Ward { get; set; }

        /// <summary>Gets or sets the date the councillor took the ward.</summary>
        public DateTime StartedOn { get; set; }

        /// <summary>
        /// Gets or sets the date the assignment ended, or null while it is current.
        /// </summary>
        public DateTime? EndedOn { get; set; }

        /// <summary>
        /// Gets or sets whether this is the substantive appointment rather than an acting one.
        /// </summary>
        /// <remarks>
        /// At most one <b>current substantive</b> assignment may exist per ward, enforced by a
        /// filtered unique index in <c>ApplicationDbContext</c>. Acting assignments are not
        /// constrained, because an acting councillor serves alongside a vacancy or a suspended
        /// officeholder.
        /// </remarks>
        public bool IsSubstantive { get; set; } = true;

        /// <summary>Gets or sets why the assignment ended, where it has. Optional.</summary>
        [MaxLength(512)]
        public string? EndReason { get; set; }

        #region IEntity

        /// <summary>A short label for the assignment, for the generic repository.</summary>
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
