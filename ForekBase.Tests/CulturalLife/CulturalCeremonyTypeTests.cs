// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Purpose:         The ceremonies a council holds, and who may change the list.

#region Usings
using ForekBase.Domain.Entities.Events;
using ForekBase.Domain.Entities.ViewModels.Events;
using ForekBase.Tests.Infrastructure;

using Microsoft.EntityFrameworkCore;

using System;
using System.Linq;
using System.Threading.Tasks;

using Xunit;
#endregion

namespace ForekBase.Tests.CulturalLife
{
    /// <summary>
    /// The list of ceremonies a council's villages hold.
    /// </summary>
    /// <remarks>
    /// <para>
    /// This replaced <c>eCulturalCeremonyType</c>, an enum of sixteen members. Adding a
    /// ceremony meant a code change and a deployment; reordering was impossible because stored
    /// events held the ordinals; and the list itself carried a public holiday, a dance style
    /// and a catch-all for two peoples beside actual ceremonies while Umgidi, Intonjane,
    /// Imbeleko, Ukubuyisa, lobola and the communal work party were missing. The gap was found
    /// by trying to register a Letsema and discovering that the only type that fitted was
    /// <c>Other</c>.
    /// </para>
    /// <para>
    /// Unlike the other three registers in this module, the read paths are asserted here
    /// directly: this service projects rather than maps, so it does not depend on the
    /// AutoMapper profiles in ForekBase.Web that this project cannot reference.
    /// </para>
    /// </remarks>
    public class CulturalCeremonyTypeTests
    {
        private static readonly Guid CouncilId = Guid.Parse("33333333-3333-3333-3333-333333333333");
        private static readonly Guid OtherCouncilId = Guid.Parse("44444444-4444-4444-4444-444444444444");
        private static readonly Guid VillageId = Guid.Parse("55555555-5555-5555-5555-5555555555c1");
        private static readonly Guid OtherVillageId = Guid.Parse("55555555-5555-5555-5555-5555555555c2");
        private static readonly Guid ChiefId = Guid.Parse("77777777-7777-7777-7777-7777777777c1");
        private static readonly Guid HeadsmanId = Guid.Parse("77777777-7777-7777-7777-7777777777c2");
        private static readonly Guid SharedCeremonyId = Guid.Parse("88888888-8888-8888-8888-8888888888c1");
        private static readonly Guid OtherCouncilCeremonyId = Guid.Parse("88888888-8888-8888-8888-8888888888c2");

        #region Whose list it is

        /// <summary>
        /// A confined clerk's ceremony belongs to their council and not to everybody.
        /// </summary>
        [Fact]
        public async Task A_confined_clerks_ceremony_belongs_to_their_council()
        {
            using var harness = AHarness();

            harness.ConfineTo(CouncilId);

            var ceremony = ACeremony("Letsema (Communal Work Party)");

            Assert.False((await harness.Ceremonies.AddCeremonyAsync(ceremony)).IsError);

            var stored = Stored(harness, ceremony.Id);

            Assert.Equal(CouncilId, stored.TraditionalCouncilId);
            Assert.False(stored.IsSystem);
        }

        /// <summary>
        /// An unconfined administrator's ceremony is shared with every council.
        /// </summary>
        /// <remarks>
        /// A null council means shared here, as it does for a service provider with no
        /// village - not hidden from everybody. Adding a ceremony for the whole installation is
        /// what an administrator is for.
        /// </remarks>
        [Fact]
        public async Task An_administrators_ceremony_is_shared_with_every_council()
        {
            using var harness = AHarness();

            var ceremony = ACeremony("Mokete wa Pula (Rainmaking)");

            Assert.False((await harness.Ceremonies.AddCeremonyAsync(ceremony)).IsError);

            Assert.Null(Stored(harness, ceremony.Id).TraditionalCouncilId);
        }

