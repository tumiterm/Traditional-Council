// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Purpose:         A council member's system account, what it may do, and what the seat loses

#region Usings
using ForekBase.Domain.Entities;
using ForekBase.Domain.Entities.Enums;
using ForekBase.Domain.Entities.Permissions;
using ForekBase.Domain.Entities.ViewModels;
using ForekBase.Tests.Infrastructure;

using Microsoft.EntityFrameworkCore;

using System;
using System.Linq;
using System.Threading.Tasks;

using Xunit;
#endregion

namespace ForekBase.Tests.CouncilMembers
{
    /// <summary>
    /// Covers Module 03 Phase G: requirements 29, 30, 31, 32's permissions half and 52.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Memberships and logins both existed and nothing joined them, so the system could not
    /// say whether a member had access, a role could not be granted to a member, and a
    /// membership ending could not take away the access the seat had carried - because no
    /// grant recorded that it had come from a seat at all.
    /// </para>
    /// <para>
    /// Requirement 31 is asserted rather than assumed throughout: creating an account for a
    /// member grants nothing, linking one grants nothing, and no position or standing confers
    /// a role by itself.
    /// </para>
    /// </remarks>
    public class CouncilMemberAccessTests
    {
        private const string Actor = "clerk@council.test";
        private const string ThabosId = "7505065800089";
        private const string PalesasId = "8001015009087";
        private const string GoodPassword = "Hl@bathi-2026-xY";

        private static readonly Guid CouncilId = Guid.Parse("11111111-1111-1111-1111-111111111111");
        private static readonly Guid OtherCouncilId = Guid.Parse("22222222-2222-2222-2222-222222222222");
        private static readonly Guid VillageId = Guid.Parse("33333333-3333-3333-3333-333333333333");

        private static readonly Guid AccountId = Guid.Parse("88888888-8888-8888-8888-8888888800a1");
        private static readonly Guid OtherAccountId = Guid.Parse("88888888-8888-8888-8888-8888888800a2");

        #region Requirement 29 - an account for a member

        /// <summary>
        /// The whole of requirement 29, and requirement 31 in the same breath: the account
        /// exists, the member signs in with it, and it can do nothing at all until somebody
        /// says what it may do.
        /// </summary>
        [Fact]
        public async Task A_member_is_given_an_account_that_holds_no_roles()
        {
            using var harness = AHarness();
            var member = await AMemberAsync(harness);
            GivenARole(harness, "Clerk");

            var response = await harness.MemberAccess.CreateAccountAsync(
                new CouncilMemberAccountRequest
                {
                    TraditionalCouncilMemberId = member,
                    Username = "thabo@bakoena.test",
                    Password = GoodPassword,
                });

            Assert.False(response.IsError, response.Message);

            var stored = harness.Context.CouncilMembers.IgnoreQueryFilters().AsNoTracking()
                .Single(m => m.Id == member);

            Assert.NotNull(stored.UserAccountId);

            var account = harness.Context.UserAccount.IgnoreQueryFilters().AsNoTracking()
                .Single(a => a.Id == stored.UserAccountId);

            Assert.Equal("thabo@bakoena.test", account.Username);

            // Requirement 31. Not one grant, of any kind.
            Assert.Empty(harness.Context.UserRole.IgnoreQueryFilters().AsNoTracking()
                .Where(g => g.UserId == account.Id));
        }

        /// <summary>
        /// Phase H's confinement, applied where the account is made. Registration dropped the
        /// council on the floor, so every account was created able to read every council and
        /// had to be confined afterwards through a different screen.
        /// </summary>
        [Fact]
        public async Task A_created_account_is_confined_to_the_members_own_council()
        {
            using var harness = AHarness();
            var member = await AMemberAsync(harness);

            var response = await harness.MemberAccess.CreateAccountAsync(
                new CouncilMemberAccountRequest
                {
                    TraditionalCouncilMemberId = member,
                    Username = "thabo@bakoena.test",
                    Password = GoodPassword,
                });

            Assert.False(response.IsError, response.Message);

            var account = harness.Context.UserAccount.IgnoreQueryFilters().AsNoTracking()
                .Single(a => a.Username == "thabo@bakoena.test");

            Assert.Equal(CouncilId, account.TraditionalCouncilId);
        }

