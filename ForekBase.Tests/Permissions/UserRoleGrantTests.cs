// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Purpose:         A role grant, the account it belongs to, and when it takes effect.

#region Usings
using ForekBase.Domain.Entities.Permissions;
using ForekBase.Tests.Infrastructure;

using Microsoft.EntityFrameworkCore;

using System;
using System.Linq;
using System.Threading.Tasks;

using Xunit;
#endregion

namespace ForekBase.Tests.Permissions
{
    /// <summary>
    /// Covers the foundation Phase G had to fix before requirements 29, 30 and 52 could be
    /// built on it: a role grant that knows which account it belongs to.
    /// </summary>
    /// <remarks>
    /// <para>
    /// There were no tests over the role-granting path at all, and three faults in it.
    /// </para>
    /// <para>
    /// <c>UserRole.UserId</c> holds a <c>UserAccount</c> identifier and is what the whole
    /// authorization path reads, but it was never configured as a relationship — so it had no
    /// foreign key and no index, and EF built the two relationships it could infer instead:
    /// a shadow <c>UserAccountId</c> from the <c>UserAccount.UserRoles</c> collection, and a
    /// <c>UserId1</c> carrying a real foreign key from the permissions table into the legacy
    /// survey tables. Nothing wrote either, so <c>UserAccount.UserRoles</c> was permanently
    /// empty and a grant could name an account that does not exist.
    /// </para>
    /// <para>
    /// Re-granting a revoked role inserted a second row rather than reviving the first, with
    /// no unique index to stop it, so every grant-and-revoke cycle left another row behind.
    /// </para>
    /// <para>
    /// And the call that invalidates the permission cache was commented out, because there
    /// was nothing injected to call it on — which is why a role grant appeared to need the
    /// application restarted before it meant anything.
    /// </para>
    /// </remarks>
    public class UserRoleGrantTests
    {
        private const string Actor = "clerk@council.test";

        private static readonly Guid AccountId = Guid.Parse("88888888-8888-8888-8888-88888888000a");
        private static readonly Guid OtherAccountId = Guid.Parse("88888888-8888-8888-8888-88888888000b");

        #region The grant belongs to an account

        /// <summary>
        /// The collection navigation now loads. It joined on a shadow column nothing ever
        /// wrote, so it came back empty however many roles the account held — which is why
        /// the authorization filter has that approach commented out in favour of a query.
        /// </summary>
        [Fact]
        public async Task An_accounts_grants_are_reachable_from_the_account()
        {
            using var harness = AHarness();
            var clerk = await ARoleAsync(harness, "Clerk");

            var response = await harness.UserRoles.ReplaceUserRolesAsync(
                AccountId, new[] { clerk }, Actor);

            Assert.False(response.IsError, response.Message);

            harness.Context.ChangeTracker.Clear();

            var account = harness.Context.UserAccount
                .Include(u => u.UserRoles)
                .AsNoTracking()
                .Single(u => u.Id == AccountId);

            var grant = Assert.Single(account.UserRoles);

            Assert.Equal(clerk, grant.RoleId);
            Assert.Equal(AccountId, grant.UserId);
            Assert.True(grant.IsActive);
        }

        /// <summary>
        /// A grant names an account that exists. The service refused this already; the
        /// foreign key means the database refuses it too, which is what stops a grant being
        /// written by anything that forgets to ask.
        /// </summary>
        [Fact]
        public async Task A_grant_to_an_account_that_does_not_exist_is_refused()
        {
            using var harness = AHarness();
            var clerk = await ARoleAsync(harness, "Clerk");

            var response = await harness.UserRoles.ReplaceUserRolesAsync(
                Guid.Parse("88888888-8888-8888-8888-8888888800ff"), new[] { clerk }, Actor);

            Assert.True(response.IsError);
            Assert.Empty(harness.Context.UserRole.AsNoTracking());
        }

        /// <summary>
        /// And the constraint itself bites, independently of the service's own check — which
        /// is the point of having it, because the service is not the only thing that can write
        /// to this table.
        /// </summary>
        [Fact]
        public void The_database_refuses_a_grant_with_no_account()
        {
            using var harness = AHarness();

            harness.Context.Add(new UserRole
            {
                Id = Guid.NewGuid(),
                UserId = Guid.Parse("88888888-8888-8888-8888-8888888800ff"),
                RoleId = GivenARole(harness, "Clerk"),
                Name = "hand-written",
            });

            var failure = Assert.Throws<DbUpdateException>(() => harness.Context.SaveChanges());

            Assert.Contains("FK_UserRole_UserAccount_UserId", failure.InnerException?.Message ?? string.Empty);
        }

        #endregion

        #region One live grant per role