        /// <summary>
        /// A form cannot make its own ceremony part of the standard list.
        /// </summary>
        /// <remarks>
        /// The same shape as the school that could approve itself: <c>IsSystem</c> arrived on a
        /// view model, and a posted <c>true</c> would have made a ceremony undeletable and
        /// claimed the national list as its authority.
        /// </remarks>
        [Fact]
        public async Task A_posted_standard_flag_is_ignored()
        {
            using var harness = AHarness();

            var ceremony = ACeremony("Something a clerk invented");
            ceremony.IsSystem = true;

            Assert.False((await harness.Ceremonies.AddCeremonyAsync(ceremony)).IsError);

            Assert.False(Stored(harness, ceremony.Id).IsSystem);
        }

        /// <summary>
        /// A confined clerk sees the shared list and their own additions, and nobody else's.
        /// </summary>
        [Fact]
        public async Task A_confined_clerk_sees_the_shared_list_and_their_own()
        {
            using var harness = AHarness();

            harness.ConfineTo(CouncilId);

            var ours = ACeremony("Ours alone");
            Assert.False((await harness.Ceremonies.AddCeremonyAsync(ours)).IsError);

            var visible = (await harness.Ceremonies.GetAllCeremoniesAsync()).ToList();

            Assert.Contains(visible, c => c.Id == SharedCeremonyId);
            Assert.Contains(visible, c => c.Id == ours.Id);
            Assert.DoesNotContain(visible, c => c.Id == OtherCouncilCeremonyId);
        }

        /// <summary>
        /// An unconfined administrator sees every council's ceremonies.
        /// </summary>
        [Fact]
        public async Task An_administrator_sees_every_councils_ceremonies()
        {
            using var harness = AHarness();

            var visible = (await harness.Ceremonies.GetAllCeremoniesAsync()).ToList();

            Assert.Contains(visible, c => c.Id == SharedCeremonyId);
            Assert.Contains(visible, c => c.Id == OtherCouncilCeremonyId);
        }

        #endregion

        #region Naming

        /// <summary>A ceremony needs a name.</summary>
        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("   ")]
        public async Task A_ceremony_with_no_name_is_refused(string name)
        {
            using var harness = AHarness();

            var ceremony = ACeremony(name);

            var response = await harness.Ceremonies.AddCeremonyAsync(ceremony);

            Assert.True(response.IsError);
            Assert.Contains("needs a name", response.Message);
        }

        /// <summary>A ceremony's name is stored trimmed.</summary>
        [Fact]
        public async Task A_ceremonys_name_is_trimmed()
        {
            using var harness = AHarness();

            var ceremony = ACeremony("   Umgidi   ");

            Assert.False((await harness.Ceremonies.AddCeremonyAsync(ceremony)).IsError);

            Assert.Equal("Umgidi", Stored(harness, ceremony.Id).Name);
        }

        /// <summary>
        /// A council cannot list two ceremonies of one name.
        /// </summary>
        [Fact]
        public async Task A_second_ceremony_of_the_same_name_is_refused()
        {
            using var harness = AHarness();

            Assert.False((await harness.Ceremonies.AddCeremonyAsync(ACeremony("Umgidi"))).IsError);

            var response = await harness.Ceremonies.AddCeremonyAsync(ACeremony("Umgidi"));

            Assert.True(response.IsError);
            Assert.Contains("already lists a ceremony of that name", response.Message);
        }

        /// <summary>
        /// A retired ceremony's name is free again.
        /// </summary>
        /// <remarks>
        /// The duplicate check is filtered on the standing, deliberately: a council that
        /// retired a ceremony and wants to start recording it again should not be told its own
        /// retired row is in the way.
        /// </remarks>
        [Fact]
        public async Task A_retired_ceremonys_name_can_be_used_again()
        {
            using var harness = AHarness();

            var first = ACeremony("Umgidi");
            Assert.False((await harness.Ceremonies.AddCeremonyAsync(first)).IsError);
            Assert.False((await harness.Ceremonies.SetCeremonyStandingAsync(first.Id, false)).IsError);

            var second = ACeremony("Umgidi");

            Assert.False((await harness.Ceremonies.AddCeremonyAsync(second)).IsError);
            Assert.NotEqual(first.Id, second.Id);
        }