        /// <summary>One membership, one login. A second would leave the first unexplained.</summary>
        [Fact]
        public async Task A_member_who_already_has_an_account_is_not_given_another()
        {
            using var harness = AHarness();
            var member = await AMemberAsync(harness);
            await ALinkedAccountAsync(harness, member);

            var response = await harness.MemberAccess.CreateAccountAsync(
                new CouncilMemberAccountRequest
                {
                    TraditionalCouncilMemberId = member,
                    Username = "thabo.again@bakoena.test",
                    Password = GoodPassword,
                });

            Assert.True(response.IsError);
            Assert.Contains("already has a system account", response.ErrorDescription);

            Assert.Empty(harness.Context.UserAccount.IgnoreQueryFilters().AsNoTracking()
                .Where(a => a.Username == "thabo.again@bakoena.test"));
        }

        /// <summary>
        /// The Phase H guarantee read rather than written. An account belonging to Batlokoa
        /// has no business serving a Bakoena seat, and linking it would be a cross-council
        /// hole opened from a screen that looks like it is only recording a login.
        /// </summary>
        [Fact]
        public async Task An_account_of_another_council_cannot_be_linked()
        {
            using var harness = AHarness();
            var member = await AMemberAsync(harness);
            harness.GivenAnAccount(OtherAccountId, "clerk@batlokoa.test", OtherCouncilId);

            var response = await harness.MemberAccess.LinkAccountAsync(member, OtherAccountId);

            Assert.True(response.IsError);
            Assert.Contains("another traditional council", response.ErrorDescription);

            Assert.Null(harness.Context.CouncilMembers.IgnoreQueryFilters().AsNoTracking()
                .Single(m => m.Id == member).UserAccountId);
        }

        /// <summary>
        /// An unconfined account is an administrator's. Confining it as a side effect of
        /// linking somebody to a seat would silently take away their reach over every other
        /// council, so the refusal says where that decision belongs instead.
        /// </summary>
        [Fact]
        public async Task An_unconfined_account_cannot_be_linked()
        {
            using var harness = AHarness();
            var member = await AMemberAsync(harness);
            harness.GivenAnAccount(OtherAccountId, "admin@forek.test");

            var response = await harness.MemberAccess.LinkAccountAsync(member, OtherAccountId);

            Assert.True(response.IsError);
            Assert.Contains("not confined to a traditional council", response.ErrorDescription);

            // Refused, and the account is left exactly as it was - not quietly confined.
            Assert.Null(harness.Context.UserAccount.IgnoreQueryFilters().AsNoTracking()
                .Single(a => a.Id == OtherAccountId).TraditionalCouncilId);
        }

        /// <summary>
        /// One login, one current seat. Two members sharing an account means neither of them
        /// can be held to what the account did.
        /// </summary>
        [Fact]
        public async Task An_account_already_serving_a_member_cannot_be_linked_to_another()
        {
            using var harness = AHarness();
            var thabo = await AMemberAsync(harness);
            var palesa = await AMemberAsync(harness, PalesasId, "Palesa");

            await ALinkedAccountAsync(harness, thabo);

            var response = await harness.MemberAccess.LinkAccountAsync(palesa, AccountId);

            Assert.True(response.IsError);
            Assert.Contains("already the system account of", response.ErrorDescription);
        }

        /// <summary>
        /// The service's refusal above is a message; this is the guarantee. A filtered unique
        /// index means it holds against any code path, including one written later that forgets
        /// to ask.
        /// </summary>
        [Fact]
        public async Task The_database_refuses_one_account_serving_two_current_memberships()
        {
            using var harness = AHarness();
            var thabo = await AMemberAsync(harness);
            var palesa = await AMemberAsync(harness, PalesasId, "Palesa");

            await ALinkedAccountAsync(harness, thabo);

            var second = harness.Context.CouncilMembers.IgnoreQueryFilters()
                .Single(m => m.Id == palesa);

            second.UserAccountId = AccountId;

            var error = await Assert.ThrowsAsync<DbUpdateException>(
                () => harness.Context.SaveChangesAsync());

            Assert.Contains("IX_CouncilMembers_UserAccount_Active", error.InnerException?.Message);
        }

        /// <summary>
        /// Requirement 52 from the front. A membership that has ended carries no access, so it
        /// cannot be given any either - otherwise the way around the withdrawal would be to
        /// create the account afterwards.
        /// </summary>
        [Fact]
        public async Task A_departed_member_cannot_be_given_an_account()
        {
            using var harness = AHarness();
            var member = await AMemberAsync(harness);

            await EndMembershipAsync(harness, member, eAppointmentStatus.Resigned);

            var response = await harness.MemberAccess.CreateAccountAsync(
                new CouncilMemberAccountRequest
                {
                    TraditionalCouncilMemberId = member,
                    Username = "thabo@bakoena.test",
                    Password = GoodPassword,
                });

            Assert.True(response.IsError);
            Assert.Contains("membership ended", response.ErrorDescription);
        }

