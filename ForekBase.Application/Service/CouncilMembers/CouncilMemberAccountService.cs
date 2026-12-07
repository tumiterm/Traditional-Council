// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Purpose:         Defines the Council Member Account Service

#region Usings
using ForekBase.Application.Common.Interfaces;
using ForekBase.Application.Common.Utility;
using ForekBase.Application.Service.Authentication;
using ForekBase.Application.Service.Permissions;
using ForekBase.Domain.Entities;
using ForekBase.Domain.Entities.Authentication;
using ForekBase.Domain.Entities.Common;
using ForekBase.Domain.Entities.Enums;
using ForekBase.Domain.Entities.Permissions;
using ForekBase.Domain.Entities.ViewModels;
using ForekBase.Domain.Entities.ViewModels.Authentication;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
#endregion

namespace ForekBase.Application.Service.CouncilMembers
{
    /// <summary>
    /// Joins a council membership to a system user account, and decides what it may do.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Module 03 Phase G: requirements 29, 30, 32's permissions half, and requirement 31 kept
    /// true on purpose. Both ends of this existed before - memberships in
    /// <c>MasterData.CouncilMembers</c>, logins in <c>Authentication.UserAccount</c> - and
    /// nothing joined them, so the system could not say whether a member had access, and a role
    /// could not be granted <i>to a member</i> because there was no account to grant it on.
    /// </para>
    /// <para>
    /// <b>Nothing here grants anything by itself.</b> Requirement 31 forbids membership
    /// conferring administrative permissions, and it is satisfied not by a rule that strips
    /// them afterwards but by creating and linking being acts that grant nothing: a brand new
    /// account for a member holds no roles, and somebody has to say which roles the seat
    /// carries.
    /// </para>
    /// <para>
    /// The account must be confined to the membership's council - Phase H's
    /// <c>UserAccount.TraditionalCouncilId</c> - and this service <b>refuses</b> an unconfined
    /// account rather than confining one. Confining an account decides what a person can see
    /// and write; it belongs to the screen that does it, with its own audit line, not as a side
    /// effect of linking somebody to a seat. An administrator's unconfined account linked to a
    /// membership would otherwise be silently locked out of every other council.
    /// </para>
    /// </remarks>
    public class CouncilMemberAccountService : ICouncilMemberAccountService
    {
        #region Fields

        /// <summary>Audit actor used when no user is attached to the request.</summary>
        private const string SystemActor = "System";

        private readonly IUnitOfWork _context;
        private readonly ILogger<CouncilMemberAccountService> _logger;
        private readonly ICurrentUserContext _currentUser;
        private readonly IUserRoleService _userRoles;
        private readonly IUserAccountService _accounts;
        private readonly ITenantContext _tenantContext;

        #endregion

        /// <summary>
        /// Initializes a new instance of the <see cref="CouncilMemberAccountService"/> class.
        /// </summary>
        /// <param name="context">The unit of work for data access and persistence.</param>
        /// <param name="logger">The logger instance.</param>
        /// <param name="currentUser">Supplies the acting user for the audit columns.</param>
        /// <param name="userRoles">Owns the grant table; this service does not touch it directly.</param>
        /// <param name="accounts">Owns account creation, including the uniqueness and password rules.</param>
        /// <param name="tenantContext">Supplies the tenant a new account is created under.</param>
        public CouncilMemberAccountService(
            IUnitOfWork context,
            ILogger<CouncilMemberAccountService> logger,
            ICurrentUserContext currentUser,
            IUserRoleService userRoles,
            IUserAccountService accounts,
            ITenantContext tenantContext)
        {
            _context = context ?? throw new ArgumentNullException(nameof(context));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
            _currentUser = currentUser ?? throw new ArgumentNullException(nameof(currentUser));
            _userRoles = userRoles ?? throw new ArgumentNullException(nameof(userRoles));
            _accounts = accounts ?? throw new ArgumentNullException(nameof(accounts));
            _tenantContext = tenantContext ?? throw new ArgumentNullException(nameof(tenantContext));
        }