        /// <summary>
        /// One council's name does not block another's.
        /// </summary>
        [Fact]
        public async Task Another_councils_name_does_not_block_this_councils()
        {
            using var harness = AHarness();

            harness.ConfineTo(CouncilId);

            // The other council already lists "A ceremony of their own".
            var ceremony = ACeremony("A ceremony of their own");

            Assert.False((await harness.Ceremonies.AddCeremonyAsync(ceremony)).IsError);
            Assert.Equal(CouncilId, Stored(harness, ceremony.Id).TraditionalCouncilId);
        }

        /// <summary>An edit cannot take a name another ceremony already has.</summary>
        [Fact]
        public async Task An_edit_cannot_take_another_ceremonys_name()
        {
            using var harness = AHarness();

            var first = ACeremony("Umgidi");
            Assert.False((await harness.Ceremonies.AddCeremonyAsync(first)).IsError);

            var second = ACeremony("Intonjane");
            Assert.False((await harness.Ceremonies.AddCeremonyAsync(second)).IsError);

            second.Name = "Umgidi";

            var response = await harness.Ceremonies.UpdateCeremonyAsync(second);

            Assert.True(response.IsError);
            Assert.Contains("already lists a ceremony of that name", response.Message);
            Assert.Equal("Intonjane", Stored(harness, second.Id).Name);
        }

        /// <summary>An edit keeping its own name is not a duplicate of itself.</summary>
        [Fact]
        public async Task An_edit_keeping_its_own_name_is_allowed()
        {
            using var harness = AHarness();

            var ceremony = ACeremony("Umgidi");
            Assert.False((await harness.Ceremonies.AddCeremonyAsync(ceremony)).IsError);

            ceremony.Description = "The feast at which a young man is welcomed home.";

            Assert.False((await harness.Ceremonies.UpdateCeremonyAsync(ceremony)).IsError);

            var stored = Stored(harness, ceremony.Id);

            Assert.Equal("Umgidi", stored.Name);
            Assert.Equal("The feast at which a young man is welcomed home.", stored.Description);
        }

        /// <summary>A ceremony from the standard list can be renamed.</summary>
        /// <remarks>
        /// A council knows its ceremonies by its own names, and the seeded list is national.
        /// What a system ceremony cannot be is deleted.
        /// </remarks>
        [Fact]
        public async Task A_standard_ceremony_can_be_renamed()
        {
            using var harness = AHarness();

            var ceremony = new CulturalCeremonyTypeViewModel
            {
                Id = SharedCeremonyId,
                Name = "Lebollo la banna",
                DisplayOrder = 10,
            };

            Assert.False((await harness.Ceremonies.UpdateCeremonyAsync(ceremony)).IsError);

            Assert.Equal("Lebollo la banna", Stored(harness, SharedCeremonyId).Name);
        }

        /// <summary>An edit of a ceremony that is not there is refused, not thrown.</summary>
        [Fact]
        public async Task An_edit_of_an_unknown_ceremony_is_refused()
        {
            using var harness = AHarness();

            var ceremony = ACeremony("Umgidi");
            ceremony.Id = Guid.NewGuid();

            var response = await harness.Ceremonies.UpdateCeremonyAsync(ceremony);

            Assert.True(response.IsError);
            Assert.Contains("could not be found", response.Message);
        }

        /// <summary>
        /// A confined clerk cannot rename another council's ceremony.
        /// </summary>
        [Fact]
        public async Task A_confined_clerk_cannot_rename_another_councils_ceremony()
        {
            using var harness = AHarness();

            harness.ConfineTo(CouncilId);

            var ceremony = new CulturalCeremonyTypeViewModel
            {
                Id = OtherCouncilCeremonyId,
                Name = "Renamed by somebody else",
            };

            var response = await harness.Ceremonies.UpdateCeremonyAsync(ceremony);

            Assert.True(response.IsError);
            Assert.Contains("could not be found", response.Message);
            Assert.Equal(
                "A ceremony of their own",
                Stored(harness, OtherCouncilCeremonyId).Name);
        }

