// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Purpose:         Confining an account to a council, and lifting it

#region Usings
using ForekBase.Domain.Entities.Authentication;
using ForekBase.Tests.Infrastructure;

using System;
using System.Linq;
using System.Threading.Tasks;

using Xunit;
#endregion

namespace ForekBase.Tests.CouncilMembers
{
    /// <summary>
    /// Covers the second half of Module 03 Phase H: the act of confining an account.
    /// </summary>
    /// <remarks>
    /// The first half built the confinement — the column, the claim, the query filter and the
    /// write refusal — and left it unreachable, because nothing set the council on an account.
    /// It was therefore safe to land and did nothing. These tests cover the act itself, which
    /// is the one that decides what a person can see and write, and which deserves more care
    /// than a profile edit for that reason.
    /// </remarks>
    public class AccountCouncilTests
    {
        private static readonly Guid CouncilId = Guid.Parse("33333333-3333-3333-3333-3333333333a1");
        private static readonly Guid OtherCouncilId = Guid.Parse("33333333-3333-3333-3333-3333333333a2");
        private static readonly Guid AccountId = Guid.Parse("66666666-6666-6666-6666-6666666666a1");

        /// <summary>
        /// The plain case: an unconfined account is confined, and the council is recorded.
        /// </summary>
        [Fact]
        public async Task An_account_is_confined_to_a_council()
        {
            using var harness = AHarness();

            var response = await harness.Accounts.AssignCouncilAsync(AccountId, CouncilId);

            Assert.False(response.IsError, response.Message);
            Assert.Contains("Bakoena", response.Message);
            Assert.Equal(CouncilId, Stored(harness).TraditionalCouncilId);
        }

        /// <summary>
        /// And the reverse, which has to work or an administrator who confines somebody by
        /// mistake has no way back.
        /// </summary>
        [Fact]
        public async Task A_confinement_is_lifted_by_assigning_no_council()
        {
            using var harness = AHarness(startConfinedTo: CouncilId);

            var response = await harness.Accounts.AssignCouncilAsync(AccountId, null);

            Assert.False(response.IsError, response.Message);
            Assert.Contains("no longer confined", response.Message);
            Assert.Null(Stored(harness).TraditionalCouncilId);
        }

        /// <summary>
        /// An empty account id is refused before anything is read, so a form posted without a
        /// user cannot be reported as a successful change to nobody.
        /// </summary>
        [Fact]
        public async Task No_account_at_all_is_refused()
        {
            using var harness = AHarness();

            var response = await harness.Accounts.AssignCouncilAsync(Guid.Empty, CouncilId);

            Assert.True(response.IsError);
            Assert.Contains("No account was supplied", response.Message);
        }

        /// <summary>
        /// A council that does not exist is refused by name rather than written and left to be
        /// discovered later as an account that can see nothing at all.
        /// </summary>
        [Fact]
        public async Task A_council_that_does_not_exist_is_refused()
        {
            using var harness = AHarness();

            var response = await harness.Accounts.AssignCouncilAsync(AccountId, Guid.NewGuid());

            Assert.True(response.IsError);
            Assert.Contains("not found", response.Message);
            Assert.Null(Stored(harness).TraditionalCouncilId);
        }

        /// <summary>
        /// An account that does not exist, for the same reason.
        /// </summary>
        [Fact]
        public async Task An_account_that_does_not_exist_is_refused()
        {
            using var harness = AHarness();

            var response = await harness.Accounts.AssignCouncilAsync(Guid.NewGuid(), CouncilId);

            Assert.True(response.IsError);
            Assert.Contains("account was not found", response.Message);
        }

        /// <summary>
        /// Assigning the council an account already has is reported as what it is. Saying
        /// "confined" about a change nobody made would leave an administrator believing they
        /// had just done something.
        /// </summary>
        [Fact]
        public async Task Assigning_the_council_already_held_changes_nothing_and_says_so()
        {
            using var harness = AHarness(startConfinedTo: CouncilId);

            var response = await harness.Accounts.AssignCouncilAsync(AccountId, CouncilId);

            Assert.False(response.IsError, response.Message);
            Assert.Contains("already confined", response.Message);
            Assert.Equal(CouncilId, Stored(harness).TraditionalCouncilId);
        }