        #region Reading

        /// <inheritdoc />
        public async Task<CouncilMemberAccessViewModel> GetAccessAsync(
            Guid traditionalCouncilMemberId, CancellationToken cancellationToken = default)
        {
            if (traditionalCouncilMemberId == Guid.Empty)
            {
                return null;
            }

            var member = await LoadMemberAsync(
                traditionalCouncilMemberId, asNoTracking: true, cancellationToken);

            if (member == null)
            {
                return null;
            }

            var council = await _context.TraditionalCouncil.GetEntityAsync<Domain.Entities.TraditionalCouncil>(
                c => c.Id == member.TraditionalCouncilId, cancellationToken: cancellationToken);

            var model = new CouncilMemberAccessViewModel
            {
                TraditionalCouncilMemberId = member.Id,
                MemberName = member.Name,
                MembershipReference = member.MembershipReference,
                TraditionalCouncilId = member.TraditionalCouncilId,
                CouncilName = council?.Name,
                MembershipStatus = member.MembershipStatus,
                MembershipStatusName = member.MembershipStatus.GetDisplayName(),
                MembershipCarriesAccess = CarriesAccess(member),
                UserAccountId = member.UserAccountId,
                SuggestedUsername = SuggestUsername(member),
            };

            if (member.UserAccountId is Guid accountId)
            {
                var account = await _context.UserAccount.GetEntityAsync<UserAccount>(
                    u => u.Id == accountId, cancellationToken: cancellationToken);

                model.Username = account?.Username;
                model.AccountIsActive = account?.IsActive == true;
                model.AccountEmailVerified = account?.IsEmailVerified == true;
                model.AccountLastLogin = account?.LastLoginDate;
                model.AccountCouncilId = account?.TraditionalCouncilId;
            }

            var roles = await _userRoles.GetAllActiveRolesAsync();
            var grants = await _userRoles.GetMembershipGrantsAsync(member.Id);

            // Every grant on the account, so that a role the person holds in their own right
            // can be shown as held and kept out of the membership's reach.
            var accountGrants = member.UserAccountId is Guid id
                ? await _userRoles.GetUserRolesAsync(id)
                : (IReadOnlyList<Role>)Array.Empty<Role>();

            var heldOutright = accountGrants
                .Where(r => r != null)
                .Select(r => r.Id)
                .Except(grants.Where(g => g.IsActive).Select(g => g.RoleId))
                .ToHashSet();

            var live = grants.Where(g => g.IsActive).Select(g => g.RoleId).ToHashSet();

            var withdrawn = grants
                .Where(g => !g.IsActive && g.WithdrawnWithMembership)
                .Select(g => g.RoleId)
                .ToHashSet();

            model.Roles = roles
                .Select(r => new CouncilMemberRoleViewModel
                {
                    RoleId = r.Id,
                    RoleName = r.Name,
                    GrantedThroughMembership = live.Contains(r.Id),
                    HeldOnAccount = heldOutright.Contains(r.Id),
                    WithdrawnWithMembership = withdrawn.Contains(r.Id),
                })
                .ToList();

            model.WithdrawnRoleCount = withdrawn.Count;

            if (member.UserAccountId == null)
            {
                model.LinkableAccounts = await LinkableAccountsAsync(
                    member.TraditionalCouncilId, cancellationToken);
            }

            return model;
        }

        #endregion

        #region Requirement 29 - an account for a member