        #endregion

        #region Retiring and putting back

        /// <summary>Retiring a ceremony takes it off the event form.</summary>
        [Fact]
        public async Task A_retired_ceremony_is_not_offered()
        {
            using var harness = AHarness();

            var ceremony = ACeremony("Umgidi");
            Assert.False((await harness.Ceremonies.AddCeremonyAsync(ceremony)).IsError);

            Assert.Contains(
                await harness.Ceremonies.GetCeremoniesForSelectAsync(),
                c => c.Id == ceremony.Id);

            Assert.False((await harness.Ceremonies.SetCeremonyStandingAsync(ceremony.Id, false)).IsError);

            Assert.DoesNotContain(
                await harness.Ceremonies.GetCeremoniesForSelectAsync(),
                c => c.Id == ceremony.Id);

            Assert.False(Stored(harness, ceremony.Id).IsActive);
        }

        /// <summary>A retired ceremony is still on the ceremonies screen.</summary>
        /// <remarks>
        /// Retiring is not deleting, and a council has to be able to see what it has retired
        /// in order to put it back.
        /// </remarks>
        [Fact]
        public async Task A_retired_ceremony_is_still_listed_on_its_own_screen()
        {
            using var harness = AHarness();

            var ceremony = ACeremony("Umgidi");
            Assert.False((await harness.Ceremonies.AddCeremonyAsync(ceremony)).IsError);
            Assert.False((await harness.Ceremonies.SetCeremonyStandingAsync(ceremony.Id, false)).IsError);

            var listed = (await harness.Ceremonies.GetAllCeremoniesAsync())
                .Single(c => c.Id == ceremony.Id);

            Assert.False(listed.IsActive);
        }

        /// <summary>A ceremony put back is offered again.</summary>
        [Fact]
        public async Task A_ceremony_put_back_is_offered_again()
        {
            using var harness = AHarness();

            var ceremony = ACeremony("Umgidi");
            Assert.False((await harness.Ceremonies.AddCeremonyAsync(ceremony)).IsError);
            Assert.False((await harness.Ceremonies.SetCeremonyStandingAsync(ceremony.Id, false)).IsError);
            Assert.False((await harness.Ceremonies.SetCeremonyStandingAsync(ceremony.Id, true)).IsError);

            Assert.Contains(
                await harness.Ceremonies.GetCeremoniesForSelectAsync(),
                c => c.Id == ceremony.Id);
        }

        /// <summary>Retiring a ceremony twice is refused.</summary>
        [Fact]
        public async Task Retiring_a_ceremony_twice_is_refused()
        {
            using var harness = AHarness();

            var ceremony = ACeremony("Umgidi");
            Assert.False((await harness.Ceremonies.AddCeremonyAsync(ceremony)).IsError);
            Assert.False((await harness.Ceremonies.SetCeremonyStandingAsync(ceremony.Id, false)).IsError);

            var response = await harness.Ceremonies.SetCeremonyStandingAsync(ceremony.Id, false);

            Assert.True(response.IsError);
            Assert.Contains("already been retired", response.Message);
        }

        /// <summary>
        /// A ceremony cannot be put back onto a name taken in the meantime.
        /// </summary>
        /// <remarks>
        /// The unique index would refuse this at the save with an exception the clerk cannot
        /// read. Checked in the service so the refusal names the problem.
        /// </remarks>
        [Fact]
        public async Task A_ceremony_cannot_be_put_back_onto_a_taken_name()
        {
            using var harness = AHarness();

            var first = ACeremony("Umgidi");
            Assert.False((await harness.Ceremonies.AddCeremonyAsync(first)).IsError);
            Assert.False((await harness.Ceremonies.SetCeremonyStandingAsync(first.Id, false)).IsError);

            var second = ACeremony("Umgidi");
            Assert.False((await harness.Ceremonies.AddCeremonyAsync(second)).IsError);

            var response = await harness.Ceremonies.SetCeremonyStandingAsync(first.Id, true);

            Assert.True(response.IsError);
            Assert.Contains("Rename one of them", response.Message);
            Assert.False(Stored(harness, first.Id).IsActive);
        }