        /// <summary>
        /// The other case requirement 52 names, and it is not the same one: the seat is still
        /// theirs, but they are not to be acting for the council while the suspension lasts.
        /// </summary>
        [Fact]
        public async Task A_suspended_member_cannot_be_given_an_account()
        {
            using var harness = AHarness();
            var member = await AMemberAsync(harness);

            await SetStatusAsync(harness, member, eAppointmentStatus.Suspended);

            var response = await harness.MemberAccess.LinkAccountAsync(member, AGivenAccount(harness));

            Assert.True(response.IsError);
            Assert.Contains("suspended", response.ErrorDescription);
        }

        /// <summary>Requirement 31 again, by the other route in.</summary>
        [Fact]
        public async Task Linking_an_account_grants_nothing()
        {
            using var harness = AHarness();
            var member = await AMemberAsync(harness);
            GivenARole(harness, "Clerk");

            await ALinkedAccountAsync(harness, member);

            Assert.Empty(harness.Context.UserRole.IgnoreQueryFilters().AsNoTracking()
                .Where(g => g.UserId == AccountId));
        }

        /// <summary>
        /// Unlinking takes away what the seat earned and nothing else. The account is a
        /// person's login; losing a seat is not a reason to take away access somebody granted
        /// them in their own right.
        /// </summary>
        [Fact]
        public async Task Unlinking_withdraws_the_seats_grants_and_leaves_the_accounts_own()
        {
            using var harness = AHarness();
            var member = await AMemberAsync(harness);
            await ALinkedAccountAsync(harness, member);

            var seatRole = GivenARole(harness, "Committee Clerk");
            var ownRole = GivenARole(harness, "Reports");

            await GrantOnAccountAsync(harness, ownRole);
            await SetSeatRolesAsync(harness, member, seatRole);

            var response = await harness.MemberAccess.UnlinkAccountAsync(member);

            Assert.False(response.IsError, response.Message);

            Assert.Null(harness.Context.CouncilMembers.IgnoreQueryFilters().AsNoTracking()
                .Single(m => m.Id == member).UserAccountId);

            var grants = harness.Context.UserRole.IgnoreQueryFilters().AsNoTracking()
                .Where(g => g.UserId == AccountId).ToList();

            Assert.False(grants.Single(g => g.RoleId == seatRole).IsActive);
            Assert.True(grants.Single(g => g.RoleId == ownRole).IsActive);
        }

        /// <summary>
        /// The index is filtered on the current membership, so freeing the account frees it
        /// for somebody else - which is what happens when a clerk's duties pass to another
        /// member.
        /// </summary>
        [Fact]
        public async Task An_account_freed_by_unlinking_can_serve_another_member()
        {
            using var harness = AHarness();
            var thabo = await AMemberAsync(harness);
            var palesa = await AMemberAsync(harness, PalesasId, "Palesa");

            await ALinkedAccountAsync(harness, thabo);
            await harness.MemberAccess.UnlinkAccountAsync(thabo);
            harness.Context.ChangeTracker.Clear();

            var response = await harness.MemberAccess.LinkAccountAsync(palesa, AccountId);

            Assert.False(response.IsError, response.Message);
        }

        #endregion

        #region Requirements 30 and 32 - what the seat may do

        /// <summary>Requirements 30 and 32: granted, then changed.</summary>
        [Fact]
        public async Task A_members_roles_are_granted_and_changed()
        {
            using var harness = AHarness();
            var member = await AMemberAsync(harness);
            await ALinkedAccountAsync(harness, member);

            var clerk = GivenARole(harness, "Clerk");
            var treasurer = GivenARole(harness, "Treasurer");

            await SetSeatRolesAsync(harness, member, clerk);

            Assert.Equal(
                new[] { clerk },
                LiveSeatRoles(harness, member));

            await SetSeatRolesAsync(harness, member, treasurer);

            // Requirement 32 is a change, not an addition. The clerk role is gone and the
            // revoked row stays as the record that it was once held.
            Assert.Equal(
                new[] { treasurer },
                LiveSeatRoles(harness, member));

            Assert.False(harness.Context.UserRole.IgnoreQueryFilters().AsNoTracking()
                .Single(g => g.TraditionalCouncilMemberId == member && g.RoleId == clerk)
                .IsActive);
        }

