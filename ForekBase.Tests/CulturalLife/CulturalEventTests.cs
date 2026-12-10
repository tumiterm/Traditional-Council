// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Purpose:         The ceremonies a village holds

#region Usings
using ForekBase.Domain.Entities.Enums;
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
    /// Covers the cultural events register: the ceremonies a village holds, who organises
    /// them, and where they stand.
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>Where this entity was before.</b> <c>CulturalEvent</c> had an optional village and
    /// no council at all, so every traditional council in a tenant read every other council's
    /// ceremonies. Registering an event without an end date threw
    /// <see cref="InvalidOperationException"/> out of the service, because the optional
    /// <c>EndDate</c> was read as <c>EndDate.Value</c> before the try block. The update mapped
    /// the stored row onto the incoming form - the arguments the wrong way round - so nothing
    /// typed was written; six fields were then copied from a second view model bound off the
    /// same form, and the other ten could not be corrected at all while the screen reported
    /// "Successfully Updated". The delete called the repository's soft-delete path, whose
    /// assignment is commented out, so it reported success and the event came back on the next
    /// page load. There was no delete action on the web to call it from in any case.
    /// </para>
    /// <para>
    /// <b>The rule these tests hold to.</b> An event is held in a village, that village's
    /// council owns it, and the council is derived from the village centrally - so no form,
    /// view model or service names it. Its status is its own operation.
    /// </para>
    /// <para>
    /// The read paths are not asserted through the service. They map, the AutoMapper profiles
    /// live in <c>ForekBase.Web</c>, and this project does not reference it - so a mapping
    /// service returns empty from inside its own catch and an assertion on the register would
    /// pass whatever the filter did. Visibility is asserted on the context, which is where the
    /// query filter actually is, and the register itself is checked over HTTP.
    /// </para>
    /// </remarks>
    public class CulturalEventTests
    {
        private static readonly Guid CouncilId = Guid.Parse("33333333-3333-3333-3333-333333333333");
        private static readonly Guid OtherCouncilId = Guid.Parse("44444444-4444-4444-4444-444444444444");
        private static readonly Guid VillageId = Guid.Parse("55555555-5555-5555-5555-5555555555e1");
        private static readonly Guid OtherVillageId = Guid.Parse("55555555-5555-5555-5555-5555555555e2");
        private static readonly Guid SecondVillageId = Guid.Parse("55555555-5555-5555-5555-5555555555e3");
        private static readonly Guid ChiefId = Guid.Parse("77777777-7777-7777-7777-7777777777e1");
        private static readonly Guid HeadsmanId = Guid.Parse("77777777-7777-7777-7777-7777777777e2");

        /// <summary>A ceremony shared with every council, as the standard list is.</summary>
        private static readonly Guid CeremonyId = Guid.Parse("88888888-8888-8888-8888-8888888888e1");

        /// <summary>A second shared ceremony, for asserting that an edit can change it.</summary>
        private static readonly Guid SecondCeremonyId = Guid.Parse("88888888-8888-8888-8888-8888888888e2");

        /// <summary>A ceremony belonging to the other council, which this one cannot use.</summary>
        private static readonly Guid OtherCouncilCeremonyId = Guid.Parse("88888888-8888-8888-8888-8888888888e3");

        /// <summary>A ceremony this council has retired.</summary>
        private static readonly Guid RetiredCeremonyId = Guid.Parse("88888888-8888-8888-8888-8888888888e4");

        #region The council an event belongs to

        /// <summary>
        /// An event takes its village's council, and nothing in any form, view model or
        /// service names it.
        /// </summary>
        [Fact]
        public async Task An_events_council_is_stamped_from_its_village()
        {
            using var harness = AHarness();

            var culturalEvent = AnEvent(VillageId);

            Assert.False((await harness.Events.AddCulturalEventAsync(culturalEvent)).IsError);

            Assert.Equal(
                CouncilId,
                Stored(harness, culturalEvent.Id).TraditionalCouncilId);
        }

        /// <summary>
        /// Moving an event to a village of another council re-derives the council, which is
        /// the same fact stated for an update rather than an insert.
        /// </summary>
        [Fact]
        public async Task Moving_an_event_to_another_villages_council_re_derives_the_council()
        {
            using var harness = AHarness();

            var culturalEvent = AnEvent(VillageId);
            Assert.False((await harness.Events.AddCulturalEventAsync(culturalEvent)).IsError);

            culturalEvent.VillageId = OtherVillageId;
            Assert.False((await harness.Events.UpdateCulturalEventAsync(culturalEvent)).IsError);

            var stored = Stored(harness, culturalEvent.Id);

            Assert.Equal(OtherCouncilId, stored.TraditionalCouncilId);
            Assert.Equal(OtherVillageId, stored.VillageId);
        }

        /// <summary>
        /// A clerk confined to one council cannot register an event in another council's
        /// village, and is told why in terms they can act on.
        /// </summary>
        [Fact]
        public async Task A_confined_clerk_cannot_register_an_event_in_another_councils_village()
        {
            using var harness = AHarness();
            harness.ConfineTo(CouncilId);

            var response = await harness.Events.AddCulturalEventAsync(AnEvent(OtherVillageId));

            Assert.True(response.IsError);
            Assert.Contains("could not be found", response.Message);

            using (harness.SuppressCouncilFiltering())
            {
                Assert.Empty(harness.Context.CulturalEvents.IgnoreQueryFilters()
                    .Where(e => e.VillageId == OtherVillageId));
            }
        }

        /// <summary>
        /// The write guard holds without any service in the way.
        /// </summary>
        /// <remarks>
        /// The service refuses first, and refuses with a message somebody can read - but the
        /// guard that actually holds is <c>RefuseCouncilEscape</c> at the save, because EF Core
        /// does not apply query filters to inserts. This asserts the half that cannot be
        /// bypassed by writing a new caller.
        /// </remarks>
        [Fact]
        public void The_context_refuses_an_event_written_outside_the_signed_in_council()
        {
            using var harness = AHarness();
            harness.ConfineTo(CouncilId);

            harness.Context.Add(new CulturalEvent
            {
                Id = Guid.NewGuid(),
                Name = "Someone else's Memelo",
                Description = "Written straight at the context.",
                StartDate = DateTime.UtcNow.Date.AddDays(7),
                HeadsmanId = HeadsmanId,
                VillageId = OtherVillageId,
                Notes = "-",
            });

            var error = Assert.Throws<InvalidOperationException>(() => harness.Context.SaveChanges());

            Assert.Contains("Cannot write a CulturalEvent", error.Message);
        }

        /// <summary>
        /// A confined clerk reads their own council's ceremonies and no others.
        /// </summary>
        [Fact]
        public async Task A_confined_clerk_sees_only_their_own_councils_events()
        {
            using var harness = AHarness();

            var ours = AnEvent(VillageId, "Mkhehlo at Tholang");
            var theirs = AnEvent(OtherVillageId, "Mkhehlo at Elsewhere");

            Assert.False((await harness.Events.AddCulturalEventAsync(ours)).IsError);
            Assert.False((await harness.Events.AddCulturalEventAsync(theirs)).IsError);

            harness.ConfineTo(CouncilId);

            var visible = harness.Context.CulturalEvents.AsNoTracking().Select(e => e.Id).ToList();

            Assert.Contains(ours.Id, visible);
            Assert.DoesNotContain(theirs.Id, visible);
        }

        /// <summary>
        /// An administrator who is confined to no council reads every council's ceremonies.
        /// </summary>
        [Fact]
        public async Task An_unconfined_administrator_sees_every_councils_events()
        {
            using var harness = AHarness();

            var ours = AnEvent(VillageId, "Mkhehlo at Tholang");
            var theirs = AnEvent(OtherVillageId, "Mkhehlo at Elsewhere");

            Assert.False((await harness.Events.AddCulturalEventAsync(ours)).IsError);
            Assert.False((await harness.Events.AddCulturalEventAsync(theirs)).IsError);

            harness.Unconfine();

            var visible = harness.Context.CulturalEvents.AsNoTracking().Select(e => e.Id).ToList();

            Assert.Contains(ours.Id, visible);
            Assert.Contains(theirs.Id, visible);
        }

        #endregion

        #region Registering one

        /// <summary>An event needs a name.</summary>
        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("   ")]
        public async Task An_event_with_no_name_is_refused(string name)
        {
            using var harness = AHarness();

            var culturalEvent = AnEvent(VillageId);
            culturalEvent.Name = name;

            var response = await harness.Events.AddCulturalEventAsync(culturalEvent);

            Assert.True(response.IsError);
            Assert.Contains("needs a name", response.Message);
        }

        /// <summary>
        /// An event needs a village, because the council it belongs to is derived from it.
        /// </summary>
        [Fact]
        public async Task An_event_with_no_village_is_refused()
        {
            using var harness = AHarness();

            var culturalEvent = AnEvent(Guid.Empty);

            var response = await harness.Events.AddCulturalEventAsync(culturalEvent);

            Assert.True(response.IsError);
            Assert.Contains("village", response.Message);
        }

        /// <summary>An event is organised by a headsman on the register.</summary>
        [Fact]
        public async Task An_event_with_an_unknown_headsman_is_refused()
        {
            using var harness = AHarness();

            var culturalEvent = AnEvent(VillageId);
            culturalEvent.HeadsmanId = Guid.NewGuid();

            var response = await harness.Events.AddCulturalEventAsync(culturalEvent);

            Assert.True(response.IsError);
            Assert.Contains("headsman", response.Message);
        }

        /// <summary>
        /// A one-day ceremony with no stated end is the ordinary case, and it used to throw.
        /// </summary>
        /// <remarks>
        /// <c>ValidateEventDates</c> was handed <c>culturalEventViewModel.EndDate.Value</c>
        /// from outside the try block, so an optional field with nothing in it produced an
        /// unhandled <see cref="InvalidOperationException"/> rather than a registered event.
        /// </remarks>
        [Fact]
        public async Task An_event_with_no_end_date_is_registered()
        {
            using var harness = AHarness();

            var culturalEvent = AnEvent(VillageId);
            culturalEvent.EndDate = null;

            var response = await harness.Events.AddCulturalEventAsync(culturalEvent);

            Assert.False(response.IsError);
            Assert.Null(Stored(harness, culturalEvent.Id).EndDate);
        }

        /// <summary>An event cannot end before it starts.</summary>
        [Fact]
        public async Task An_event_that_ends_before_it_starts_is_refused()
        {
            using var harness = AHarness();

            var culturalEvent = AnEvent(VillageId);
            culturalEvent.StartDate = DateTime.UtcNow.Date.AddDays(20);
            culturalEvent.EndDate = DateTime.UtcNow.Date.AddDays(10);

            var response = await harness.Events.AddCulturalEventAsync(culturalEvent);

            Assert.True(response.IsError);
            Assert.Contains("after the end date", response.Message);
        }

        /// <summary>An event cannot run for more than a month.</summary>
        [Fact]
        public async Task An_event_longer_than_thirty_days_is_refused()
        {
            using var harness = AHarness();

            var culturalEvent = AnEvent(VillageId);
            culturalEvent.StartDate = DateTime.UtcNow.Date.AddDays(1);
            culturalEvent.EndDate = DateTime.UtcNow.Date.AddDays(40);

            var response = await harness.Events.AddCulturalEventAsync(culturalEvent);

            Assert.True(response.IsError);
            Assert.Contains("30 days", response.Message);
        }

        /// <summary>An event being scheduled has not already finished.</summary>
        [Fact]
        public async Task An_event_that_has_already_ended_is_refused()
        {
            using var harness = AHarness();

            var culturalEvent = AnEvent(VillageId);
            culturalEvent.StartDate = DateTime.UtcNow.Date.AddDays(-20);
            culturalEvent.EndDate = DateTime.UtcNow.Date.AddDays(-10);

            var response = await harness.Events.AddCulturalEventAsync(culturalEvent);

            Assert.True(response.IsError);
            Assert.Contains("in the past", response.Message);
        }

        /// <summary>
        /// A newly registered event is scheduled, whatever status the form posted.
        /// </summary>
        [Fact]
        public async Task A_new_event_is_scheduled_whatever_the_form_posted()
        {
            using var harness = AHarness();

            var culturalEvent = AnEvent(VillageId);
            culturalEvent.Status = eEventStatus.Cancelled;

            Assert.False((await harness.Events.AddCulturalEventAsync(culturalEvent)).IsError);

            Assert.Equal(eEventStatus.Scheduled, Stored(harness, culturalEvent.Id).Status);
        }

        /// <summary>
        /// The same ceremony cannot be held twice in one village at the same time.
        /// </summary>
        [Fact]
        public async Task The_same_event_twice_in_one_village_over_the_same_dates_is_refused()
        {
            using var harness = AHarness();

            Assert.False((await harness.Events.AddCulturalEventAsync(AnEvent(VillageId))).IsError);

            var response = await harness.Events.AddCulturalEventAsync(AnEvent(VillageId));

            Assert.True(response.IsError);
            Assert.Contains("already has an event of this name", response.Message);
        }

        /// <summary>
        /// A ceremony recurs. The same name at another time of year is an ordinary entry, and
        /// the old check - <c>Name == name</c> across the whole register - refused it.
        /// </summary>
        [Fact]
        public async Task The_same_event_in_one_village_at_another_time_is_allowed()
        {
            using var harness = AHarness();

            Assert.False((await harness.Events.AddCulturalEventAsync(AnEvent(VillageId))).IsError);

            var nextSeason = AnEvent(VillageId);
            nextSeason.StartDate = DateTime.UtcNow.Date.AddDays(200);
            nextSeason.EndDate = DateTime.UtcNow.Date.AddDays(203);

            Assert.False((await harness.Events.AddCulturalEventAsync(nextSeason)).IsError);
        }

        /// <summary>
        /// The same ceremony in another village is an ordinary entry too, and the old check
        /// let one village's entry block every other village's.
        /// </summary>
        [Fact]
        public async Task The_same_event_in_another_village_is_allowed()
        {
            using var harness = AHarness();

            Assert.False((await harness.Events.AddCulturalEventAsync(AnEvent(VillageId))).IsError);
            Assert.False((await harness.Events.AddCulturalEventAsync(AnEvent(SecondVillageId))).IsError);
        }

        /// <summary>
        /// A withdrawn event releases its name, so a village can re-enter a ceremony it
        /// cancelled by mistake.
        /// </summary>
        [Fact]
        public async Task A_withdrawn_event_releases_its_name()
        {
            using var harness = AHarness();

            var first = AnEvent(VillageId);
            Assert.False((await harness.Events.AddCulturalEventAsync(first)).IsError);
            Assert.False((await harness.Events.DeleteCulturalEventAsync(first)).IsError);

            Assert.False((await harness.Events.AddCulturalEventAsync(AnEvent(VillageId))).IsError);
        }

        #endregion

        #region Editing one

        /// <summary>
        /// The edit writes every field it is given, which is the defect this slice exists to
        /// fix.
        /// </summary>
        /// <remarks>
        /// <c>_mapper.Map(existingEvent, culturalEventViewModel)</c> copied the stored row onto
        /// the incoming form and left the entity untouched. Six fields were then assigned from
        /// a second view model; these ten were not among them, so they could not be corrected
        /// at all - while the screen said the event had been updated.
        /// </remarks>
        [Fact]
        public async Task The_edit_writes_the_fields_the_old_one_silently_discarded()
        {
            using var harness = AHarness();

            var culturalEvent = AnEvent(VillageId);
            Assert.False((await harness.Events.AddCulturalEventAsync(culturalEvent)).IsError);

            culturalEvent.CeremonyTypeId = SecondCeremonyId;
            culturalEvent.TribeName = eTribes.Zulu;
            culturalEvent.Audience = eTargetAudience.Elders;
            culturalEvent.Significance = eCulturalSignificance.Low;
            culturalEvent.Notes = "Moved to the great place.";
            culturalEvent.VillageId = SecondVillageId;
            culturalEvent.Description = "A corrected description.";
            culturalEvent.ResourceLink = "https://example.test/poster.pdf";

            Assert.False((await harness.Events.UpdateCulturalEventAsync(culturalEvent)).IsError);

            var stored = Stored(harness, culturalEvent.Id);

            Assert.Equal(SecondCeremonyId, stored.CeremonyTypeId);
            Assert.Equal(eTribes.Zulu, stored.TribeName);
            Assert.Equal(eTargetAudience.Elders, stored.Audience);
            Assert.Equal(eCulturalSignificance.Low, stored.Significance);
            Assert.Equal("Moved to the great place.", stored.Notes);
            Assert.Equal(SecondVillageId, stored.VillageId);
            Assert.Equal("A corrected description.", stored.Description);
            Assert.Equal("https://example.test/poster.pdf", stored.ResourceLink);
        }

        /// <summary>
        /// An edit does not move the event's status, however the form was filled in.
        /// </summary>
        /// <remarks>
        /// The old update copied a status off a second view model bound from the same form, so
        /// correcting an event's notes could cancel it.
        /// </remarks>
        [Fact]
        public async Task The_edit_leaves_the_status_where_it_was()
        {
            using var harness = AHarness();

            var culturalEvent = AnEvent(VillageId);
            Assert.False((await harness.Events.AddCulturalEventAsync(culturalEvent)).IsError);

            Assert.False((await harness.Events.SetEventStatusAsync(
                culturalEvent.Id,
                eEventStatus.Postponed)).IsError);

            culturalEvent.Status = eEventStatus.Cancelled;
            culturalEvent.Notes = "A note.";

            Assert.False((await harness.Events.UpdateCulturalEventAsync(culturalEvent)).IsError);

            Assert.Equal(eEventStatus.Postponed, Stored(harness, culturalEvent.Id).Status);
        }

        /// <summary>An edit of an event that is not there is refused, not thrown.</summary>
        [Fact]
        public async Task An_edit_of_an_unknown_event_is_refused()
        {
            using var harness = AHarness();

            var culturalEvent = AnEvent(VillageId);
            culturalEvent.Id = Guid.NewGuid();

            var response = await harness.Events.UpdateCulturalEventAsync(culturalEvent);

            Assert.True(response.IsError);
            Assert.Contains("could not be found", response.Message);
        }

        #region The kind of ceremony

        /// <summary>
        /// An event cannot be registered without a kind of ceremony.
        /// </summary>
        /// <remarks>
        /// This could not be asserted while the ceremony was an enum: the default member was a
        /// real ceremony - Initiation - so a form that posted nothing registered an initiation.
        /// </remarks>
        [Fact]
        public async Task An_event_with_no_kind_of_ceremony_is_refused()
        {
            using var harness = AHarness();

            var culturalEvent = AnEvent(VillageId);
            culturalEvent.CeremonyTypeId = Guid.Empty;

            var response = await harness.Events.AddCulturalEventAsync(culturalEvent);

            Assert.True(response.IsError);
            Assert.Contains("kind of ceremony could not be found", response.Message);
            Assert.Empty(harness.Context.CulturalEvents.IgnoreQueryFilters().ToList());
        }

        /// <summary>
        /// An event cannot name a kind of ceremony that does not exist.
        /// </summary>
        [Fact]
        public async Task An_event_naming_an_unknown_ceremony_is_refused()
        {
            using var harness = AHarness();

            var culturalEvent = AnEvent(VillageId);
            culturalEvent.CeremonyTypeId = Guid.NewGuid();

            var response = await harness.Events.AddCulturalEventAsync(culturalEvent);

            Assert.True(response.IsError);
            Assert.Contains("kind of ceremony could not be found", response.Message);
        }

        /// <summary>
        /// A confined clerk cannot register an event under another council's ceremony.
        /// </summary>
        /// <remarks>
        /// The shared list is everybody's, but a ceremony a council added itself is that
        /// council's: this is the half of the shared-when-null arrangement that is easy to get
        /// wrong, because the row exists and the lookup succeeds unless the filter is applied.
        /// </remarks>
        [Fact]
        public async Task A_confined_clerk_cannot_use_another_councils_ceremony()
        {
            using var harness = AHarness();

            harness.ConfineTo(CouncilId);

            var culturalEvent = AnEvent(VillageId);
            culturalEvent.CeremonyTypeId = OtherCouncilCeremonyId;

            var response = await harness.Events.AddCulturalEventAsync(culturalEvent);

            Assert.True(response.IsError);
            Assert.Contains("kind of ceremony could not be found", response.Message);
            Assert.Empty(harness.Context.CulturalEvents.IgnoreQueryFilters().ToList());
        }

        /// <summary>
        /// An event cannot be registered under a ceremony the council has retired.
        /// </summary>
        [Fact]
        public async Task An_event_cannot_be_registered_under_a_retired_ceremony()
        {
            using var harness = AHarness();

            var culturalEvent = AnEvent(VillageId);
            culturalEvent.CeremonyTypeId = RetiredCeremonyId;

            var response = await harness.Events.AddCulturalEventAsync(culturalEvent);

            Assert.True(response.IsError);
            Assert.Contains("kind of ceremony could not be found", response.Message);
        }

        /// <summary>
        /// An event already naming a retired ceremony can still be corrected.
        /// </summary>
        /// <remarks>
        /// The point of retiring a ceremony rather than deleting it. A council that retires
        /// Moshoeshoe Day has not said the gathering it held last year never happened, and a
        /// clerk fixing that event's end date should not be made to call it something else.
        /// </remarks>
        [Fact]
        public async Task An_event_keeping_its_retired_ceremony_can_still_be_corrected()
        {
            using var harness = AHarness();

            // Registered while the ceremony was still in use.
            harness.GivenACeremonyStanding(RetiredCeremonyId, isActive: true);

            var culturalEvent = AnEvent(VillageId);
            culturalEvent.CeremonyTypeId = RetiredCeremonyId;
            Assert.False((await harness.Events.AddCulturalEventAsync(culturalEvent)).IsError);

            harness.GivenACeremonyStanding(RetiredCeremonyId, isActive: false);

            culturalEvent.Notes = "The elders asked for an earlier start.";

            var response = await harness.Events.UpdateCulturalEventAsync(culturalEvent);

            Assert.False(response.IsError);

            var stored = Stored(harness, culturalEvent.Id);

            Assert.Equal(RetiredCeremonyId, stored.CeremonyTypeId);
            Assert.Equal("The elders asked for an earlier start.", stored.Notes);
        }

        /// <summary>
        /// An edit cannot move an event onto a retired ceremony.
        /// </summary>
        /// <remarks>
        /// The companion to the test above, and the reason the check is "the ceremony being
        /// changed to" rather than "the ceremony on the form": keeping a retired ceremony is
        /// allowed, choosing one is not.
        /// </remarks>
        [Fact]
        public async Task An_edit_cannot_move_an_event_onto_a_retired_ceremony()
        {
            using var harness = AHarness();

            var culturalEvent = AnEvent(VillageId);
            Assert.False((await harness.Events.AddCulturalEventAsync(culturalEvent)).IsError);

            culturalEvent.CeremonyTypeId = RetiredCeremonyId;

            var response = await harness.Events.UpdateCulturalEventAsync(culturalEvent);

            Assert.True(response.IsError);
            Assert.Contains("kind of ceremony could not be found", response.Message);
            Assert.Equal(CeremonyId, Stored(harness, culturalEvent.Id).CeremonyTypeId);
        }

        /// <summary>
        /// An edit cannot move an event onto another council's ceremony.
        /// </summary>
        [Fact]
        public async Task An_edit_cannot_move_an_event_onto_another_councils_ceremony()
        {
            using var harness = AHarness();

            var culturalEvent = AnEvent(VillageId);
            Assert.False((await harness.Events.AddCulturalEventAsync(culturalEvent)).IsError);

            harness.ConfineTo(CouncilId);

            culturalEvent.CeremonyTypeId = OtherCouncilCeremonyId;

            var response = await harness.Events.UpdateCulturalEventAsync(culturalEvent);

            Assert.True(response.IsError);
            Assert.Contains("kind of ceremony could not be found", response.Message);
            Assert.Equal(CeremonyId, Stored(harness, culturalEvent.Id).CeremonyTypeId);
        }

        /// <summary>
        /// An event registered under a shared ceremony keeps its own council.
        /// </summary>
        /// <remarks>
        /// The ceremony is shared and has no council of its own; the event's council still
        /// comes from its village. Worth asserting because a shared row in the graph is
        /// exactly the shape that tempts a derivation to read the wrong owner.
        /// </remarks>
        [Fact]
        public async Task An_event_under_a_shared_ceremony_still_belongs_to_its_village_council()
        {
            using var harness = AHarness();

            var culturalEvent = AnEvent(VillageId);
            Assert.False((await harness.Events.AddCulturalEventAsync(culturalEvent)).IsError);

            Assert.Equal(CouncilId, Stored(harness, culturalEvent.Id).TraditionalCouncilId);
        }

        #endregion

        /// <summary>
        /// An edit cannot move an event into a village this user cannot see, and it is the
        /// edit that refuses it.
        /// </summary>
        /// <remarks>
        /// The message is asserted, not just the failure. Without the village check on the
        /// update the row is still not written - the council is re-derived from the new village
        /// and <c>RefuseCouncilEscape</c> throws at the save - but the clerk is then told "an
        /// error occurred" instead of which field is wrong, and the refusal has moved from a
        /// rule to an exception. Mutation testing found this: removing the check left the test
        /// passing when it only asserted <c>IsError</c>.
        /// </remarks>
        [Fact]
        public async Task An_edit_cannot_move_an_event_to_another_councils_village()
        {
            using var harness = AHarness();

            var culturalEvent = AnEvent(VillageId);
            Assert.False((await harness.Events.AddCulturalEventAsync(culturalEvent)).IsError);

            harness.ConfineTo(CouncilId);

            culturalEvent.VillageId = OtherVillageId;

            var response = await harness.Events.UpdateCulturalEventAsync(culturalEvent);

            Assert.True(response.IsError);
            Assert.Contains("That village could not be found", response.Message);
            Assert.Equal(VillageId, Stored(harness, culturalEvent.Id).VillageId);
        }

        /// <summary>
        /// An edit naming a village that does not exist at all is refused by the edit.
        /// </summary>
        /// <remarks>
        /// The case above can be refused by the council guard at the save even with the edit's
        /// own check gone. This one cannot: there is no council to escape to, so the only thing
        /// that can refuse it is the check.
        /// </remarks>
        [Fact]
        public async Task An_edit_naming_a_village_that_does_not_exist_is_refused()
        {
            using var harness = AHarness();

            var culturalEvent = AnEvent(VillageId);
            Assert.False((await harness.Events.AddCulturalEventAsync(culturalEvent)).IsError);

            culturalEvent.VillageId = Guid.NewGuid();

            var response = await harness.Events.UpdateCulturalEventAsync(culturalEvent);

            Assert.True(response.IsError);
            Assert.Contains("That village could not be found", response.Message);
            Assert.Equal(VillageId, Stored(harness, culturalEvent.Id).VillageId);
        }

        /// <summary>
        /// An edit cannot blank an event's name.
        /// </summary>
        /// <remarks>
        /// Found by mutation testing: the registration path's name check was covered three
        /// times over and the edit's not at all.
        /// </remarks>
        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("   ")]
        public async Task An_edit_cannot_blank_an_events_name(string name)
        {
            using var harness = AHarness();

            var culturalEvent = AnEvent(VillageId);
            Assert.False((await harness.Events.AddCulturalEventAsync(culturalEvent)).IsError);

            culturalEvent.Name = name;

            var response = await harness.Events.UpdateCulturalEventAsync(culturalEvent);

            Assert.True(response.IsError);
            Assert.Contains("needs a name", response.Message);
            Assert.Equal("Memelo", Stored(harness, culturalEvent.Id).Name);
        }

        /// <summary>
        /// An event checked against itself is not its own clash.
        /// </summary>
        [Fact]
        public async Task An_edit_that_changes_nothing_is_not_its_own_clash()
        {
            using var harness = AHarness();

            var culturalEvent = AnEvent(VillageId);
            Assert.False((await harness.Events.AddCulturalEventAsync(culturalEvent)).IsError);

            culturalEvent.Notes = "Corrected.";

            Assert.False((await harness.Events.UpdateCulturalEventAsync(culturalEvent)).IsError);
        }

        /// <summary>
        /// An edit still refuses to collide with a different event of the same name and dates
        /// in the same village.
        /// </summary>
        [Fact]
        public async Task An_edit_cannot_collide_with_another_event_in_the_same_village()
        {
            using var harness = AHarness();

            var first = AnEvent(VillageId, "Memelo");
            var second = AnEvent(VillageId, "Mkhehlo");

            Assert.False((await harness.Events.AddCulturalEventAsync(first)).IsError);
            Assert.False((await harness.Events.AddCulturalEventAsync(second)).IsError);

            second.Name = "Memelo";

            var response = await harness.Events.UpdateCulturalEventAsync(second);

            Assert.True(response.IsError);
            Assert.Contains("already has an event of this name", response.Message);
        }

        #endregion

        #region The status, and withdrawing one

        /// <summary>A status change moves the status and nothing else.</summary>
        [Fact]
        public async Task A_status_change_moves_the_status()
        {
            using var harness = AHarness();

            var culturalEvent = AnEvent(VillageId);
            Assert.False((await harness.Events.AddCulturalEventAsync(culturalEvent)).IsError);

            Assert.False((await harness.Events.SetEventStatusAsync(
                culturalEvent.Id,
                eEventStatus.Completed)).IsError);

            var stored = Stored(harness, culturalEvent.Id);

            Assert.Equal(eEventStatus.Completed, stored.Status);
            Assert.Equal(AnEvent(VillageId).Name, stored.Name);
            Assert.True(stored.IsActive);
        }

        /// <summary>
        /// A status the enum does not define is refused.
        /// </summary>
        /// <remarks>
        /// The service's check is the second of two. A form that posts an unreadable value
        /// reaches the action with the enum's default, which is why the action checks
        /// <c>ModelState</c> as well - that half is only visible over HTTP.
        /// </remarks>
        [Fact]
        public async Task A_status_the_enum_does_not_define_is_refused()
        {
            using var harness = AHarness();

            var culturalEvent = AnEvent(VillageId);
            Assert.False((await harness.Events.AddCulturalEventAsync(culturalEvent)).IsError);

            var response = await harness.Events.SetEventStatusAsync(
                culturalEvent.Id,
                (eEventStatus)9999);

            Assert.True(response.IsError);
            Assert.Contains("not an event status", response.Message);
            Assert.Equal(eEventStatus.Scheduled, Stored(harness, culturalEvent.Id).Status);
        }

        /// <summary>A status change on an event that is not there is refused.</summary>
        [Fact]
        public async Task A_status_change_on_an_unknown_event_is_refused()
        {
            using var harness = AHarness();

            var response = await harness.Events.SetEventStatusAsync(
                Guid.NewGuid(),
                eEventStatus.Completed);

            Assert.True(response.IsError);
            Assert.Contains("could not be found", response.Message);
        }

        /// <summary>
        /// Withdrawing an event actually withdraws it.
        /// </summary>
        /// <remarks>
        /// <c>Repository.DeleteEntityAsync</c> takes the soft-delete branch for this
        /// repository, and the assignment in it reads <c>//entity.IsActive = false;</c>. The
        /// call reported success and changed nothing, so the register showed the event again.
        /// </remarks>
        [Fact]
        public async Task Withdrawing_an_event_closes_the_record_and_cancels_it()
        {
            using var harness = AHarness();

            var culturalEvent = AnEvent(VillageId);
            Assert.False((await harness.Events.AddCulturalEventAsync(culturalEvent)).IsError);

            Assert.False((await harness.Events.DeleteCulturalEventAsync(culturalEvent)).IsError);

            var stored = Stored(harness, culturalEvent.Id);

            Assert.False(stored.IsActive);
            Assert.Equal(eEventStatus.Cancelled, stored.Status);
        }

        /// <summary>An event already withdrawn is not withdrawn twice.</summary>
        [Fact]
        public async Task Withdrawing_an_event_twice_is_refused()
        {
            using var harness = AHarness();

            var culturalEvent = AnEvent(VillageId);
            Assert.False((await harness.Events.AddCulturalEventAsync(culturalEvent)).IsError);
            Assert.False((await harness.Events.DeleteCulturalEventAsync(culturalEvent)).IsError);

            var response = await harness.Events.DeleteCulturalEventAsync(culturalEvent);

            Assert.True(response.IsError);
            Assert.Contains("already been withdrawn", response.Message);
        }

        /// <summary>A withdrawn event is not offered in a picker.</summary>
        [Fact]
        public async Task A_withdrawn_event_is_not_offered_for_selection()
        {
            using var harness = AHarness();

            var kept = AnEvent(VillageId, "Memelo");
            var withdrawn = AnEvent(VillageId, "Mkhehlo");

            Assert.False((await harness.Events.AddCulturalEventAsync(kept)).IsError);
            Assert.False((await harness.Events.AddCulturalEventAsync(withdrawn)).IsError);
            Assert.False((await harness.Events.DeleteCulturalEventAsync(withdrawn)).IsError);

            var offered = (await harness.Events.GetCulturalEventsForSelectAsync())
                .Select(s => s.Id)
                .ToList();

            Assert.Contains(kept.Id, offered);
            Assert.DoesNotContain(withdrawn.Id, offered);
        }

        #endregion

        #region The audit columns

        /// <summary>
        /// Registration records who did it.
        /// </summary>
        /// <remarks>
        /// Every write here recorded <c>"System"</c>, and the update took the string from a
        /// view model property hard-coded to it, so the audit columns said nothing about who
        /// scheduled or cancelled a ceremony.
        /// </remarks>
        [Fact]
        public async Task Registering_an_event_records_who_did_it()
        {
            using var harness = AHarness("lerato@council.test");

            var culturalEvent = AnEvent(VillageId);
            Assert.False((await harness.Events.AddCulturalEventAsync(culturalEvent)).IsError);

            var stored = Stored(harness, culturalEvent.Id);

            Assert.Equal("lerato@council.test", stored.CreatedBy);
            Assert.Equal("lerato@council.test", stored.ModifiedBy);
        }

        /// <summary>An edit records who made it.</summary>
        [Fact]
        public async Task Editing_an_event_records_who_did_it()
        {
            using var harness = AHarness("thabo@council.test");

            var culturalEvent = AnEvent(VillageId);
            Assert.False((await harness.Events.AddCulturalEventAsync(culturalEvent)).IsError);

            culturalEvent.Notes = "Corrected.";
            Assert.False((await harness.Events.UpdateCulturalEventAsync(culturalEvent)).IsError);

            Assert.Equal("thabo@council.test", Stored(harness, culturalEvent.Id).ModifiedBy);
        }

        /// <summary>A status change records who made it.</summary>
        [Fact]
        public async Task Changing_an_events_status_records_who_did_it()
        {
            using var harness = AHarness("naledi@council.test");

            var culturalEvent = AnEvent(VillageId);
            Assert.False((await harness.Events.AddCulturalEventAsync(culturalEvent)).IsError);

            Assert.False((await harness.Events.SetEventStatusAsync(
                culturalEvent.Id,
                eEventStatus.Moved)).IsError);

            Assert.Equal("naledi@council.test", Stored(harness, culturalEvent.Id).ModifiedBy);
        }

        /// <summary>Withdrawing an event records who did it.</summary>
        [Fact]
        public async Task Withdrawing_an_event_records_who_did_it()
        {
            using var harness = AHarness("mpho@council.test");

            var culturalEvent = AnEvent(VillageId);
            Assert.False((await harness.Events.AddCulturalEventAsync(culturalEvent)).IsError);
            Assert.False((await harness.Events.DeleteCulturalEventAsync(culturalEvent)).IsError);

            Assert.Equal("mpho@council.test", Stored(harness, culturalEvent.Id).ModifiedBy);
        }

        #endregion

        #region Helpers

        /// <summary>
        /// Two councils, three villages and a headsman, with the event register empty.
        /// </summary>
        /// <param name="signedInUser">The user the audit columns should record.</param>
        private static ServiceHarness AHarness(string signedInUser = "clerk@council.test")
        {
            var harness = new ServiceHarness(signedInUser);

            harness.GivenAMunicipality();
            harness.GivenACouncil(CouncilId, "Bakoena Traditional Council");
            harness.GivenACouncil(OtherCouncilId, "Batlokoa Traditional Council");
            harness.GivenAVillage(VillageId, "Tholang", CouncilId);
            harness.GivenAVillage(SecondVillageId, "Tshiame", CouncilId);
            harness.GivenAVillage(OtherVillageId, "Elsewhere", OtherCouncilId);
            harness.GivenAChief(ChiefId, "Kgosi Mopeli");
            harness.GivenAHeadman(HeadsmanId, "Letsie", ChiefId);

            // Two ceremonies: one shared with every council, as the standard list is, and one
            // belonging to the other council, which this council must not be able to use.
            harness.GivenACeremonyType(CeremonyId, "Initiation (Ulwaluko / Lebollo)");
            harness.GivenACeremonyType(SecondCeremonyId, "Royal Installation");
            harness.GivenACeremonyType(
                OtherCouncilCeremonyId, "A ceremony of their own", OtherCouncilId);
            harness.GivenACeremonyType(
                RetiredCeremonyId, "Moshoeshoe Day", councilId: null, isActive: false);

            return harness;
        }

        /// <summary>
        /// An event with the fields registration requires.
        /// </summary>
        /// <param name="villageId">The village it is held in.</param>
        /// <param name="name">The event's name.</param>
        /// <remarks>
        /// Nothing here names a council, and nothing can: the council is derived from the
        /// village by the save.
        /// </remarks>
        private static CulturalEventViewModel AnEvent(Guid villageId, string name = "Memelo")
            => new()
            {
                Name = name,
                Description = "A coming-of-age ceremony.",
                StartDate = DateTime.UtcNow.Date.AddDays(14),
                EndDate = DateTime.UtcNow.Date.AddDays(16),
                TribeName = eTribes.Sotho,
                CeremonyTypeId = CeremonyId,
                Audience = eTargetAudience.WholeCommunity,
                Significance = eCulturalSignificance.High,
                HeadsmanId = HeadsmanId,
                VillageId = villageId,
                Notes = "Nothing yet.",
            };

        /// <summary>
        /// Reads an event back past both filters, which is where the council column actually
        /// is.
        /// </summary>
        /// <param name="harness">The harness.</param>
        /// <param name="id">The event.</param>
        private static CulturalEvent Stored(ServiceHarness harness, Guid id)
            => harness.Context.CulturalEvents.IgnoreQueryFilters().AsNoTracking().Single(e => e.Id == id);

        #endregion
    }
}