        /// <summary>
        /// And clearing a confinement that was never there.
        /// </summary>
        [Fact]
        public async Task Lifting_a_confinement_that_was_never_set_says_so()
        {
            using var harness = AHarness();

            var response = await harness.Accounts.AssignCouncilAsync(AccountId, null);

            Assert.False(response.IsError, response.Message);
            Assert.Contains("already unconfined", response.Message);
        }

        /// <summary>
        /// The screen that decides confinement must not be the way out of it: a confined
        /// administrator may hand out their own council and no other.
        /// </summary>
        [Fact]
        public async Task A_confined_administrator_cannot_hand_out_another_council()
        {
            using var harness = AHarness();

            harness.ConfineTo(CouncilId);

            var refused = await harness.Accounts.AssignCouncilAsync(AccountId, OtherCouncilId);

            Assert.True(refused.IsError);
            Assert.Contains("your own traditional council", refused.Message);

            var allowed = await harness.Accounts.AssignCouncilAsync(AccountId, CouncilId);

            Assert.False(allowed.IsError, allowed.Message);
            Assert.Equal(CouncilId, Stored(harness).TraditionalCouncilId);
        }

        /// <summary>
        /// Lifting a confinement is left available to a confined administrator, deliberately,
        /// and this pins that decision.
        /// </summary>
        /// <remarks>
        /// It looks like a hole and is not one: an account's confinement is not the account's
        /// permissions, and whoever can reach this screen can already change roles. Refusing it
        /// would mean a council clerk who confines the wrong colleague cannot undo their own
        /// mistake and has to find somebody unconfined — while leaving the colleague confined
        /// to the clerk's own council in the meantime, which is where they already were.
        /// </remarks>
        [Fact]
        public async Task A_confined_administrator_may_still_lift_a_confinement()
        {
            using var harness = AHarness(startConfinedTo: CouncilId);

            harness.ConfineTo(CouncilId);

            var response = await harness.Accounts.AssignCouncilAsync(AccountId, null);

            Assert.False(response.IsError, response.Message);
            Assert.Null(Stored(harness).TraditionalCouncilId);
        }

        /// <summary>
        /// The account survives the round trip visible to everybody who should see it, with
        /// its tenant intact.
        /// </summary>
        /// <remarks>
        /// This started out as a guard against a detached account being saved back without its
        /// tenant and vanishing behind the tenant filter — the way an administrator makes a
        /// user disappear by editing them. Mutation testing showed it cannot catch that here,
        /// because <c>UserAccount.TenantId</c> is a real mapped column with a real foreign key
        /// rather than a shadow property, so detaching does not drop it. It is kept as what it
        /// honestly is: the read path still works after the write, and the tenant is unchanged.
        /// </remarks>
        [Fact]
        public async Task An_assigned_account_is_still_visible_afterwards()
        {
            using var harness = AHarness();

            Assert.False((await harness.Accounts.AssignCouncilAsync(AccountId, CouncilId)).IsError);

            var found = await harness.Accounts.GetUserByIdAsync(AccountId);

            Assert.NotNull(found);
            Assert.Equal(CouncilId, found.TraditionalCouncilId);
            Assert.Equal(ServiceHarness.TenantId, Stored(harness).TenantId);
        }

        #region Helpers

        /// <summary>Two councils and one account, which is all this needs.</summary>
        private static ServiceHarness AHarness(Guid? startConfinedTo = null)
        {
            var harness = new ServiceHarness();

            harness.GivenAMunicipality();
            harness.GivenACouncil(CouncilId, "Bakoena Traditional Council");
            harness.GivenACouncil(OtherCouncilId, "Batlokoa Traditional Council");
            harness.GivenAnAccount(AccountId, "clerk@council.test", startConfinedTo);

            return harness;
        }

        /// <summary>Reads the account back from the database, untracked by the service.</summary>
        private static UserAccount Stored(ServiceHarness harness)
        {
            harness.Context.ChangeTracker.Clear();

            return harness.Context.UserAccount.First(u => u.Id == AccountId);
        }

        #endregion
    }
}