        /// <summary>
        /// A permission has to be held by somebody. Without an account there is nobody for it
        /// to be held by, and silently doing nothing would look like success.
        /// </summary>
        [Fact]
        public async Task Roles_cannot_be_granted_to_a_member_with_no_account()
        {
            using var harness = AHarness();
            var member = await AMemberAsync(harness);
            var clerk = GivenARole(harness, "Clerk");

            var response = await harness.MemberAccess.SetRolesAsync(member, new[] { clerk });

            Assert.True(response.IsError);
            Assert.Contains("no system account", response.ErrorDescription);
        }

        /// <summary>
        /// A role the person already holds in their own right is not granted again. The
        /// filtered unique index would refuse the second live row, and it is right to: a
        /// membership ending would otherwise appear to take away an access that was never the
        /// seat's.
        /// </summary>
        [Fact]
        public async Task A_role_held_on_the_account_is_not_granted_through_the_membership()
        {
            using var harness = AHarness();
            var member = await AMemberAsync(harness);
            await ALinkedAccountAsync(harness, member);

            var clerk = GivenARole(harness, "Clerk");
            await GrantOnAccountAsync(harness, clerk);

            var response = await harness.MemberAccess.SetRolesAsync(member, new[] { clerk });

            Assert.False(response.IsError, response.Message);
            Assert.Contains("already held on the account", response.Message);

            Assert.Empty(harness.Context.UserRole.IgnoreQueryFilters().AsNoTracking()
                .Where(g => g.TraditionalCouncilMemberId == member));
        }

        /// <summary>
        /// A grant that takes up to a minute to mean anything is the symptom that looked like
        /// needing a restart. Asserted here for the membership path too.
        /// </summary>
        [Fact]
        public async Task Granting_a_members_roles_invalidates_the_permission_cache()
        {
            using var harness = AHarness();
            var member = await AMemberAsync(harness);
            await ALinkedAccountAsync(harness, member);
            var clerk = GivenARole(harness, "Clerk");

            var before = harness.PermissionCache.Invalidations;

            await SetSeatRolesAsync(harness, member, clerk);

            Assert.True(harness.PermissionCache.Invalidations > before);
        }

        /// <summary>
        /// The two screens own different grants. The account's screen lists every role the
        /// person holds, so saving it with a seat's role unticked must not take that role
        /// away - the seat's grants are the member screen's, and the record of them is what
        /// lets a lifted suspension give them back.
        /// </summary>
        [Fact]
        public async Task The_account_screen_leaves_the_seats_grants_alone()
        {
            using var harness = AHarness();
            var member = await AMemberAsync(harness);
            await ALinkedAccountAsync(harness, member);

            var seatRole = GivenARole(harness, "Committee Clerk");
            await SetSeatRolesAsync(harness, member, seatRole);

            // Nothing ticked at all, which is the worst case: a clerk saving an empty form.
            var response = await harness.UserRoles.ReplaceUserRolesAsync(
                AccountId, Array.Empty<Guid>(), Actor);

            Assert.False(response.IsError, response.Message);
            Assert.Contains("council membership", response.Message);

            harness.Context.ChangeTracker.Clear();

            Assert.Equal(new[] { seatRole }, LiveSeatRoles(harness, member));
        }

        /// <summary>
        /// Phase G's row-per-cycle fault, asserted on the membership path as well: granting
        /// and withdrawing the same role repeatedly revives one row rather than piling up.
        /// </summary>
        [Fact]
        public async Task Setting_a_members_roles_repeatedly_does_not_accumulate_rows()
        {
            using var harness = AHarness();
            var member = await AMemberAsync(harness);
            await ALinkedAccountAsync(harness, member);
            var clerk = GivenARole(harness, "Clerk");

            for (var i = 0; i < 6; i++)
            {
                await SetSeatRolesAsync(harness, member, clerk);
                await SetSeatRolesAsync(harness, member);
            }

            await SetSeatRolesAsync(harness, member, clerk);

            Assert.Single(harness.Context.UserRole.IgnoreQueryFilters().AsNoTracking()
                .Where(g => g.TraditionalCouncilMemberId == member && g.RoleId == clerk));
        }

        #endregion

        #region Requirement 52 - the access goes with the seat