        /// <inheritdoc />
        public async Task<ValidationResponse> CreateAccountAsync(
            CouncilMemberAccountRequest request, CancellationToken cancellationToken = default)
        {
            if (request == null || request.TraditionalCouncilMemberId == Guid.Empty)
            {
                return new ValidationResponse("A council member must be identified.");
            }

            if (string.IsNullOrWhiteSpace(request.Username))
            {
                return new ValidationResponse("An email address is required; it will be the login.");
            }

            try
            {
                var member = await LoadMemberAsync(
                    request.TraditionalCouncilMemberId, asNoTracking: false, cancellationToken);

                if (member == null)
                {
                    return new ValidationResponse("Council member not found.");
                }

                var refusal = RefuseIfCannotHoldAccess(member);

                if (refusal != null)
                {
                    return refusal;
                }

                if (member.UserAccountId != null)
                {
                    return new ValidationResponse(
                        $"{member.Name} already has a system account. Unlink it before creating another.");
                }

                // The whole of account creation - the cross-tenant username uniqueness, the
                // email format, the password strength, the licensed-seat check - belongs to the
                // account service and stays there. This adds the one thing it cannot know: the
                // council the account is confined to.
                var created = await _accounts.RegisterAsync(
                    new UserAccountViewModel
                    {
                        Username = request.Username,
                        Password = request.Password,
                        Name = FirstNameFor(member),
                        LastName = LastNameFor(member),
                        Role = eRole.Basic,
                        TenantId = _tenantContext.CurrentTenantId ?? Guid.Empty,
                        TraditionalCouncilId = member.TraditionalCouncilId,
                    },
                    cancellationToken);

                if (created.IsError)
                {
                    return created;
                }

                var username = request.Username.Trim().ToLowerInvariant();

                var account = await _context.UserAccount.GetEntityAsync<UserAccount>(
                    u => u.Username == username, cancellationToken: cancellationToken);

                if (account == null)
                {
                    // Registration reported success and the account is not there to link. Said
                    // plainly rather than swallowed: the account may exist, so creating it a
                    // second time would fail on the username, and somebody has to look.
                    _logger.LogError(
                        "Created an account for {Username} but could not read it back to link to membership {MemberId}.",
                        username, member.Id);

                    return new ValidationResponse(
                        "The account was created but could not be linked to the membership. "
                        + "Link it to the member from this screen.");
                }

                var actor = GetActor();

                member.UserAccountId = account.Id;
                member.ModifiedBy = actor;
                member.ModifiedOn = DateTime.UtcNow;

                await _context.CouncilMembers.UpdateEntityAsync(
                    member, cancellationToken: cancellationToken);

                var saved = await _context.SaveChangesAsync(cancellationToken);

                if (saved.IsError)
                {
                    return new ValidationResponse(
                        "The account was created but could not be linked to the membership.");
                }

                // Never the password, nor its length. The username is the login and is already
                // on every screen.
                _logger.LogInformation(
                    "Account {Username} created for council member {MemberId} by {Actor}, with no roles.",
                    username, member.Id, actor);

                return new ValidationResponse
                {
                    Message =
                        $"{member.Name} can now sign in as {username}. "
                        + "No roles have been granted - membership on its own carries no permissions. "
                        + "Grant what the seat needs below, and have them change the password.",
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Failed to create an account for council member {MemberId}.",
                    request.TraditionalCouncilMemberId);

                return new ValidationResponse(
                    "An unexpected error occurred while creating the member's account.");
            }
        }

