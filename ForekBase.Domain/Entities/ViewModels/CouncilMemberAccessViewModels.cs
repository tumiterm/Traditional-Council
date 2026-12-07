// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Purpose:         Defines the view models for a council member's system access

#region Usings
using ForekBase.Domain.Entities.Enums;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
#endregion

namespace ForekBase.Domain.Entities.ViewModels
{
    /// <summary>
    /// What system access one council member has, and what may be done about it.
    /// </summary>
    /// <remarks>
    /// Module 03 requirements 29, 30, 31 and 32, and the reading half of 52. One view model for
    /// the whole panel rather than one per button, because the questions are asked together:
    /// does this member sign in, as whom, with what roles, and has their standing taken any of
    /// it away.
    /// </remarks>
    public class CouncilMemberAccessViewModel
    {
        /// <summary>Gets or sets the membership this access belongs to.</summary>
        public Guid TraditionalCouncilMemberId { get; set; }

        /// <summary>Gets or sets the member's resolved display name.</summary>
        public string MemberName { get; set; }

        /// <summary>Gets or sets the council's own reference for the membership.</summary>
        public string MembershipReference { get; set; }

        /// <summary>Gets or sets the council the membership is on.</summary>
        public Guid TraditionalCouncilId { get; set; }

        /// <summary>Gets or sets the council's name.</summary>
        public string CouncilName { get; set; }

        /// <summary>Gets or sets the member's standing on the council.</summary>
        public eAppointmentStatus MembershipStatus { get; set; }

        /// <summary>Gets or sets the standing in words, for the screen.</summary>
        public string MembershipStatusName { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the membership is one that may carry access
        /// at all.
        /// </summary>
        /// <remarks>
        /// Requirement 52. False for a membership that has ended and for a suspended one: in
        /// both cases the grants the seat earned are withdrawn, and the screen has to say so
        /// rather than show an empty list that looks like nobody ever granted anything.
        /// </remarks>
        public bool MembershipCarriesAccess { get; set; }

        /// <summary>Gets or sets the account the member signs in with, if any.</summary>
        public Guid? UserAccountId { get; set; }

        /// <summary>Gets or sets that account's username.</summary>
        public string Username { get; set; }

        /// <summary>Gets or sets whether the account itself is enabled.</summary>
        public bool AccountIsActive { get; set; }

        /// <summary>Gets or sets whether the account's email address has been verified.</summary>
        public bool AccountEmailVerified { get; set; }

        /// <summary>Gets or sets when the account last signed in.</summary>
        public DateTime? AccountLastLogin { get; set; }

        /// <summary>
        /// Gets or sets the council the account is confined to, which must be this membership's.
        /// </summary>
        public Guid? AccountCouncilId { get; set; }

        /// <summary>
        /// Gets or sets the email address to offer when creating an account.
        /// </summary>
        /// <remarks>
        /// Read from the member's contact details - the resident's when the membership points
        /// at one, the membership's own otherwise - so that nobody retypes an address the
        /// system already holds. Requirement 3's reasoning applied to the login.
        /// </remarks>
        public string SuggestedUsername { get; set; }

        /// <summary>Gets or sets every active role, with what this member holds.</summary>
        public IReadOnlyList<CouncilMemberRoleViewModel> Roles { get; set; }
            = new List<CouncilMemberRoleViewModel>();

        /// <summary>
        /// Gets or sets the accounts that could be linked to this membership.
        /// </summary>
        /// <remarks>
        /// Only accounts confined to this council and not already serving a current
        /// membership, which is the whole of what may be linked.
        /// </remarks>
        public IReadOnlyList<CouncilMemberAccountOptionViewModel> LinkableAccounts { get; set; }
            = new List<CouncilMemberAccountOptionViewModel>();

        /// <summary>
        /// Gets or sets how many of the seat's grants are withdrawn awaiting reinstatement.
        /// </summary>
        public int WithdrawnRoleCount { get; set; }
    }

    /// <summary>One role, and how this member holds it.</summary>
    public class CouncilMemberRoleViewModel
    {
        /// <summary>Gets or sets the role.</summary>
        public Guid RoleId { get; set; }

        /// <summary>Gets or sets the role's name.</summary>
        public string RoleName { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the membership currently carries this role.
        /// </summary>
        public bool GrantedThroughMembership { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the account holds this role in its own
        /// right, independently of the membership.
        /// </summary>
        /// <remarks>
        /// Requirement 31's other side. A role held outright is shown and cannot be granted
        /// through the membership as well - the person already has the access, and recording
        /// it twice would make a membership ending look as though it had taken away something
        /// that was never the seat's.
        /// </remarks>
        public bool HeldOnAccount { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether this role was withdrawn by the member's
        /// standing and will come back if the membership is reinstated.
        /// </summary>
        public bool WithdrawnWithMembership { get; set; }
    }

    /// <summary>An account that may be linked to a membership.</summary>
    public class CouncilMemberAccountOptionViewModel
    {
        /// <summary>Gets or sets the account.</summary>
        public Guid Id { get; set; }

        /// <summary>Gets or sets the username.</summary>
        public string Username { get; set; }

        /// <summary>Gets or sets the account holder's name.</summary>
        public string FullName { get; set; }
    }

    /// <summary>What was posted to create an account for a member.</summary>
    public class CouncilMemberAccountRequest
    {
        /// <summary>Gets or sets the membership the account is for.</summary>
        [Required]
        public Guid TraditionalCouncilMemberId { get; set; }

        /// <summary>Gets or sets the email address that will be the login.</summary>
        [Required]
        [DataType(DataType.EmailAddress)]
        public string Username { get; set; }

        /// <summary>Gets or sets the password the member will sign in with first.</summary>
        /// <remarks>
        /// Set by whoever creates the account, because this system has no way to send the
        /// member a link: <c>RequestPasswordResetAsync</c> stores a reset code and the
        /// dispatch of it is still a TODO. An account created with a password nobody can
        /// deliver is an account nobody can use, so the honest flow is that the clerk sets one
        /// and the member changes it. It is never logged and never written to the seed.
        /// </remarks>
        [Required]
        [DataType(DataType.Password)]
        public string Password { get; set; }
    }
}