        /// <summary>
        /// Granting a role that was revoked earlier revives the grant. It used to insert a
        /// second row, because the pass that adds missing roles compared the request against
        /// the *active* grants only — so the revoked row stayed and a new one joined it, every
        /// time, with nothing to stop the table growing. The screens never showed it, because
        /// the read path runs <c>Distinct()</c> over the roles.
        /// </summary>
        [Fact]
        public async Task A_revoked_role_granted_again_revives_the_same_grant()
        {
            using var harness = AHarness();
            var clerk = await ARoleAsync(harness, "Clerk");

            await GrantAsync(harness, clerk);

            var granted = harness.Context.UserRole.AsNoTracking().Single();

            await GrantAsync(harness);
            await GrantAsync(harness, clerk);

            harness.Context.ChangeTracker.Clear();

            var grant = Assert.Single(harness.Context.UserRole.AsNoTracking());

            Assert.Equal(granted.Id, grant.Id);
            Assert.True(grant.IsActive);
            Assert.Equal(Actor, grant.ModifiedBy);
        }

        /// <summary>
        /// Ten cycles leave one row, not eleven. Asserting the count after a single cycle
        /// would pass on an implementation that simply grew more slowly.
        /// </summary>
        [Fact]
        public async Task Granting_and_revoking_repeatedly_does_not_accumulate_rows()
        {
            using var harness = AHarness();
            var clerk = await ARoleAsync(harness, "Clerk");

            for (var i = 0; i < 10; i++)
            {
                await GrantAsync(harness, clerk);
                await GrantAsync(harness);
            }

            await GrantAsync(harness, clerk);

            harness.Context.ChangeTracker.Clear();

            Assert.Single(harness.Context.UserRole.AsNoTracking());
        }

        /// <summary>
        /// And the index refuses a second live grant written by hand, so the rule holds for
        /// anything that writes to the table and not only for the service.
        /// </summary>
        [Fact]
        public async Task The_database_refuses_a_second_live_grant_of_one_role()
        {
            using var harness = AHarness();
            var clerk = await ARoleAsync(harness, "Clerk");

            await GrantAsync(harness, clerk);

            harness.Context.ChangeTracker.Clear();

            harness.Context.Add(new UserRole
            {
                Id = Guid.NewGuid(),
                UserId = AccountId,
                RoleId = clerk,
                Name = "hand-written duplicate",
            });

            var failure = Assert.Throws<DbUpdateException>(() => harness.Context.SaveChanges());

            Assert.Contains(
                "IX_UserRole_User_Role_Active", failure.InnerException?.Message ?? string.Empty);
        }

        /// <summary>
        /// The index is filtered on <c>IsActive</c>, so the revoked grants — which are the
        /// record of who held what — can pile up as deep as they like. Two accounts holding
        /// the same role is also not a clash: the rule is one live grant of a role per
        /// account, not one holder per role.
        /// </summary>
        [Fact]
        public async Task Revoked_grants_and_other_accounts_do_not_collide()
        {
            using var harness = AHarness();
            var clerk = await ARoleAsync(harness, "Clerk");

            harness.GivenAnAccount(OtherAccountId, "second@council.test");

            // A revoked grant on the same role and account, written by hand so that there are
            // two of them - which the filtered index has to allow.
            harness.Context.AddRange(
                new UserRole
                {
                    Id = Guid.NewGuid(),
                    UserId = AccountId,
                    RoleId = clerk,
                    Name = "revoked once",
                    IsActive = false,
                },
                new UserRole
                {
                    Id = Guid.NewGuid(),
                    UserId = AccountId,
                    RoleId = clerk,
                    Name = "revoked twice",
                    IsActive = false,
                });

            harness.Context.SaveChanges();
            harness.Context.ChangeTracker.Clear();

            var ours = await harness.UserRoles.ReplaceUserRolesAsync(
                AccountId, new[] { clerk }, Actor);

            Assert.False(ours.IsError, ours.Message);

            var theirs = await harness.UserRoles.ReplaceUserRolesAsync(
                OtherAccountId, new[] { clerk }, Actor);

            Assert.False(theirs.IsError, theirs.Message);

            harness.Context.ChangeTracker.Clear();

            Assert.Equal(2, harness.Context.UserRole.AsNoTracking().Count(r => r.IsActive));
            Assert.Single(harness.Context.UserRole.AsNoTracking().Where(r => !r.IsActive));
        }

        /// <summary>
        /// Where a role has been granted and revoked more than once, reviving takes the most
        /// recently revoked grant. Any of them would give the account the same permission, so
        /// this is about the record and not about access: reviving an older episode would
        /// leave the row that describes the latest revocation sitting behind it, still marked
        /// revoked, as though it were the current state of affairs.
        /// </summary>
        [Fact]
        public async Task Reviving_takes_the_most_recently_revoked_grant()
        {
            using var harness = AHarness();
            var clerk = await ARoleAsync(harness, "Clerk");

            var older = Guid.NewGuid();
            var newer = Guid.NewGuid();

            harness.Context.AddRange(
                new UserRole
                {
                    Id = older,
                    UserId = AccountId,
                    RoleId = clerk,
                    Name = "revoked in 2024",
                    IsActive = false,
                    ModifiedOn = new DateTime(2024, 5, 1),
                },
                new UserRole
                {
                    Id = newer,
                    UserId = AccountId,
                    RoleId = clerk,
                    Name = "revoked in 2026",
                    IsActive = false,
                    ModifiedOn = new DateTime(2026, 5, 1),
                });

            harness.Context.SaveChanges();
            harness.Context.ChangeTracker.Clear();

            await GrantAsync(harness, clerk);

            harness.Context.ChangeTracker.Clear();

            var live = Assert.Single(harness.Context.UserRole.AsNoTracking().Where(r => r.IsActive));

            Assert.Equal(newer, live.Id);
            Assert.False(harness.Context.UserRole.AsNoTracking().Single(r => r.Id == older).IsActive);
        }