        /// <summary>
        /// Requirement 52. The membership ends and the permissions it carried end with it, in
        /// the same save - not on the next login, not after the cache expires.
        /// </summary>
        [Fact]
        public async Task A_membership_that_ends_takes_its_permissions_with_it()
        {
            using var harness = AHarness();
            var member = await AMemberAsync(harness);
            await ALinkedAccountAsync(harness, member);
            var clerk = GivenARole(harness, "Clerk");

            await SetSeatRolesAsync(harness, member, clerk);
            await EndMembershipAsync(harness, member, eAppointmentStatus.Dismissed);

            var grant = harness.Context.UserRole.IgnoreQueryFilters().AsNoTracking()
                .Single(g => g.TraditionalCouncilMemberId == member);

            Assert.False(grant.IsActive);
            Assert.True(grant.WithdrawnWithMembership);
        }

        /// <summary>
        /// The second case the requirement names. A suspended member keeps their seat -
        /// requirement 48 reinstates them into it - and holds none of its permissions
        /// meanwhile.
        /// </summary>
        [Fact]
        public async Task A_suspension_withdraws_the_seats_permissions()
        {
            using var harness = AHarness();
            var member = await AMemberAsync(harness);
            await ALinkedAccountAsync(harness, member);
            var clerk = GivenARole(harness, "Clerk");

            await SetSeatRolesAsync(harness, member, clerk);
            await SetStatusAsync(harness, member, eAppointmentStatus.Suspended);

            Assert.Empty(LiveSeatRoles(harness, member));

            // The seat itself is untouched: this is a suspension, not an ending.
            Assert.True(harness.Context.CouncilMembers.IgnoreQueryFilters().AsNoTracking()
                .Single(m => m.Id == member).IsActive);
        }

        /// <summary>Requirement 52 with requirement 48: reinstatement gives the access back.</summary>
        [Fact]
        public async Task Reinstatement_gives_back_what_the_suspension_took()
        {
            using var harness = AHarness();
            var member = await AMemberAsync(harness);
            await ALinkedAccountAsync(harness, member);

            var clerk = GivenARole(harness, "Clerk");
            var treasurer = GivenARole(harness, "Treasurer");

            await SetSeatRolesAsync(harness, member, clerk, treasurer);
            await SetStatusAsync(harness, member, eAppointmentStatus.Suspended);
            await SetStatusAsync(harness, member, eAppointmentStatus.Active);

            Assert.Equal(
                new[] { clerk, treasurer }.OrderBy(r => r),
                LiveSeatRoles(harness, member).OrderBy(r => r));
        }

        /// <summary>
        /// And only what the suspension took. A role somebody deliberately withdrew stays
        /// withdrawn - a lifted suspension is not a reason to overturn a decision.
        /// </summary>
        [Fact]
        public async Task Reinstatement_does_not_give_back_a_role_somebody_revoked()
        {
            using var harness = AHarness();
            var member = await AMemberAsync(harness);
            await ALinkedAccountAsync(harness, member);

            var clerk = GivenARole(harness, "Clerk");
            var treasurer = GivenARole(harness, "Treasurer");

            await SetSeatRolesAsync(harness, member, clerk, treasurer);

            // Somebody decides the member should no longer be treasurer.
            await SetSeatRolesAsync(harness, member, clerk);

            await SetStatusAsync(harness, member, eAppointmentStatus.Suspended);
            await SetStatusAsync(harness, member, eAppointmentStatus.Active);

            Assert.Equal(new[] { clerk }, LiveSeatRoles(harness, member));
        }

        /// <summary>
        /// A role the account acquired in its own right while the member was suspended is not
        /// restored on top of itself. The filtered unique index allows one live grant of a
        /// role per account, so restoring it blindly would fail the whole reinstatement over
        /// an access the person already has.
        /// </summary>
        [Fact]
        public async Task Reinstatement_skips_a_role_the_account_has_acquired_meanwhile()
        {
            using var harness = AHarness();
            var member = await AMemberAsync(harness);
            await ALinkedAccountAsync(harness, member);
            var clerk = GivenARole(harness, "Clerk");

            await SetSeatRolesAsync(harness, member, clerk);
            await SetStatusAsync(harness, member, eAppointmentStatus.Suspended);

            // Granted to the account in its own right while the suspension stands.
            await GrantOnAccountAsync(harness, clerk);

            var response = await harness.CouncilMembers.SetMembershipStatusAsync(
                member, eAppointmentStatus.Active, "Suspension lifted.");

            Assert.False(response.IsError, response.Message);

            harness.Context.ChangeTracker.Clear();

            // One live grant of the role, the account's own, and the seat's row is no longer
            // waiting to be restored by some later reinstatement.
            var grants = harness.Context.UserRole.IgnoreQueryFilters().AsNoTracking()
                .Where(g => g.UserId == AccountId && g.RoleId == clerk).ToList();

            Assert.Single(grants.Where(g => g.IsActive));
            Assert.All(grants, g => Assert.False(g.WithdrawnWithMembership));
        }