        /// <inheritdoc />
        public async Task<ValidationResponse> LinkAccountAsync(
            Guid traditionalCouncilMemberId, Guid userAccountId,
            CancellationToken cancellationToken = default)
        {
            if (traditionalCouncilMemberId == Guid.Empty)
            {
                return new ValidationResponse("A council member must be identified.");
            }

            if (userAccountId == Guid.Empty)
            {
                return new ValidationResponse("An account must be selected.");
            }

            try
            {
                var member = await LoadMemberAsync(
                    traditionalCouncilMemberId, asNoTracking: false, cancellationToken);

                if (member == null)
                {
                    return new ValidationResponse("Council member not found.");
                }

                var refusal = RefuseIfCannotHoldAccess(member);

                if (refusal != null)
                {
                    return refusal;
                }

                if (member.UserAccountId == userAccountId)
                {
                    return new ValidationResponse($"{member.Name} already signs in with that account.");
                }

                if (member.UserAccountId != null)
                {
                    return new ValidationResponse(
                        $"{member.Name} already has a system account. Unlink it before linking another.");
                }

                var account = await _context.UserAccount.GetEntityAsync<UserAccount>(
                    u => u.Id == userAccountId, cancellationToken: cancellationToken);

                if (account == null)
                {
                    return new ValidationResponse("The account was not found.");
                }

                // Phase H's confinement, read rather than written. An unconfined account is an
                // administrator's; confining it here would take away their reach over every
                // other council as a side effect of this screen.
                if (account.TraditionalCouncilId == null)
                {
                    return new ValidationResponse(
                        $"{account.Username} is not confined to a traditional council. "
                        + "Confine it to this council on the account's own screen first.");
                }

                if (account.TraditionalCouncilId != member.TraditionalCouncilId)
                {
                    return new ValidationResponse(
                        $"{account.Username} belongs to another traditional council and cannot be "
                        + "linked to a membership on this one.");
                }

                // The filtered unique index says this too. The message is here because the
                // database's version of it is a constraint violation, and whoever is looking at
                // the screen needs to know which member already has the account.
                var serving = await _context.CouncilMembers.GetEntityAsync<TraditionalCouncilMembers>(
                    m => m.UserAccountId == userAccountId && m.IsActive && m.Id != member.Id,
                    cancellationToken: cancellationToken);

                if (serving != null)
                {
                    return new ValidationResponse(
                        $"{account.Username} is already the system account of {serving.Name}.");
                }

                var actor = GetActor();

                member.UserAccountId = account.Id;
                member.ModifiedBy = actor;
                member.ModifiedOn = DateTime.UtcNow;

                await _context.CouncilMembers.UpdateEntityAsync(
                    member, cancellationToken: cancellationToken);

                var saved = await _context.SaveChangesAsync(cancellationToken);

                if (saved.IsError)
                {
                    return new ValidationResponse("Failed to link the account to the membership.");
                }

                _logger.LogInformation(
                    "Account {AccountId} linked to council member {MemberId} by {Actor}, with no roles granted.",
                    account.Id, member.Id, actor);

                return new ValidationResponse
                {
                    Message =
                        $"{member.Name} now signs in as {account.Username}. Linking grants no "
                        + "permissions; grant what the seat needs below.",
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex, "Failed to link an account to council member {MemberId}.",
                    traditionalCouncilMemberId);

                return new ValidationResponse(
                    "An unexpected error occurred while linking the member's account.");
            }
        }

        /// <inheritdoc />
        public async Task<ValidationResponse> UnlinkAccountAsync(
            Guid traditionalCouncilMemberId, CancellationToken cancellationToken = default)
        {
            if (traditionalCouncilMemberId == Guid.Empty)
            {
                return new ValidationResponse("A council member must be identified.");
            }

            try
            {
                var member = await LoadMemberAsync(
                    traditionalCouncilMemberId, asNoTracking: false, cancellationToken);

                if (member == null)
                {
                    return new ValidationResponse("Council member not found.");
                }

                if (member.UserAccountId is not Guid accountId)
                {
                    return new ValidationResponse($"{member.Name} has no system account.");
                }

                var actor = GetActor();

                // Order matters. The grants go first, while the membership still says which
                // account holds them: unlinking first would leave the seat's grants on an
                // account nothing points at any more, which is precisely the state requirement
                // 52 exists to prevent.
                var cleared = await _userRoles.SetMembershipGrantsAsync(
                    accountId, member.Id, Array.Empty<Guid>(), actor);

                if (cleared.IsError)
                {
                    return new ValidationResponse(
                        "Could not withdraw the permissions the membership carried, so the "
                        + "account has been left linked.");
                }

                member.UserAccountId = null;
                member.ModifiedBy = actor;
                member.ModifiedOn = DateTime.UtcNow;

                await _context.CouncilMembers.UpdateEntityAsync(
                    member, cancellationToken: cancellationToken);

                var saved = await _context.SaveChangesAsync(cancellationToken);

                if (saved.IsError)
                {
                    return new ValidationResponse("Failed to unlink the account.");
                }

                _logger.LogInformation(
                    "Account {AccountId} unlinked from council member {MemberId} by {Actor}.",
                    accountId, member.Id, actor);

                return new ValidationResponse
                {
                    Message =
                        $"{member.Name} no longer signs in through this membership. The account "
                        + "itself still exists and keeps any roles granted to it in its own right.",
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex, "Failed to unlink the account of council member {MemberId}.",
                    traditionalCouncilMemberId);

                return new ValidationResponse(
                    "An unexpected error occurred while unlinking the member's account.");
            }
        }

