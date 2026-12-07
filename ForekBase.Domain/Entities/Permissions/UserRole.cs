// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Created By:      IF Oliphant (on IFOliphantPC)
// Created Date:    22/Sept/2025 22:11 PM
// Purpose:         Defines the UserRole Class

#region Usings
using ForekBase.Domain.Entities.Common;
using System;
using System.ComponentModel.DataAnnotations.Schema;
#endregion

namespace ForekBase.Domain.Entities.Permissions
{
    /// <summary>
    /// Represents the association between a user and a role.
    /// Used to define which roles are assigned to a given user.
    /// </summary>
    [Table("UserRole", Schema = "Authentication")]
    public class UserRole : IEntity
    {
        /// <summary>
        /// Gets or sets the identifier of the account the role is granted to.
        /// </summary>
        /// <remarks>
        /// <para>
        /// This is a <see cref="Authentication.UserAccount"/> identifier, and it is the column
        /// the authorization path reads: <c>PermissionCache</c> loads a user's grants with
        /// <c>ur.UserId == userId &amp;&amp; ur.IsActive</c>. It is mapped as a real foreign
        /// key to <c>Authentication.UserAccount</c> in <c>ApplicationDbContext</c>.
        /// </para>
        /// <para>
        /// <b>It had no foreign key and no index at all until Phase G.</b> A navigation
        /// property on this class pointed at <see cref="Entities.User"/> — the legacy survey
        /// entity, which the tenancy configuration already describes as a duplicate unused by
        /// the authorization path — and because that entity keys on an <c>int</c>, EF could
        /// not use <c>UserId</c> for it and invented a second column, <c>UserId1</c>, with a
        /// real foreign key from the permissions table to the survey table. The
        /// <c>UserAccount.UserRoles</c> collection likewise produced a third column,
        /// <c>UserAccountId</c>. Nothing ever wrote either of them, so both sat null on every
        /// row, they carried the only indexes on the user side of this table, and
        /// <c>UserAccount.UserRoles</c> was permanently empty because it joined on one of
        /// them. The navigation is gone and both columns are dropped.
        /// </para>
        /// </remarks>
        public Guid UserId { get; set; }

        /// <summary>
        /// Gets or sets the unique identifier of the role.
        /// </summary>
        public Guid RoleId { get; set; }

        /// <summary>
        /// Gets or sets the role assigned to the user.
        /// </summary>
        public Role Role { get; set; }

        /// <summary>
        /// Gets or sets the council membership this role was granted on the strength of, or
        /// <see langword="null"/> when the grant has nothing to do with a membership.
        /// </summary>
        /// <remarks>
        /// <para>
        /// Module 03 requirement 52: when a membership ends or is suspended, the permissions
        /// it carried have to go with it. That is only answerable if a grant records
        /// <i>why</i> it was made, and nothing did - a grant was a grant, so the only choices
        /// were to take everything away from the account or to leave a departed member with
        /// the access their seat had given them.
        /// </para>
        /// <para>
        /// Null is the ordinary case and deliberately so. An administrator's grants, made
        /// through the account's own screen, are the account's and survive every membership
        /// change. Requirement 31 - that membership must not confer administrative permissions
        /// by itself - stays true because nothing writes this column except an explicit grant
        /// made on a member's access screen.
        /// </para>
        /// <para>
        /// Mapped as a foreign key with no navigation property, for the reason
        /// <see cref="UserId"/> records: a navigation on this class is what produced the two
        /// invented columns Phase G had to drop.
        /// </para>
        /// </remarks>
        public Guid? TraditionalCouncilMemberId { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether this grant was withdrawn by a change in the
        /// membership rather than by somebody's decision.
        /// </summary>
        /// <remarks>
        /// <para>
        /// Requirement 52 has two halves, and the second is reinstatement: a suspension lifted
        /// should give back the access the suspension took, and nothing more. Without this
        /// flag the two kinds of revoked grant are indistinguishable, so reinstating a member
        /// would also restore the roles an administrator had deliberately taken away.
        /// </para>
        /// <para>
        /// True only on a revoked grant that carries a <see cref="TraditionalCouncilMemberId"/>,
        /// which <c>CK_UserRole_WithdrawnWithMembership</c> enforces in the database. Cleared
        /// the moment the grant is restored, or whenever somebody sets the member's roles by
        /// hand - at that point the grants are what they were told to be, not what a
        /// suspension left behind.
        /// </para>
        /// </remarks>
        public bool WithdrawnWithMembership { get; set; }

        #region IEntity

        /// <summary>
        /// Gets or sets the unique identifier.
        /// </summary>
        public Guid Id { get; set; } = Guid.NewGuid();

        /// <summary>
        /// Gets or sets the name.
        /// </summary>
        public string Name { get; set; }

        /// <summary>
        /// The username or identifier of the user who created the entity.
        /// </summary>
        public string CreatedBy { get; set; } = "System";

        /// <summary>
        /// The date and time when the entity record was created.
        /// </summary>
        public DateTime CreatedOn { get; set; } = DateTime.UtcNow;

        /// <summary>
        /// The username or identifier of the user who last modified the record.
        /// </summary>
        public string ModifiedBy { get; set; } = "System";

        /// <summary>
        /// The date and time when the record was last modified.
        /// </summary>

        public DateTime ModifiedOn { get; set; } = DateTime.UtcNow;

        /// <summary>
        /// Indicates whether the record is currently active.
        /// </summary>
        public bool IsActive { get; set; } = true;

        /// <summary>
        /// The version identifier for tracking changes or updates to the record.
        /// </summary>
        public string Version { get; set; } = "1.0.0";
        #endregion
    }
}