        /// <summary>
        /// An edit cannot retire a ceremony as a side effect of correcting its spelling.
        /// </summary>
        [Fact]
        public async Task The_edit_leaves_the_standing_alone()
        {
            using var harness = AHarness();

            var ceremony = ACeremony("Umgidi");
            Assert.False((await harness.Ceremonies.AddCeremonyAsync(ceremony)).IsError);

            ceremony.IsActive = false;
            ceremony.Name = "Umgidi wekhaya";

            Assert.False((await harness.Ceremonies.UpdateCeremonyAsync(ceremony)).IsError);

            var stored = Stored(harness, ceremony.Id);

            Assert.True(stored.IsActive);
            Assert.Equal("Umgidi wekhaya", stored.Name);
        }

        /// <summary>Changing the standing of a ceremony that is not there is refused.</summary>
        [Fact]
        public async Task Retiring_an_unknown_ceremony_is_refused()
        {
            using var harness = AHarness();

            var response = await harness.Ceremonies.SetCeremonyStandingAsync(Guid.NewGuid(), false);

            Assert.True(response.IsError);
            Assert.Contains("could not be found", response.Message);
        }

        #endregion

        #region Removing

        /// <summary>A ceremony nobody has used can be removed.</summary>
        [Fact]
        public async Task An_unused_ceremony_can_be_removed()
        {
            using var harness = AHarness();

            var ceremony = ACeremony("Added by mistake");
            Assert.False((await harness.Ceremonies.AddCeremonyAsync(ceremony)).IsError);

            Assert.False((await harness.Ceremonies.DeleteCeremonyAsync(ceremony.Id)).IsError);

            Assert.Empty(harness.Context.Set<CulturalCeremonyType>()
                .IgnoreQueryFilters()
                .Where(c => c.Id == ceremony.Id)
                .ToList());
        }

        /// <summary>
        /// A ceremony from the standard list cannot be removed.
        /// </summary>
        [Fact]
        public async Task A_standard_ceremony_cannot_be_removed()
        {
            using var harness = AHarness();

            var response = await harness.Ceremonies.DeleteCeremonyAsync(SharedCeremonyId);

            Assert.True(response.IsError);
            Assert.Contains("part of the standard list", response.Message);
            Assert.NotNull(Stored(harness, SharedCeremonyId));
        }

        /// <summary>
        /// A confined clerk cannot remove a ceremony shared with the other councils.
        /// </summary>
        [Fact]
        public async Task A_confined_clerk_cannot_remove_a_shared_ceremony()
        {
            using var harness = AHarness();

            var shared = ACeremony("Shared by an administrator");
            Assert.False((await harness.Ceremonies.AddCeremonyAsync(shared)).IsError);
            Assert.Null(Stored(harness, shared.Id).TraditionalCouncilId);

            harness.ConfineTo(CouncilId);

            var response = await harness.Ceremonies.DeleteCeremonyAsync(shared.Id);

            Assert.True(response.IsError);
            Assert.Contains("shared with every council", response.Message);
            Assert.NotNull(Stored(harness, shared.Id));
        }

        /// <summary>
        /// A confined clerk cannot retire a ceremony shared with the other councils.
        /// </summary>
        /// <remarks>
        /// <para>
        /// Found by driving the screens, and the reason the rule is one rule. The clerk
        /// confined to one council retired a shared ceremony and it left every other council's
        /// event form as well - a change to one council's list silently made for all of them.
        /// The delete path had a guard and this one did not, and worse, the delete path's own
        /// refusal told the clerk to retire it instead.
        /// </para>
        /// <para>
        /// A council that does not hold a shared ceremony has to ask an administrator, or add
        /// its own. Per-council retirement of a shared row would need a row per council to
        /// record it, which is a feature rather than a fix.
        /// </para>
        /// </remarks>
        [Fact]
        public async Task A_confined_clerk_cannot_retire_a_shared_ceremony()
        {
            using var harness = AHarness();

            harness.ConfineTo(CouncilId);

            var response = await harness.Ceremonies.SetCeremonyStandingAsync(
                SharedCeremonyId, false);

            Assert.True(response.IsError);
            Assert.Contains("shared with every council", response.Message);
            Assert.True(Stored(harness, SharedCeremonyId).IsActive);
        }