        #endregion

        #region Requirements 30 and 32 - what the seat may do

        /// <inheritdoc />
        public async Task<ValidationResponse> SetRolesAsync(
            Guid traditionalCouncilMemberId, IEnumerable<Guid> roleIds,
            CancellationToken cancellationToken = default)
        {
            if (traditionalCouncilMemberId == Guid.Empty)
            {
                return new ValidationResponse("A council member must be identified.");
            }

            try
            {
                var member = await LoadMemberAsync(
                    traditionalCouncilMemberId, asNoTracking: true, cancellationToken);

                if (member == null)
                {
                    return new ValidationResponse("Council member not found.");
                }

                if (member.UserAccountId is not Guid accountId)
                {
                    return new ValidationResponse(
                        $"{member.Name} has no system account, so there is nothing to grant "
                        + "permissions on. Create or link an account first.");
                }

                // Requirement 52, from the other direction. A suspended or departed member's
                // grants have just been withdrawn; granting them here would be the way round
                // it, and the screen would be contradicting itself one panel later.
                var refusal = RefuseIfCannotHoldAccess(member);

                if (refusal != null)
                {
                    return refusal;
                }

                var result = await _userRoles.SetMembershipGrantsAsync(
                    accountId, member.Id, roleIds, GetActor());

                if (result.IsError)
                {
                    return result;
                }

                if (string.IsNullOrWhiteSpace(result.Message))
                {
                    result.Message = $"{member.Name}'s permissions have been updated.";
                }

                return result;
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex, "Failed to set the roles of council member {MemberId}.",
                    traditionalCouncilMemberId);

                return new ValidationResponse(
                    "An unexpected error occurred while changing the member's permissions.");
            }
        }

        #endregion

        #region Helpers

        /// <summary>Loads a membership, council scoping and tenancy applying as usual.</summary>
        /// <param name="id">The membership.</param>
        /// <param name="asNoTracking">Whether the entity is read-only.</param>
        /// <param name="cancellationToken">A token to observe while waiting.</param>
        /// <returns>The membership, or null.</returns>
        private Task<TraditionalCouncilMembers> LoadMemberAsync(
            Guid id, bool asNoTracking, CancellationToken cancellationToken)
            => _context.CouncilMembers.GetEntityAsync<TraditionalCouncilMembers>(
                m => m.Id == id,
                includes: "CommunityMember,CommunityMember.ContactDetails,ContactDetails",
                asNoTracking: asNoTracking,
                cancellationToken: cancellationToken);

        /// <summary>
        /// Says whether the membership is one that may carry system access at all.
        /// </summary>
        /// <param name="member">The membership.</param>
        /// <returns>True for a current, unsuspended membership.</returns>
        /// <remarks>
        /// Requirement 52 names two cases, and they are not the same thing. A membership that
        /// has ended is over - <c>IsActive</c> is false and the record is history. A suspended
        /// one is current and keeps its seat (requirement 48 reinstates it into that seat), but
        /// the person is not to be acting on the council's behalf while it lasts, which is what
        /// permissions are for.
        /// </remarks>
        private static bool CarriesAccess(TraditionalCouncilMembers member)
            => member.IsActive && member.MembershipStatus != eAppointmentStatus.Suspended;