        /// <summary>
        /// The account's own grants are the account's. A member who is dismissed from the
        /// council does not thereby lose the access somebody gave them for another reason.
        /// </summary>
        [Fact]
        public async Task The_accounts_own_grants_survive_the_membership_ending()
        {
            using var harness = AHarness();
            var member = await AMemberAsync(harness);
            await ALinkedAccountAsync(harness, member);

            var seatRole = GivenARole(harness, "Clerk");
            var ownRole = GivenARole(harness, "Reports");

            await GrantOnAccountAsync(harness, ownRole);
            await SetSeatRolesAsync(harness, member, seatRole);

            await EndMembershipAsync(harness, member, eAppointmentStatus.Retired);

            var grants = harness.Context.UserRole.IgnoreQueryFilters().AsNoTracking()
                .Where(g => g.UserId == AccountId).ToList();

            Assert.True(grants.Single(g => g.RoleId == ownRole).IsActive);
            Assert.False(grants.Single(g => g.RoleId == seatRole).IsActive);
        }

        /// <summary>
        /// A withdrawal that sits behind a sixty-second cache is not a withdrawal. This is the
        /// whole point of requirement 52 and the easiest thing to leave out.
        /// </summary>
        [Fact]
        public async Task Ending_a_membership_invalidates_the_permission_cache()
        {
            using var harness = AHarness();
            var member = await AMemberAsync(harness);
            await ALinkedAccountAsync(harness, member);
            var clerk = GivenARole(harness, "Clerk");

            await SetSeatRolesAsync(harness, member, clerk);

            var before = harness.PermissionCache.Invalidations;

            await EndMembershipAsync(harness, member, eAppointmentStatus.Resigned);

            Assert.True(harness.PermissionCache.Invalidations > before);
        }

        /// <summary>
        /// A membership whose standing has taken its access away cannot be granted more from
        /// the access screen. Otherwise the withdrawal is a formality.
        /// </summary>
        [Fact]
        public async Task A_suspended_members_roles_cannot_be_granted()
        {
            using var harness = AHarness();
            var member = await AMemberAsync(harness);
            await ALinkedAccountAsync(harness, member);
            var clerk = GivenARole(harness, "Clerk");

            await SetStatusAsync(harness, member, eAppointmentStatus.Suspended);

            var response = await harness.MemberAccess.SetRolesAsync(member, new[] { clerk });

            Assert.True(response.IsError);
            Assert.Contains("suspended", response.ErrorDescription);

            Assert.Empty(LiveSeatRoles(harness, member));
        }

        /// <summary>
        /// The withdrawal flag means "the membership took this away, and reinstatement gives it
        /// back". On a live grant, or one with no membership behind it, it would mean nothing -
        /// and a meaningless flag is how a reinstatement comes to hand out access nobody
        /// granted. The check constraint says so about the row.
        /// </summary>
        [Fact]
        public async Task The_database_refuses_a_withdrawal_flag_on_a_live_grant()
        {
            using var harness = AHarness();
            var member = await AMemberAsync(harness);
            await ALinkedAccountAsync(harness, member);
            var clerk = GivenARole(harness, "Clerk");

            await SetSeatRolesAsync(harness, member, clerk);

            var grant = harness.Context.UserRole.IgnoreQueryFilters()
                .Single(g => g.TraditionalCouncilMemberId == member);

            grant.WithdrawnWithMembership = true;

            var error = await Assert.ThrowsAsync<DbUpdateException>(
                () => harness.Context.SaveChangesAsync());

            Assert.Contains("CK_UserRole_WithdrawnWithMembership", error.InnerException?.Message);
        }

        #endregion

        #region The access panel