        /// <summary>
        /// A confined clerk cannot rename a ceremony shared with the other councils.
        /// </summary>
        /// <remarks>
        /// The same hole as retiring, by the same route: a shared row renamed from one
        /// council's screen is renamed on every council's event form.
        /// </remarks>
        [Fact]
        public async Task A_confined_clerk_cannot_rename_a_shared_ceremony()
        {
            using var harness = AHarness();

            harness.ConfineTo(CouncilId);

            var response = await harness.Ceremonies.UpdateCeremonyAsync(
                new CulturalCeremonyTypeViewModel
                {
                    Id = SharedCeremonyId,
                    Name = "Renamed for everybody",
                    DisplayOrder = 10,
                });

            Assert.True(response.IsError);
            Assert.Contains("shared with every council", response.Message);
            Assert.Equal(
                "Initiation (Ulwaluko / Lebollo)",
                Stored(harness, SharedCeremonyId).Name);
        }

        /// <summary>
        /// A confined clerk can still retire and rename a ceremony of their own.
        /// </summary>
        /// <remarks>
        /// The companion to the two above: the rule is about shared rows, not about confined
        /// users. A council curating its own ceremonies is the whole point of the table, and
        /// the fix for the shared-row hole must not have taken that away.
        /// </remarks>
        [Fact]
        public async Task A_confined_clerk_can_manage_their_own_ceremony()
        {
            using var harness = AHarness();

            harness.ConfineTo(CouncilId);

            var ours = ACeremony("Mokete wa rona");
            Assert.False((await harness.Ceremonies.AddCeremonyAsync(ours)).IsError);

            ours.Name = "Mokete wa rona wa selemo";
            Assert.False((await harness.Ceremonies.UpdateCeremonyAsync(ours)).IsError);
            Assert.False((await harness.Ceremonies.SetCeremonyStandingAsync(ours.Id, false)).IsError);
            Assert.False((await harness.Ceremonies.SetCeremonyStandingAsync(ours.Id, true)).IsError);
            Assert.False((await harness.Ceremonies.DeleteCeremonyAsync(ours.Id)).IsError);

            Assert.Empty(harness.Context.Set<CulturalCeremonyType>()
                .IgnoreQueryFilters()
                .Where(c => c.Id == ours.Id)
                .ToList());
        }

        /// <summary>
        /// The screen is told which ceremonies this user may change.
        /// </summary>
        /// <remarks>
        /// So the buttons are not drawn where they cannot work. Asserted because the view
        /// reads it: a screen that offers an operation the service refuses is how a clerk
        /// comes to believe a change was made.
        /// </remarks>
        [Fact]
        public async Task The_list_says_which_ceremonies_this_user_may_change()
        {
            using var harness = AHarness();

            harness.ConfineTo(CouncilId);

            var ours = ACeremony("Mokete wa rona");
            Assert.False((await harness.Ceremonies.AddCeremonyAsync(ours)).IsError);

            var listed = (await harness.Ceremonies.GetAllCeremoniesAsync()).ToList();

            Assert.False(listed.Single(c => c.Id == SharedCeremonyId).CanManage);
            Assert.True(listed.Single(c => c.Id == ours.Id).CanManage);
        }

        /// <summary>
        /// An administrator may change the shared list, because it is theirs to administer.
        /// </summary>
        [Fact]
        public async Task An_administrator_may_change_the_shared_list()
        {
            using var harness = AHarness();

            var listed = (await harness.Ceremonies.GetAllCeremoniesAsync()).ToList();

            Assert.True(listed.Single(c => c.Id == SharedCeremonyId).CanManage);

            Assert.False((await harness.Ceremonies.SetCeremonyStandingAsync(
                SharedCeremonyId, false)).IsError);

            Assert.False(Stored(harness, SharedCeremonyId).IsActive);
        }