        /// <summary>Refuses access work on a membership that cannot carry access.</summary>
        /// <param name="member">The membership.</param>
        /// <returns>The refusal, or null when the membership may carry access.</returns>
        private static ValidationResponse RefuseIfCannotHoldAccess(TraditionalCouncilMembers member)
        {
            if (CarriesAccess(member))
            {
                return null;
            }

            return new ValidationResponse(
                member.MembershipStatus == eAppointmentStatus.Suspended
                    ? $"{member.Name} is suspended. A suspended member holds no system "
                      + "permissions; reinstate the membership to give them back."
                    : $"{member.Name}'s membership ended "
                      + $"({member.MembershipStatus.GetDisplayName().ToLowerInvariant()}), so it "
                      + "carries no system access. Record a new appointment instead.");
        }

        /// <summary>Finds the accounts that could be linked to a membership on this council.</summary>
        /// <param name="councilId">The council.</param>
        /// <param name="cancellationToken">A token to observe while waiting.</param>
        /// <returns>The accounts, by username.</returns>
        private async Task<IReadOnlyList<CouncilMemberAccountOptionViewModel>> LinkableAccountsAsync(
            Guid councilId, CancellationToken cancellationToken)
        {
            var accounts = await _context.UserAccount.GetAllAsync<UserAccount>(
                filter: u => u.TraditionalCouncilId == councilId && u.IsActive,
                cancellationToken: cancellationToken);

            if (accounts == null || accounts.Count == 0)
            {
                return Array.Empty<CouncilMemberAccountOptionViewModel>();
            }

            var ids = accounts.Select(a => a.Id).ToList();

            var taken = (await _context.CouncilMembers.GetAllAsync<TraditionalCouncilMembers>(
                filter: m => m.UserAccountId != null
                    && m.IsActive
                    && ids.Contains(m.UserAccountId.Value),
                cancellationToken: cancellationToken))
                .Select(m => m.UserAccountId.Value)
                .ToHashSet();

            return accounts
                .Where(a => !taken.Contains(a.Id))
                .OrderBy(a => a.Username)
                .Select(a => new CouncilMemberAccountOptionViewModel
                {
                    Id = a.Id,
                    Username = a.Username,
                    FullName = $"{a.Name} {a.LastName}".Trim(),
                })
                .ToList();
        }

        /// <summary>Offers the email address the system already holds for this member.</summary>
        /// <param name="member">The membership.</param>
        /// <returns>The address, or null when none is recorded.</returns>
        private static string SuggestUsername(TraditionalCouncilMembers member)
        {
            var email = member.CommunityMember?.ContactDetails?.Email ?? member.ContactDetails?.Email;

            return string.IsNullOrWhiteSpace(email) ? null : email.Trim().ToLowerInvariant();
        }

        /// <summary>
        /// Gets the given name for a new account, from wherever the membership's name comes from.
        /// </summary>
        /// <param name="member">The membership.</param>
        /// <returns>The given name.</returns>
        /// <remarks>
        /// The account's own name columns are a copy, and there is no avoiding that - they are
        /// what the sign-in greeting and the user list read, and they exist whether a member is
        /// behind the account or not. Taken from the same source the membership's resolved name
        /// is taken from, rather than typed again.
        /// </remarks>
        private static string FirstNameFor(TraditionalCouncilMembers member)
            => member.CommunityMember?.FullName ?? member.FullName ?? member.Name;

        /// <summary>Gets the surname for a new account.</summary>
        /// <param name="member">The membership.</param>
        /// <returns>The surname.</returns>
        private static string LastNameFor(TraditionalCouncilMembers member)
            => member.CommunityMember?.LastName ?? member.LastName ?? member.Name;

        /// <summary>Gets the acting user for the audit columns.</summary>
        /// <returns>The user's name, or "System".</returns>
        private string GetActor()
        {
            var name = _currentUser.Principal?.Identity?.Name;

            return string.IsNullOrWhiteSpace(name) ? SystemActor : name;
        }

        #endregion
    }
}