        /// <summary>
        /// The reading half of requirement 52. An empty checklist means "nothing granted" on a
        /// current membership and "withdrawn, and coming back" on a suspended one, and a screen
        /// that cannot tell them apart leaves a clerk guessing.
        /// </summary>
        [Fact]
        public async Task The_access_panel_says_what_the_suspension_withdrew()
        {
            using var harness = AHarness();
            var member = await AMemberAsync(harness);
            await ALinkedAccountAsync(harness, member);
            var clerk = GivenARole(harness, "Clerk");

            await SetSeatRolesAsync(harness, member, clerk);

            var current = await harness.MemberAccess.GetAccessAsync(member);

            Assert.True(current.MembershipCarriesAccess);
            Assert.Equal(0, current.WithdrawnRoleCount);
            Assert.True(current.Roles.Single(r => r.RoleId == clerk).GrantedThroughMembership);

            await SetStatusAsync(harness, member, eAppointmentStatus.Suspended);

            var suspended = await harness.MemberAccess.GetAccessAsync(member);

            Assert.False(suspended.MembershipCarriesAccess);
            Assert.Equal(1, suspended.WithdrawnRoleCount);

            var role = suspended.Roles.Single(r => r.RoleId == clerk);

            Assert.False(role.GrantedThroughMembership);
            Assert.True(role.WithdrawnWithMembership);
        }

        /// <summary>
        /// The account's own grants are shown as the account's, so that nobody tries to grant
        /// one through the membership and nobody reads it as something the seat earned.
        /// </summary>
        [Fact]
        public async Task The_access_panel_distinguishes_the_accounts_own_roles()
        {
            using var harness = AHarness();
            var member = await AMemberAsync(harness);
            await ALinkedAccountAsync(harness, member);

            var seatRole = GivenARole(harness, "Clerk");
            var ownRole = GivenARole(harness, "Reports");

            await GrantOnAccountAsync(harness, ownRole);
            await SetSeatRolesAsync(harness, member, seatRole);

            var access = await harness.MemberAccess.GetAccessAsync(member);

            Assert.True(access.Roles.Single(r => r.RoleId == ownRole).HeldOnAccount);
            Assert.False(access.Roles.Single(r => r.RoleId == ownRole).GrantedThroughMembership);

            Assert.True(access.Roles.Single(r => r.RoleId == seatRole).GrantedThroughMembership);
            Assert.False(access.Roles.Single(r => r.RoleId == seatRole).HeldOnAccount);
        }

        /// <summary>
        /// The email address the system already holds is offered rather than retyped, which is
        /// requirement 3's reasoning applied to the login.
        /// </summary>
        [Fact]
        public async Task The_access_panel_offers_the_email_address_already_recorded()
        {
            using var harness = AHarness();
            var member = await AMemberAsync(harness, email: "Thabo.Letsie@Bakoena.test");

            var access = await harness.MemberAccess.GetAccessAsync(member);

            Assert.Equal("thabo.letsie@bakoena.test", access.SuggestedUsername);
        }

        #endregion

        #region Fixture

        /// <summary>A municipality, two councils and a village, which a membership needs.</summary>
        /// <returns>A prepared harness.</returns>
        private static ServiceHarness AHarness()
        {
            var harness = new ServiceHarness(Actor);

            // Requirement 29 creates an account through the account service, which enforces a
            // real tenant foreign key and a licensed-seat check, so the tenant has to be a row
            // rather than the shadow value every other entity gets away with.
            harness.GivenATenant();
            harness.GivenAMunicipality();
            harness.GivenACouncil(CouncilId, "Bakoena Traditional Council");
            harness.GivenACouncil(OtherCouncilId, "Batlokoa Traditional Council");
            harness.GivenAVillage(VillageId, "Tholang", CouncilId);

            return harness;
        }

        /// <summary>Registers a member and returns their membership identifier.</summary>
        /// <param name="harness">The harness.</param>
        /// <param name="idNumber">Their identification number.</param>
        /// <param name="firstName">Their given name.</param>
        /// <param name="email">Their email address, where one is recorded.</param>
        /// <returns>The membership's identifier.</returns>
        private static async Task<Guid> AMemberAsync(
            ServiceHarness harness,
            string idNumber = ThabosId,
            string firstName = "Thabo",
            string email = null)
        {
            var model = new TraditionalCouncilMemberViewModel
            {
                TraditionalCouncilId = CouncilId,
                Position = eTraditionalCouncilMemberPosition.Member,
                Title = eTitle.Mr,
                FullName = firstName,
                LastName = "Letsie",
                IDNumber = idNumber,
                Email = email,
                AppointmentDate = new DateTime(2024, 1, 15),
                TermStart = new DateTime(2024, 2, 1),
                TermEnd = new DateTime(2029, 1, 31),
            };

            var response = await harness.CouncilMembers.CreateTraditionalCouncilMemberAsync(model);

            Assert.False(response.IsError, response.Message);

            harness.Context.ChangeTracker.Clear();

            return model.Id;
        }