        /// <summary>
        /// A ceremony an event names cannot be removed, and the refusal says how many.
        /// </summary>
        [Fact]
        public async Task A_ceremony_an_event_names_cannot_be_removed()
        {
            using var harness = AHarness();

            harness.ConfineTo(CouncilId);

            var ceremony = ACeremony("Letsema (Communal Work Party)");
            Assert.False((await harness.Ceremonies.AddCeremonyAsync(ceremony)).IsError);

            var culturalEvent = AnEventUnder(ceremony.Id);
            Assert.False((await harness.Events.AddCulturalEventAsync(culturalEvent)).IsError);

            var response = await harness.Ceremonies.DeleteCeremonyAsync(ceremony.Id);

            Assert.True(response.IsError);
            Assert.Contains("1 event(s) name that ceremony", response.Message);
            Assert.NotNull(Stored(harness, ceremony.Id));
        }

        /// <summary>
        /// A confined clerk cannot remove another council's ceremony.
        /// </summary>
        [Fact]
        public async Task A_confined_clerk_cannot_remove_another_councils_ceremony()
        {
            using var harness = AHarness();

            harness.ConfineTo(CouncilId);

            var response = await harness.Ceremonies.DeleteCeremonyAsync(OtherCouncilCeremonyId);

            Assert.True(response.IsError);
            Assert.Contains("could not be found", response.Message);
            Assert.NotNull(Stored(harness, OtherCouncilCeremonyId));
        }

        /// <summary>Removing a ceremony that is not there is refused, not thrown.</summary>
        [Fact]
        public async Task Removing_an_unknown_ceremony_is_refused()
        {
            using var harness = AHarness();

            var response = await harness.Ceremonies.DeleteCeremonyAsync(Guid.NewGuid());

            Assert.True(response.IsError);
            Assert.Contains("could not be found", response.Message);
        }

        #endregion

        #region The list itself

        /// <summary>
        /// The ceremonies are listed in the order a council reads them, not alphabetically.
        /// </summary>
        [Fact]
        public async Task The_ceremonies_are_listed_in_their_own_order()
        {
            using var harness = AHarness();

            var late = ACeremony("Aardvark ceremony");
            late.DisplayOrder = 900;
            Assert.False((await harness.Ceremonies.AddCeremonyAsync(late)).IsError);

            var early = ACeremony("Zebra ceremony");
            early.DisplayOrder = 1;
            Assert.False((await harness.Ceremonies.AddCeremonyAsync(early)).IsError);

            var listed = (await harness.Ceremonies.GetAllCeremoniesAsync()).ToList();

            Assert.True(
                listed.FindIndex(c => c.Id == early.Id) < listed.FindIndex(c => c.Id == late.Id),
                "A ceremony with a lower display order is listed first.");
        }

        /// <summary>
        /// The screen counts the events naming each ceremony.
        /// </summary>
        /// <remarks>
        /// So that "this cannot be removed" is never a bare refusal. The schools register had
        /// three chips that compared a string to an enum and read zero on every load, which is
        /// why a count on a screen is now something to assert rather than to glance at.
        /// </remarks>
        [Fact]
        public async Task The_list_counts_the_events_naming_each_ceremony()
        {
            using var harness = AHarness();

            harness.ConfineTo(CouncilId);

            var ceremony = ACeremony("Letsema (Communal Work Party)");
            Assert.False((await harness.Ceremonies.AddCeremonyAsync(ceremony)).IsError);

            Assert.False((await harness.Events.AddCulturalEventAsync(
                AnEventUnder(ceremony.Id, "Letsema 2027"))).IsError);
            Assert.False((await harness.Events.AddCulturalEventAsync(
                AnEventUnder(ceremony.Id, "Letsema 2028"))).IsError);

            var listed = (await harness.Ceremonies.GetAllCeremoniesAsync())
                .Single(c => c.Id == ceremony.Id);

            Assert.Equal(2, listed.EventCount);
        }

