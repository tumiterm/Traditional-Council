// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Purpose:         Defines the ICouncilMemberAccountService interface

#region Usings
using ForekBase.Domain.Entities.Common;
using ForekBase.Domain.Entities.ViewModels;
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
#endregion

namespace ForekBase.Application.Service.CouncilMembers
{
    /// <summary>
    /// Gives a council member system access, and decides what that access is.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Module 03 requirements 29, 30, 31 and 32's permissions half. A service of its own rather
    /// than more methods on <see cref="ITraditionalCouncilMembersService"/>, which is already
    /// the largest service in the system and answers a different question: that one maintains
    /// the council's account of who serves, this one joins a membership to a login and decides
    /// what the login may do.
    /// </para>
    /// <para>
    /// It owns no permission mechanics. The grants themselves are
    /// <see cref="Permissions.IUserRoleService"/>'s, which is the service that owns that table;
    /// this one establishes that the membership, the account and the council agree, and then
    /// asks for the grants to be set.
    /// </para>
    /// </remarks>
    public interface ICouncilMemberAccountService
    {
        /// <summary>
        /// Gets one member's system access, and what may be done about it.
        /// </summary>
        /// <param name="traditionalCouncilMemberId">The membership.</param>
        /// <param name="cancellationToken">A token to observe while waiting.</param>
        /// <returns>The access panel, or <see langword="null"/> if there is no such membership.</returns>
        Task<CouncilMemberAccessViewModel> GetAccessAsync(
            Guid traditionalCouncilMemberId, CancellationToken cancellationToken = default);

        /// <summary>
        /// Creates a system user account for a member who has none.
        /// </summary>
        /// <param name="request">The membership, the login and the first password.</param>
        /// <param name="cancellationToken">A token to observe while waiting.</param>
        /// <returns>Validation response indicating success or failure.</returns>
        /// <remarks>
        /// Requirement 29, and requirement 31 with it: the account is created confined to the
        /// membership's council and holding <b>no roles at all</b>. Membership confers nothing.
        /// </remarks>
        Task<ValidationResponse> CreateAccountAsync(
            CouncilMemberAccountRequest request, CancellationToken cancellationToken = default);

        /// <summary>
        /// Links an existing account to a member who has none.
        /// </summary>
        /// <param name="traditionalCouncilMemberId">The membership.</param>
        /// <param name="userAccountId">The account.</param>
        /// <param name="cancellationToken">A token to observe while waiting.</param>
        /// <returns>Validation response indicating success or failure.</returns>
        /// <remarks>
        /// The account must already be confined to this membership's council and must not be
        /// serving another current membership. Linking grants nothing.
        /// </remarks>
        Task<ValidationResponse> LinkAccountAsync(
            Guid traditionalCouncilMemberId, Guid userAccountId,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Separates a member from the account they were signing in with.
        /// </summary>
        /// <param name="traditionalCouncilMemberId">The membership.</param>
        /// <param name="cancellationToken">A token to observe while waiting.</param>
        /// <returns>Validation response indicating success or failure.</returns>
        /// <remarks>
        /// The grants the membership earned go with it - the account is no longer that seat's,
        /// so the access the seat carried is not its either. The account itself is left alone:
        /// it is a person's login, not a thing this screen may disable.
        /// </remarks>
        Task<ValidationResponse> UnlinkAccountAsync(
            Guid traditionalCouncilMemberId, CancellationToken cancellationToken = default);

        /// <summary>
        /// Makes the roles the member holds through their membership exactly the ones named.
        /// </summary>
        /// <param name="traditionalCouncilMemberId">The membership.</param>
        /// <param name="roleIds">The roles; empty takes all of the seat's access away.</param>
        /// <param name="cancellationToken">A token to observe while waiting.</param>
        /// <returns>Validation response indicating success or failure.</returns>
        /// <remarks>
        /// Requirements 30 and 32. Refused for a membership that has ended or is suspended,
        /// because requirement 52 has just taken those grants away and granting them back here
        /// would be a way around it.
        /// </remarks>
        Task<ValidationResponse> SetRolesAsync(
            Guid traditionalCouncilMemberId, IEnumerable<Guid> roleIds,
            CancellationToken cancellationToken = default);
    }
}