        /// <summary>Adds an account confined to Bakoena, and returns its identifier.</summary>
        /// <param name="harness">The harness.</param>
        /// <returns>The account's identifier.</returns>
        private static Guid AGivenAccount(ServiceHarness harness)
            => harness.Context.UserAccount.IgnoreQueryFilters().Any(a => a.Id == AccountId)
                ? AccountId
                : harness.GivenAnAccount(AccountId, "thabo@bakoena.test", CouncilId);

        /// <summary>Links a Bakoena account to the membership.</summary>
        /// <param name="harness">The harness.</param>
        /// <param name="memberId">The membership.</param>
        private static async Task ALinkedAccountAsync(ServiceHarness harness, Guid memberId)
        {
            var response = await harness.MemberAccess.LinkAccountAsync(
                memberId, AGivenAccount(harness));

            Assert.False(response.IsError, response.Message);

            harness.Context.ChangeTracker.Clear();
        }

        /// <summary>Adds a role row directly and returns its identifier.</summary>
        /// <param name="harness">The harness.</param>
        /// <param name="name">The role's name.</param>
        /// <returns>The role's identifier.</returns>
        /// <remarks>
        /// Written straight to the table rather than through the role service, which pulls in
        /// AutoMapper and the endpoint catalogue. What is under test is the grant, not how a
        /// role comes to exist.
        /// </remarks>
        private static Guid GivenARole(ServiceHarness harness, string name)
        {
            var existing = harness.Context.Role.AsNoTracking().FirstOrDefault(r => r.Name == name);

            if (existing != null)
            {
                return existing.Id;
            }

            var role = new Role { Id = Guid.NewGuid(), Name = name };

            harness.Context.Add(role);
            harness.Context.SaveChanges();
            harness.Context.ChangeTracker.Clear();

            return role.Id;
        }

        /// <summary>Sets the roles the membership carries to exactly those given.</summary>
        /// <param name="harness">The harness.</param>
        /// <param name="memberId">The membership.</param>
        /// <param name="roleIds">The roles.</param>
        private static async Task SetSeatRolesAsync(
            ServiceHarness harness, Guid memberId, params Guid[] roleIds)
        {
            var response = await harness.MemberAccess.SetRolesAsync(memberId, roleIds);

            Assert.False(response.IsError, response.Message);

            harness.Context.ChangeTracker.Clear();
        }

        /// <summary>Grants a role to the account in its own right, as the account screen does.</summary>
        /// <param name="harness">The harness.</param>
        /// <param name="roleIds">The roles.</param>
        private static async Task GrantOnAccountAsync(ServiceHarness harness, params Guid[] roleIds)
        {
            var response = await harness.UserRoles.ReplaceUserRolesAsync(AccountId, roleIds, Actor);

            Assert.False(response.IsError, response.Message);

            harness.Context.ChangeTracker.Clear();
        }

        /// <summary>Moves the membership to a standing, expecting it to succeed.</summary>
        /// <param name="harness">The harness.</param>
        /// <param name="memberId">The membership.</param>
        /// <param name="status">The standing.</param>
        private static async Task SetStatusAsync(
            ServiceHarness harness, Guid memberId, eAppointmentStatus status)
        {
            var response = await harness.CouncilMembers.SetMembershipStatusAsync(
                memberId, status, "Recorded by the harness.");

            Assert.False(response.IsError, response.Message);

            harness.Context.ChangeTracker.Clear();
        }

        /// <summary>Ends the membership with the standing given.</summary>
        /// <param name="harness">The harness.</param>
        /// <param name="memberId">The membership.</param>
        /// <param name="status">How it ended.</param>
        private static Task EndMembershipAsync(
            ServiceHarness harness, Guid memberId, eAppointmentStatus status)
            => SetStatusAsync(harness, memberId, status);

        /// <summary>The roles the membership currently carries.</summary>
        /// <param name="harness">The harness.</param>
        /// <param name="memberId">The membership.</param>
        /// <returns>The role identifiers.</returns>
        private static Guid[] LiveSeatRoles(ServiceHarness harness, Guid memberId)
            => harness.Context.UserRole.IgnoreQueryFilters().AsNoTracking()
                .Where(g => g.TraditionalCouncilMemberId == memberId && g.IsActive)
                .Select(g => g.RoleId)
                .ToArray();

        #endregion
    }
}