        #endregion

        #region When a grant takes effect

        /// <summary>
        /// A role change invalidates the permission cache. The call was commented out, the
        /// cache keys a user's grants on a generation that only that call bumps behind a
        /// sixty-second expiry, and the symptom at the keyboard was a grant that needed the
        /// application restarted. It does not.
        /// </summary>
        [Fact]
        public async Task Granting_a_role_invalidates_the_permission_cache()
        {
            using var harness = AHarness();
            var clerk = await ARoleAsync(harness, "Clerk");

            Assert.Equal(0, harness.PermissionCache.Invalidations);

            await GrantAsync(harness, clerk);

            Assert.Equal(1, harness.PermissionCache.Invalidations);

            // And on the way out as well, which is the direction that matters more: a
            // revocation that takes a minute to apply is a minute of access somebody has
            // already been told they no longer have.
            await GrantAsync(harness);

            Assert.Equal(2, harness.PermissionCache.Invalidations);
        }

        /// <summary>
        /// A refused change does not invalidate anything. Nothing has moved, and bumping the
        /// generation would throw away every cached grant in the system for no reason.
        /// </summary>
        [Fact]
        public async Task A_refused_change_leaves_the_cache_alone()
        {
            using var harness = AHarness();

            var response = await harness.UserRoles.ReplaceUserRolesAsync(
                Guid.Empty, Array.Empty<Guid>(), Actor);

            Assert.True(response.IsError);
            Assert.Equal(0, harness.PermissionCache.Invalidations);
        }

        #endregion

        #region Reading the grants back

        /// <summary>
        /// Revoking a role leaves the grant on the record, deactivated, and takes the role out
        /// of what the account holds. The history of who held what is the reason revocation is
        /// a flag rather than a delete.
        /// </summary>
        [Fact]
        public async Task A_revoked_role_is_no_longer_held_but_is_still_recorded()
        {
            using var harness = AHarness();
            var clerk = await ARoleAsync(harness, "Clerk");
            var auditor = await ARoleAsync(harness, "Auditor");

            await GrantAsync(harness, clerk, auditor);

            harness.Context.ChangeTracker.Clear();

            await GrantAsync(harness, auditor);

            harness.Context.ChangeTracker.Clear();

            var held = await harness.UserRoles.GetUserRolesAsync(AccountId);

            Assert.Equal("Auditor", Assert.Single(held).Name);

            var grants = harness.Context.UserRole.AsNoTracking().ToList();

            Assert.Equal(2, grants.Count);
            Assert.Single(grants.Where(g => g.RoleId == clerk && !g.IsActive));
        }

        #endregion

        #region Fixture

        /// <summary>A harness with one account to grant roles to.</summary>
        /// <returns>A prepared harness.</returns>
        private static ServiceHarness AHarness()
        {
            var harness = new ServiceHarness(Actor);

            harness.GivenAnAccount(AccountId, Actor);

            return harness;
        }

        /// <summary>Adds a role and returns its identifier.</summary>
        /// <param name="harness">The harness.</param>
        /// <param name="name">The role's name.</param>
        /// <returns>The role's identifier.</returns>
        private static Task<Guid> ARoleAsync(ServiceHarness harness, string name)
            => Task.FromResult(GivenARole(harness, name));

        /// <summary>Adds a role row directly.</summary>
        /// <param name="harness">The harness.</param>
        /// <param name="name">The role's name.</param>
        /// <returns>The role's identifier.</returns>
        /// <remarks>
        /// Written straight to the table rather than through the role service, which pulls in
        /// AutoMapper and the endpoint catalogue. What is under test here is the grant, not
        /// how a role comes to exist.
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

        /// <summary>Sets the account's roles to exactly those given.</summary>
        /// <param name="harness">The harness.</param>
        /// <param name="roleIds">The roles the account should hold afterwards.</param>
        private static async Task GrantAsync(ServiceHarness harness, params Guid[] roleIds)
        {
            var response = await harness.UserRoles.ReplaceUserRolesAsync(
                AccountId, roleIds, Actor);

            Assert.False(response.IsError, response.Message);

            harness.Context.ChangeTracker.Clear();
        }

        #endregion
    }
}