        /// <summary>A new ceremony records who added it and when.</summary>
        [Fact]
        public async Task A_new_ceremony_records_who_added_it()
        {
            using var harness = AHarness("lerato@council.test");

            var ceremony = ACeremony("Umgidi");

            Assert.False((await harness.Ceremonies.AddCeremonyAsync(ceremony)).IsError);

            var stored = Stored(harness, ceremony.Id);

            Assert.Equal("lerato@council.test", stored.CreatedBy);
            Assert.Equal("lerato@council.test", stored.ModifiedBy);
            Assert.NotEqual(default, stored.CreatedOn);
        }

        /// <summary>An edit records who made it, and leaves the registration alone.</summary>
        [Fact]
        public async Task An_edit_records_who_made_it()
        {
            using var harness = AHarness("lerato@council.test");

            var ceremony = ACeremony("Umgidi");
            Assert.False((await harness.Ceremonies.AddCeremonyAsync(ceremony)).IsError);

            var created = Stored(harness, ceremony.Id).CreatedOn;

            ceremony.Description = "Corrected.";

            Assert.False((await harness.Ceremonies.UpdateCeremonyAsync(ceremony)).IsError);

            var stored = Stored(harness, ceremony.Id);

            Assert.Equal("lerato@council.test", stored.ModifiedBy);
            Assert.Equal(created, stored.CreatedOn);
        }

        #endregion

        #region Helpers

        /// <summary>
        /// A harness with two councils, their villages, a headsman and two ceremonies - one
        /// shared with every council, one belonging to the other council.
        /// </summary>
        /// <param name="signedInUser">The signed-in user, for the audit columns.</param>
        private static ServiceHarness AHarness(string signedInUser = "clerk@council.test")
        {
            var harness = new ServiceHarness(signedInUser);

            harness.GivenAMunicipality();
            harness.GivenACouncil(CouncilId, "Bakoena Traditional Council");
            harness.GivenACouncil(OtherCouncilId, "Batlokoa Traditional Council");
            harness.GivenAVillage(VillageId, "Tholang", CouncilId);
            harness.GivenAVillage(OtherVillageId, "Elsewhere", OtherCouncilId);
            harness.GivenAChief(ChiefId, "Kgosi Mopeli");
            harness.GivenAHeadman(HeadsmanId, "Letsie", ChiefId);

            harness.GivenACeremonyType(
                SharedCeremonyId, "Initiation (Ulwaluko / Lebollo)", isSystem: true);
            harness.GivenACeremonyType(
                OtherCouncilCeremonyId, "A ceremony of their own", OtherCouncilId);

            return harness;
        }

        /// <summary>A ceremony with the fields the form posts.</summary>
        /// <param name="name">The ceremony's name.</param>
        private static CulturalCeremonyTypeViewModel ACeremony(string name)
            => new()
            {
                Name = name,
                Description = "What this ceremony is.",
                DisplayOrder = 500,
            };

        /// <summary>An event of the given kind, in a village of the first council.</summary>
        /// <param name="ceremonyTypeId">The kind of ceremony.</param>
        /// <param name="name">The event's name.</param>
        private static CulturalEventViewModel AnEventUnder(
            Guid ceremonyTypeId, string name = "Letsema 2027")
            => new()
            {
                Name = name,
                Description = "A communal work party.",
                StartDate = DateTime.UtcNow.Date.AddDays(30),
                EndDate = DateTime.UtcNow.Date.AddDays(31),
                CeremonyTypeId = ceremonyTypeId,
                HeadsmanId = HeadsmanId,
                VillageId = VillageId,
            };

        /// <summary>
        /// Reads a ceremony back past both filters, which is where the council column is.
        /// </summary>
        /// <param name="harness">The harness.</param>
        /// <param name="id">The ceremony.</param>
        private static CulturalCeremonyType Stored(ServiceHarness harness, Guid id)
            => harness.Context.Set<CulturalCeremonyType>()
                .IgnoreQueryFilters()
                .AsNoTracking()
                .Single(c => c.Id == id);

        #endregion
    }
}
