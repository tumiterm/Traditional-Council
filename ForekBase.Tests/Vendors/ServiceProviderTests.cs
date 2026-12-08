// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Purpose:         The people and businesses offering services in a village

#region Usings
using ForekBase.Domain.Entities;
using ForekBase.Domain.Entities.Enums;
using ForekBase.Domain.Entities.ViewModels;
using ForekBase.Domain.Entities.ViewModels.Community;
using ForekBase.Tests.Infrastructure;

using Microsoft.EntityFrameworkCore;

using System;
using System.Linq;
using System.Threading.Tasks;

using Xunit;
#endregion

namespace ForekBase.Tests.Vendors
{
    /// <summary>
    /// Covers the service provider register: a person or business offering services, either
    /// registered in a village or shared across every council.
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>Where this entity was before.</b> <c>ServiceProviders</c> had no village, no
    /// council and no owner. It had a shadow <c>ProjectId</c> nothing wrote, invented because
    /// <c>Project.ServiceProviders</c> was an inferrable collection, which said a provider
    /// belongs to at most one project. Every traditional council in a tenant saw every other
    /// council's traders, undertakers and contractors, and the screen that registers one was
    /// headed "Add a village-based provider".
    /// </para>
    /// <para>
    /// <b>The rule these tests hold to.</b> A provider registered in a village is that
    /// village's council's and is scoped exactly like a resident. A provider with no village
    /// is shared with every council of the tenant, which is how an undertaker or an
    /// out-of-town contractor is recorded without inventing a village to put them in. Which
    /// of the two a provider is, is a decision for an administrator who is not confined to
    /// one council: a clerk may not hand their council's trader to everybody, nor take the
    /// shared undertaker out of the other councils' reach.
    /// </para>
    /// <para>
    /// The read paths are not asserted through the service here. They map, the AutoMapper
    /// profiles live in <c>ForekBase.Web</c>, and this project does not reference it - so a
    /// mapping service returns empty from inside its own catch and an assertion on the
    /// register would pass whatever the filter did. Visibility is asserted on the context,
    /// which is where the query filter actually is, and the register itself is checked over
    /// HTTP.
    /// </para>
    /// </remarks>
    public class ServiceProviderTests
    {
        private static readonly Guid CouncilId = Guid.Parse("33333333-3333-3333-3333-333333333333");
        private static readonly Guid OtherCouncilId = Guid.Parse("44444444-4444-4444-4444-444444444444");
        private static readonly Guid VillageId = Guid.Parse("55555555-5555-5555-5555-5555555555f1");
        private static readonly Guid OtherVillageId = Guid.Parse("55555555-5555-5555-5555-5555555555f2");
        private static readonly Guid WardId = Guid.Parse("66666666-6666-6666-6666-6666666666f1");

        private const string PalesasId = "8807205800089";

        #region The council a provider belongs to

        /// <summary>
        /// A provider registered in a village takes that village's council, and nothing in
        /// any form, view model or service names it.
        /// </summary>
        /// <remarks>
        /// The same treatment as a resident and a village section: the column is derived
        /// centrally by <c>StampCouncilFromVillage</c>, so no caller can set it and no caller
        /// can get it wrong.
        /// </remarks>
        [Fact]
        public async Task A_providers_council_is_stamped_from_its_village()
        {
            using var harness = AHarness();

            var provider = AProvider(OtherVillageId);

            Assert.False((await harness.Providers.AddServiceProviderAsync(provider)).IsError);

            Assert.Equal(
                OtherCouncilId,
                harness.Context.ServiceProviders.IgnoreQueryFilters().AsNoTracking()
                    .Single(p => p.Id == provider.Id).TraditionalCouncilId);
        }

        /// <summary>
        /// A provider with no village has no council, which is what makes it shared.
        /// </summary>
        [Fact]
        public async Task A_provider_with_no_village_has_no_council()
        {
            using var harness = AHarness();

            var provider = AProvider(villageId: null, name: "Phuthaditjhaba Funeral Services");

            Assert.False((await harness.Providers.AddServiceProviderAsync(provider)).IsError);

            var stored = harness.Context.ServiceProviders.IgnoreQueryFilters().AsNoTracking()
                .Single(p => p.Id == provider.Id);

            Assert.Null(stored.VillageId);
            Assert.Null(stored.TraditionalCouncilId);
        }

        /// <summary>
        /// A form posts an empty identifier for "nothing chosen", and an empty Guid in a
        /// nullable foreign key is a pointer at a row that cannot exist.
        /// </summary>
        /// <remarks>
        /// Without the normalising, this is either a foreign-key violation reported as "an
        /// unexpected error occurred", or - if the constraint were ever relaxed - a provider
        /// that reads as registered in a village nobody can find.
        /// </remarks>
        [Fact]
        public async Task An_empty_village_identifier_is_treated_as_no_village()
        {
            using var harness = AHarness();

            var provider = AProvider(Guid.Empty);
            provider.CommunityMemberId = Guid.Empty;

            Assert.False((await harness.Providers.AddServiceProviderAsync(provider)).IsError);

            var stored = harness.Context.ServiceProviders.IgnoreQueryFilters().AsNoTracking()
                .Single(p => p.Id == provider.Id);

            Assert.Null(stored.VillageId);
            Assert.Null(stored.CommunityMemberId);
        }

        #endregion

        #region What a confined clerk sees

        /// <summary>
        /// A confined clerk sees their own council's providers and not the other council's.
        /// </summary>
        /// <remarks>
        /// Asserted on the context rather than through the register. A mutation that removed
        /// this filter altogether survived the village tests until they did the same, because
        /// the service read included a required navigation to an already-filtered table and
        /// EF inner-joined the rows away: a security property that holds because of a join's
        /// shape is not a security property.
        /// </remarks>
        [Fact]
        public async Task A_confined_clerk_sees_only_their_own_councils_providers()
        {
            using var harness = AHarness();

            var ours = AProvider(VillageId, "Tholang Hardware");
            var theirs = AProvider(OtherVillageId, "Elsewhere Hardware");

            Assert.False((await harness.Providers.AddServiceProviderAsync(ours)).IsError);
            Assert.False((await harness.Providers.AddServiceProviderAsync(theirs)).IsError);

            harness.Context.ChangeTracker.Clear();
            harness.ConfineTo(CouncilId);

            var visible = harness.Context.ServiceProviders.AsNoTracking().ToList();

            Assert.Single(visible);
            Assert.Equal(ours.Id, visible[0].Id);

            // The other council's provider is there, and hidden - not absent.
            Assert.Equal(
                2,
                harness.Context.ServiceProviders.IgnoreQueryFilters().AsNoTracking().Count());
        }

        /// <summary>
        /// A provider with no village is seen by every council, which is the whole purpose of
        /// letting a provider have none.
        /// </summary>
        [Fact]
        public async Task A_shared_provider_is_seen_by_every_council()
        {
            using var harness = AHarness();

            var shared = AProvider(villageId: null, name: "Maluti Undertakers");

            Assert.False((await harness.Providers.AddServiceProviderAsync(shared)).IsError);

            harness.Context.ChangeTracker.Clear();

            harness.ConfineTo(CouncilId);
            Assert.Single(harness.Context.ServiceProviders.AsNoTracking().Where(p => p.Id == shared.Id).ToList());

            harness.ConfineTo(OtherCouncilId);
            Assert.Single(harness.Context.ServiceProviders.AsNoTracking().Where(p => p.Id == shared.Id).ToList());
        }

        /// <summary>
        /// A council sees its own providers and the shared ones together, and no others.
        /// </summary>
        /// <remarks>
        /// The two halves of the predicate at once. A mutation that drops the null branch
        /// leaves the first test passing and this one failing, and one that drops the council
        /// comparison leaves this one passing and the test above it failing.
        /// </remarks>
        [Fact]
        public async Task A_council_sees_its_own_providers_and_the_shared_ones()
        {
            using var harness = AHarness();

            var ours = AProvider(VillageId, "Tholang Hardware");
            var theirs = AProvider(OtherVillageId, "Elsewhere Hardware");
            var shared = AProvider(villageId: null, name: "Maluti Undertakers");

            Assert.False((await harness.Providers.AddServiceProviderAsync(ours)).IsError);
            Assert.False((await harness.Providers.AddServiceProviderAsync(theirs)).IsError);
            Assert.False((await harness.Providers.AddServiceProviderAsync(shared)).IsError);

            harness.Context.ChangeTracker.Clear();
            harness.ConfineTo(CouncilId);

            var visible = harness.Context.ServiceProviders.AsNoTracking()
                .Select(p => p.Id).OrderBy(id => id).ToList();

            Assert.Equal(2, visible.Count);
            Assert.Contains(ours.Id, visible);
            Assert.Contains(shared.Id, visible);
            Assert.DoesNotContain(theirs.Id, visible);
        }

        /// <summary>
        /// An unconfined administrator sees every provider of the tenant.
        /// </summary>
        [Fact]
        public async Task An_unconfined_administrator_sees_every_provider()
        {
            using var harness = AHarness();

            Assert.False((await harness.Providers.AddServiceProviderAsync(AProvider(VillageId, "Ours"))).IsError);
            Assert.False((await harness.Providers.AddServiceProviderAsync(AProvider(OtherVillageId, "Theirs"))).IsError);
            Assert.False((await harness.Providers.AddServiceProviderAsync(AProvider(null, "Shared"))).IsError);

            harness.Context.ChangeTracker.Clear();
            harness.Unconfine();

            Assert.Equal(3, harness.Context.ServiceProviders.AsNoTracking().Count());
        }

        #endregion

        #region Registering one

        /// <summary>
        /// A confined clerk cannot register a provider in another council's village.
        /// </summary>
        /// <remarks>
        /// The refusal names neither the village nor the council it belongs to, because
        /// naming them is the disclosure being prevented. One message covers "no such
        /// village" and "not your village" for the same reason.
        /// </remarks>
        [Fact]
        public async Task Registering_a_provider_in_another_councils_village_is_refused()
        {
            using var harness = AHarness();

            harness.ConfineTo(CouncilId);

            var response = await harness.Providers.AddServiceProviderAsync(AProvider(OtherVillageId));

            Assert.True(response.IsError);
            Assert.Contains("could not be found", response.Message);
            Assert.DoesNotContain(OtherCouncilId.ToString(), response.Message);

            Assert.Empty(harness.Context.ServiceProviders.IgnoreQueryFilters().ToList());
        }

        /// <summary>
        /// A village that does not exist at all is refused the same way, and not written.
        /// </summary>
        [Fact]
        public async Task Registering_a_provider_in_an_unknown_village_is_refused()
        {
            using var harness = AHarness();

            var response = await harness.Providers.AddServiceProviderAsync(AProvider(Guid.NewGuid()));

            Assert.True(response.IsError);
            Assert.Contains("could not be found", response.Message);
            Assert.Empty(harness.Context.ServiceProviders.IgnoreQueryFilters().ToList());
        }

        /// <summary>
        /// The ordinary case still works: a confined clerk registers a provider in a village
        /// of their own council.
        /// </summary>
        /// <remarks>
        /// Without this, a mutation that refuses every village - rather than only the ones
        /// this user cannot see - passes the whole of the rest of this region.
        /// </remarks>
        [Fact]
        public async Task A_confined_clerk_registers_a_provider_in_their_own_village()
        {
            using var harness = AHarness();

            harness.ConfineTo(CouncilId);

            var provider = AProvider(VillageId, "Tholang Hardware");

            Assert.False((await harness.Providers.AddServiceProviderAsync(provider)).IsError);

            Assert.Equal(
                CouncilId,
                harness.Context.ServiceProviders.IgnoreQueryFilters().AsNoTracking()
                    .Single(p => p.Id == provider.Id).TraditionalCouncilId);
        }

        /// <summary>
        /// A confined clerk may register a provider with no village, which is a shared one.
        /// </summary>
        /// <remarks>
        /// Registering a shared provider is allowed; <i>changing</i> an existing provider
        /// between shared and not is the decision reserved to an administrator. The two are
        /// different acts, and the second is the one that moves a record other councils are
        /// already relying on.
        /// </remarks>
        [Fact]
        public async Task A_confined_clerk_may_register_a_shared_provider()
        {
            using var harness = AHarness();

            harness.ConfineTo(CouncilId);

            var provider = AProvider(villageId: null, name: "Maluti Undertakers");

            Assert.False((await harness.Providers.AddServiceProviderAsync(provider)).IsError);

            Assert.Null(
                harness.Context.ServiceProviders.IgnoreQueryFilters().AsNoTracking()
                    .Single(p => p.Id == provider.Id).TraditionalCouncilId);
        }

        /// <summary>
        /// An owner must be a resident this user can see.
        /// </summary>
        /// <remarks>
        /// Requirement 3's "no second copy of a person" is the reason a provider points at a
        /// resident rather than repeating their details - and that link is worth nothing if it
        /// may point into another council's register.
        /// </remarks>
        [Fact]
        public async Task Naming_another_councils_resident_as_the_owner_is_refused()
        {
            using var harness = AHarness();

            var resident = AResident(OtherVillageId);
            Assert.False((await harness.Residents.AddCommunityMemberAsync(resident)).IsError);

            var theirResidentId = harness.Context.Members.IgnoreQueryFilters().AsNoTracking()
                .Single(m => m.IDNumber == PalesasId).Id;

            harness.Context.ChangeTracker.Clear();
            harness.ConfineTo(CouncilId);

            var provider = AProvider(VillageId, "Tholang Hardware");
            provider.CommunityMemberId = theirResidentId;

            var response = await harness.Providers.AddServiceProviderAsync(provider);

            Assert.True(response.IsError);
            Assert.Contains("community member could not be found", response.Message);
            Assert.Empty(harness.Context.ServiceProviders.IgnoreQueryFilters().ToList());
        }

        /// <summary>
        /// Two councils may each register a hardware shop of the same name.
        /// </summary>
        /// <remarks>
        /// The duplicate check reads through the council filter, so it only ever sees this
        /// user's own council and the shared providers. Telling a clerk of one council that a
        /// name is taken would disclose the other council's register, and refusing the name
        /// would mean a real shop could not be registered because a different council has one
        /// spelled the same.
        /// </remarks>
        [Fact]
        public async Task Two_councils_may_each_register_a_provider_of_the_same_name()
        {
            using var harness = AHarness();

            harness.ConfineTo(OtherCouncilId);
            Assert.False((await harness.Providers.AddServiceProviderAsync(AProvider(OtherVillageId, "Lesedi Hardware"))).IsError);

            harness.Context.ChangeTracker.Clear();
            harness.ConfineTo(CouncilId);
            Assert.False((await harness.Providers.AddServiceProviderAsync(AProvider(VillageId, "Lesedi Hardware"))).IsError);

            Assert.Equal(
                2,
                harness.Context.ServiceProviders.IgnoreQueryFilters().AsNoTracking()
                    .Count(p => p.Name == "Lesedi Hardware"));
        }

        /// <summary>
        /// The same council cannot register the same active name twice.
        /// </summary>
        [Fact]
        public async Task One_council_cannot_register_the_same_name_twice()
        {
            using var harness = AHarness();

            harness.ConfineTo(CouncilId);

            Assert.False((await harness.Providers.AddServiceProviderAsync(AProvider(VillageId, "Lesedi Hardware"))).IsError);

            var response = await harness.Providers.AddServiceProviderAsync(AProvider(VillageId, "Lesedi Hardware"));

            Assert.True(response.IsError);
            Assert.Contains("already registered", response.Message);
        }

        /// <summary>
        /// A deactivated provider does not hold its name against a new registration.
        /// </summary>
        /// <remarks>
        /// The check read every row regardless of <c>IsActive</c>, so a provider somebody had
        /// closed held its name for ever and the only way past it was a different spelling.
        /// </remarks>
        [Fact]
        public async Task A_deactivated_provider_does_not_hold_its_name()
        {
            using var harness = AHarness();

            var first = AProvider(VillageId, "Lesedi Hardware");
            Assert.False((await harness.Providers.AddServiceProviderAsync(first)).IsError);
            Assert.False((await harness.Providers.DeleteServiceProviderAsync(first)).IsError);

            harness.Context.ChangeTracker.Clear();

            Assert.False((await harness.Providers.AddServiceProviderAsync(AProvider(VillageId, "Lesedi Hardware"))).IsError);
        }

        #endregion

        #region Editing one

        /// <summary>
        /// An edit cannot rename a provider onto another active provider's name.
        /// </summary>
        [Fact]
        public async Task An_edit_cannot_take_another_active_providers_name()
        {
            using var harness = AHarness();

            var first = AProvider(VillageId, "Lesedi Hardware");
            var second = AProvider(VillageId, "Tholang Hardware");

            Assert.False((await harness.Providers.AddServiceProviderAsync(first)).IsError);
            Assert.False((await harness.Providers.AddServiceProviderAsync(second)).IsError);

            harness.Context.ChangeTracker.Clear();

            second.Name = "Lesedi Hardware";

            var response = await harness.Providers.UpdateServiceProviderAsync(second);

            Assert.True(response.IsError);
            Assert.Contains("already registered", response.Message);

            harness.Context.ChangeTracker.Clear();

            Assert.Equal(
                "Tholang Hardware",
                harness.Context.ServiceProviders.IgnoreQueryFilters().AsNoTracking()
                    .Single(p => p.Id == second.Id).Name);
        }

        /// <summary>
        /// An edit may take the name of a provider that has been deactivated.
        /// </summary>
        /// <remarks>
        /// The counterpart of the registration case, and the mutation it was added for: a
        /// duplicate check that ignores <c>IsActive</c> leaves a closed provider holding its
        /// name against every edit as well as against every registration, and the edit path
        /// had no test that said otherwise.
        /// </remarks>
        [Fact]
        public async Task An_edit_may_take_a_deactivated_providers_name()
        {
            using var harness = AHarness();

            var closed = AProvider(VillageId, "Lesedi Hardware");
            var open = AProvider(VillageId, "Tholang Hardware");

            Assert.False((await harness.Providers.AddServiceProviderAsync(closed)).IsError);
            Assert.False((await harness.Providers.AddServiceProviderAsync(open)).IsError);
            Assert.False((await harness.Providers.DeleteServiceProviderAsync(closed)).IsError);

            harness.Context.ChangeTracker.Clear();

            open.Name = "Lesedi Hardware";

            Assert.False((await harness.Providers.UpdateServiceProviderAsync(open)).IsError);

            harness.Context.ChangeTracker.Clear();

            Assert.Equal(
                "Lesedi Hardware",
                harness.Context.ServiceProviders.IgnoreQueryFilters().AsNoTracking()
                    .Single(p => p.Id == open.Id).Name);
        }

        /// <summary>
        /// Saving a provider under its own unchanged name is not a duplicate of itself.
        /// </summary>
        /// <remarks>
        /// A duplicate check without the <c>sp.Id != </c> exclusion refuses every edit that
        /// does not also rename the record, which is most of them.
        /// </remarks>
        [Fact]
        public async Task An_edit_that_keeps_the_name_is_not_a_duplicate_of_itself()
        {
            using var harness = AHarness();

            var provider = AProvider(VillageId, "Tholang Hardware");
            Assert.False((await harness.Providers.AddServiceProviderAsync(provider)).IsError);

            harness.Context.ChangeTracker.Clear();

            provider.ContactPerson = "Mpho Radebe";

            Assert.False((await harness.Providers.UpdateServiceProviderAsync(provider)).IsError);
        }

        /// <summary>
        /// An edit changes what the form says, which it did not do at all before.
        /// </summary>
        /// <remarks>
        /// The update path's mapper call was <c>Map(entity, viewModel)</c> - source first,
        /// destination second - so it copied the stored row onto the incoming form and threw
        /// the user's edits away. Only the operational status survived, because that was
        /// assigned before the map. The screen reported "Service Provider Successfully
        /// Updated" either way, which is why nobody found it.
        /// </remarks>
        [Fact]
        public async Task An_edit_actually_changes_the_record()
        {
            using var harness = AHarness();

            var provider = AProvider(VillageId, "Tholang Hardware");
            Assert.False((await harness.Providers.AddServiceProviderAsync(provider)).IsError);

            harness.Context.ChangeTracker.Clear();

            provider.Name = "Tholang Hardware and Building Supplies";
            provider.ContactPerson = "Mpho Radebe";
            provider.RegistrationNumber = "2019/554433/07";
            provider.YearsOfExperience = 11;
            provider.Description = "Cement, timber and tools.";

            Assert.False((await harness.Providers.UpdateServiceProviderAsync(provider)).IsError);

            harness.Context.ChangeTracker.Clear();

            var stored = harness.Context.ServiceProviders.IgnoreQueryFilters().AsNoTracking()
                .Single(p => p.Id == provider.Id);

            Assert.Equal("Tholang Hardware and Building Supplies", stored.Name);
            Assert.Equal("Mpho Radebe", stored.ContactPerson);
            Assert.Equal("2019/554433/07", stored.RegistrationNumber);
            Assert.Equal(11, stored.YearsOfExperience);
            Assert.Equal("Cement, timber and tools.", stored.Description);
        }

        /// <summary>
        /// An edit that attaches no permit keeps the one on file.
        /// </summary>
        /// <remarks>
        /// Assigning the column unconditionally would wipe the stored file name every time
        /// somebody corrected a telephone number, and the permit would be on disk with
        /// nothing pointing at it.
        /// </remarks>
        [Fact]
        public async Task An_edit_with_no_new_permit_keeps_the_stored_one()
        {
            using var harness = AHarness();

            var provider = AProvider(VillageId, "Tholang Hardware");
            provider.OperatingLicense = "e3b0c44298fc1c149afbf4c8996fb924.pdf";

            Assert.False((await harness.Providers.AddServiceProviderAsync(provider)).IsError);

            harness.Context.ChangeTracker.Clear();

            provider.OperatingLicense = null;
            provider.ContactPerson = "Mpho Radebe";

            Assert.False((await harness.Providers.UpdateServiceProviderAsync(provider)).IsError);

            harness.Context.ChangeTracker.Clear();

            Assert.Equal(
                "e3b0c44298fc1c149afbf4c8996fb924.pdf",
                harness.Context.ServiceProviders.IgnoreQueryFilters().AsNoTracking()
                    .Single(p => p.Id == provider.Id).OperatingLicense);
        }

        /// <summary>
        /// Moving a provider into another council's village is refused, and nothing on the
        /// record is touched on the way to the refusal.
        /// </summary>
        [Fact]
        public async Task Moving_a_provider_into_another_councils_village_is_refused()
        {
            using var harness = AHarness();

            var provider = AProvider(VillageId, "Tholang Hardware");
            Assert.False((await harness.Providers.AddServiceProviderAsync(provider)).IsError);

            harness.Context.ChangeTracker.Clear();
            harness.ConfineTo(CouncilId);

            provider.VillageId = OtherVillageId;
            provider.ContactPerson = "Should not be written";

            var response = await harness.Providers.UpdateServiceProviderAsync(provider);

            Assert.True(response.IsError);
            Assert.Contains("could not be found", response.Message);

            harness.Context.ChangeTracker.Clear();

            var stored = harness.Context.ServiceProviders.IgnoreQueryFilters().AsNoTracking()
                .Single(p => p.Id == provider.Id);

            Assert.Equal(VillageId, stored.VillageId);
            Assert.Equal(CouncilId, stored.TraditionalCouncilId);
            Assert.NotEqual("Should not be written", stored.ContactPerson);
        }

        /// <summary>
        /// A provider that moves to another village of the same council takes the move.
        /// </summary>
        [Fact]
        public async Task A_provider_may_move_between_villages_of_its_own_council()
        {
            using var harness = AHarness();

            var secondVillage = Guid.Parse("55555555-5555-5555-5555-5555555555f3");
            harness.GivenAVillage(secondVillage, "Makeneng", CouncilId);

            var provider = AProvider(VillageId, "Tholang Hardware");
            Assert.False((await harness.Providers.AddServiceProviderAsync(provider)).IsError);

            harness.Context.ChangeTracker.Clear();
            harness.ConfineTo(CouncilId);

            provider.VillageId = secondVillage;

            Assert.False((await harness.Providers.UpdateServiceProviderAsync(provider)).IsError);

            harness.Context.ChangeTracker.Clear();

            var stored = harness.Context.ServiceProviders.IgnoreQueryFilters().AsNoTracking()
                .Single(p => p.Id == provider.Id);

            Assert.Equal(secondVillage, stored.VillageId);
            Assert.Equal(CouncilId, stored.TraditionalCouncilId);
        }

        /// <summary>
        /// A confined clerk cannot hand their council's provider to every other council by
        /// clearing its village.
        /// </summary>
        /// <remarks>
        /// The council comparison does not catch this, because one side of the change is
        /// null and null is nobody's council. It is still a change to who can read and write
        /// the row, and a user confined to one council is not in a position to make it.
        /// </remarks>
        [Fact]
        public async Task A_confined_clerk_cannot_make_their_provider_shared()
        {
            using var harness = AHarness();

            var provider = AProvider(VillageId, "Tholang Hardware");
            Assert.False((await harness.Providers.AddServiceProviderAsync(provider)).IsError);

            harness.Context.ChangeTracker.Clear();
            harness.ConfineTo(CouncilId);

            provider.VillageId = null;

            var response = await harness.Providers.UpdateServiceProviderAsync(provider);

            Assert.True(response.IsError);

            // The rule, not "an error occurred while updating the service provider". The save
            // guard refuses this by throwing, which arrives at the service's catch and is
            // reported as an unexplained failure - so the service says it first. Asserting on
            // the words is what keeps the guard from quietly going back to being a throw.
            Assert.Contains("set by an administrator", response.Message);

            harness.Context.ChangeTracker.Clear();

            var stored = harness.Context.ServiceProviders.IgnoreQueryFilters().AsNoTracking()
                .Single(p => p.Id == provider.Id);

            Assert.Equal(VillageId, stored.VillageId);
            Assert.Equal(CouncilId, stored.TraditionalCouncilId);
        }

        /// <summary>
        /// Nor the other way: a confined clerk cannot take the shared undertaker out of the
        /// other councils' reach by registering it in one of their own villages.
        /// </summary>
        [Fact]
        public async Task A_confined_clerk_cannot_take_a_shared_provider_into_their_council()
        {
            using var harness = AHarness();

            var provider = AProvider(villageId: null, name: "Maluti Undertakers");
            Assert.False((await harness.Providers.AddServiceProviderAsync(provider)).IsError);

            harness.Context.ChangeTracker.Clear();
            harness.ConfineTo(CouncilId);

            provider.VillageId = VillageId;

            var response = await harness.Providers.UpdateServiceProviderAsync(provider);

            Assert.True(response.IsError);
            Assert.Contains("set by an administrator", response.Message);

            harness.Context.ChangeTracker.Clear();

            var stored = harness.Context.ServiceProviders.IgnoreQueryFilters().AsNoTracking()
                .Single(p => p.Id == provider.Id);

            Assert.Null(stored.VillageId);
            Assert.Null(stored.TraditionalCouncilId);
        }

        /// <summary>
        /// The guard that actually holds is in the context, not the service: a write that goes
        /// straight to <c>SaveChanges</c> is refused too.
        /// </summary>
        /// <remarks>
        /// <para>
        /// The service's own refusal above exists so the person reads the rule rather than "an
        /// error occurred". It is not the control. This is: it is in
        /// <c>RefuseCouncilEscape</c>, it runs on every save of every service, and nothing has
        /// to remember to call it. Both tests are needed - without this one, a mutation that
        /// removes the context guard passes on the service's message alone, and the next
        /// service to touch this table would have no guard at all.
        /// </para>
        /// <para>
        /// Asserted on the exception rather than a <c>ValidationResponse</c> because a write
        /// that reaches the context without passing a service has no service to turn it into
        /// one, and refusing by throwing is right at that depth.
        /// </para>
        /// </remarks>
        [Fact]
        public async Task The_context_refuses_a_sharing_change_even_with_no_service_involved()
        {
            using var harness = AHarness();

            var provider = AProvider(VillageId, "Tholang Hardware");
            Assert.False((await harness.Providers.AddServiceProviderAsync(provider)).IsError);

            harness.Context.ChangeTracker.Clear();
            harness.ConfineTo(CouncilId);

            var tracked = harness.Context.ServiceProviders.Single(p => p.Id == provider.Id);
            tracked.VillageId = null;

            var refusal = await Assert.ThrowsAsync<InvalidOperationException>(
                () => harness.Context.SaveChangesAsync());

            Assert.Contains("shared between councils", refusal.Message);
        }

        /// <summary>
        /// An unconfined administrator may make a provider shared, which is how one becomes
        /// shared in the first place.
        /// </summary>
        /// <remarks>
        /// Without this, a mutation that refuses the change for everybody - not only for a
        /// confined user - passes both tests above it and leaves the register with no way to
        /// record an undertaker that serves the district.
        /// </remarks>
        [Fact]
        public async Task An_unconfined_administrator_may_make_a_provider_shared()
        {
            using var harness = AHarness();

            var provider = AProvider(VillageId, "Tholang Hardware");
            Assert.False((await harness.Providers.AddServiceProviderAsync(provider)).IsError);

            harness.Context.ChangeTracker.Clear();
            harness.Unconfine();

            provider.VillageId = null;

            Assert.False((await harness.Providers.UpdateServiceProviderAsync(provider)).IsError);

            harness.Context.ChangeTracker.Clear();

            var stored = harness.Context.ServiceProviders.IgnoreQueryFilters().AsNoTracking()
                .Single(p => p.Id == provider.Id);

            Assert.Null(stored.VillageId);
            Assert.Null(stored.TraditionalCouncilId);
        }

        /// <summary>
        /// Editing another council's provider is refused as a provider that does not exist.
        /// </summary>
        [Fact]
        public async Task Editing_another_councils_provider_is_refused()
        {
            using var harness = AHarness();

            var theirs = AProvider(OtherVillageId, "Elsewhere Hardware");
            Assert.False((await harness.Providers.AddServiceProviderAsync(theirs)).IsError);

            harness.Context.ChangeTracker.Clear();
            harness.ConfineTo(CouncilId);

            theirs.Name = "Taken over";
            theirs.VillageId = null;

            var response = await harness.Providers.UpdateServiceProviderAsync(theirs);

            Assert.True(response.IsError);
            Assert.Contains("not found", response.Message);

            harness.Context.ChangeTracker.Clear();

            Assert.Equal(
                "Elsewhere Hardware",
                harness.Context.ServiceProviders.IgnoreQueryFilters().AsNoTracking()
                    .Single(p => p.Id == theirs.Id).Name);
        }

        #endregion

        #region The status, and closing one

        /// <summary>
        /// Setting the status changes the status and nothing else.
        /// </summary>
        /// <remarks>
        /// The register's dropdown posted an identifier and a status to the full edit action,
        /// and only landed in the right column because that action discarded the empty name,
        /// type and contact person it had been sent along with them. Correcting the edit
        /// would have made the dropdown start blanking records, so the status became an
        /// operation of its own.
        /// </remarks>
        [Fact]
        public async Task Setting_the_status_changes_only_the_status()
        {
            using var harness = AHarness();

            var provider = AProvider(VillageId, "Tholang Hardware");
            Assert.False((await harness.Providers.AddServiceProviderAsync(provider)).IsError);

            harness.Context.ChangeTracker.Clear();

            Assert.False((await harness.Providers.SetOperationalStatusAsync(
                provider.Id, eServiceProviderOperationStatus.Active)).IsError);

            harness.Context.ChangeTracker.Clear();

            var stored = harness.Context.ServiceProviders.IgnoreQueryFilters().AsNoTracking()
                .Single(p => p.Id == provider.Id);

            Assert.Equal(eServiceProviderOperationStatus.Active, stored.OperationalStatus);
            Assert.Equal("Tholang Hardware", stored.Name);
            Assert.Equal(VillageId, stored.VillageId);
            Assert.True(stored.IsActive);
        }

        /// <summary>
        /// A confined clerk cannot set the status of another council's provider.
        /// </summary>
        [Fact]
        public async Task Setting_the_status_of_another_councils_provider_is_refused()
        {
            using var harness = AHarness();

            var theirs = AProvider(OtherVillageId, "Elsewhere Hardware");
            Assert.False((await harness.Providers.AddServiceProviderAsync(theirs)).IsError);

            harness.Context.ChangeTracker.Clear();
            harness.ConfineTo(CouncilId);

            var response = await harness.Providers.SetOperationalStatusAsync(
                theirs.Id, eServiceProviderOperationStatus.Active);

            Assert.True(response.IsError);
            Assert.Contains("not found", response.Message);

            harness.Context.ChangeTracker.Clear();

            Assert.Equal(
                eServiceProviderOperationStatus.Submitted,
                harness.Context.ServiceProviders.IgnoreQueryFilters().AsNoTracking()
                    .Single(p => p.Id == theirs.Id).OperationalStatus);
        }

        /// <summary>
        /// A posted integer outside the enum is refused rather than written.
        /// </summary>
        /// <remarks>
        /// Model binding accepts any integer for an enum parameter without complaint, and the
        /// column would then hold a status no screen can name.
        /// </remarks>
        [Fact]
        public async Task A_status_outside_the_enum_is_refused()
        {
            using var harness = AHarness();

            var provider = AProvider(VillageId, "Tholang Hardware");
            Assert.False((await harness.Providers.AddServiceProviderAsync(provider)).IsError);

            harness.Context.ChangeTracker.Clear();

            var response = await harness.Providers.SetOperationalStatusAsync(
                provider.Id, (eServiceProviderOperationStatus)9999);

            Assert.True(response.IsError);
            Assert.Contains("not an operational status", response.Message);
        }

        /// <summary>
        /// Deleting a provider deactivates it and keeps the record.
        /// </summary>
        /// <remarks>
        /// It reported "Service Provider Successfully Deleted" and did nothing whatsoever: the
        /// repository's soft-delete branch is <c>//entity.IsActive = false;</c>, commented
        /// out, followed by an update of an unchanged row. Keeping the record is also right
        /// rather than merely convenient - a burial record points at its undertaker and a
        /// project at its subcontractor, so removing the row would take the history of work
        /// already done with it.
        /// </remarks>
        [Fact]
        public async Task Deleting_a_provider_deactivates_it_and_keeps_the_record()
        {
            using var harness = AHarness();

            var provider = AProvider(VillageId, "Tholang Hardware");
            Assert.False((await harness.Providers.AddServiceProviderAsync(provider)).IsError);

            harness.Context.ChangeTracker.Clear();

            Assert.False((await harness.Providers.DeleteServiceProviderAsync(provider)).IsError);

            harness.Context.ChangeTracker.Clear();

            var stored = harness.Context.ServiceProviders.IgnoreQueryFilters().AsNoTracking()
                .Single(p => p.Id == provider.Id);

            Assert.False(stored.IsActive);
            Assert.Equal(eServiceProviderOperationStatus.Suspended, stored.OperationalStatus);
            Assert.Equal("Tholang Hardware", stored.Name);
        }

        /// <summary>
        /// Deactivating one twice is refused rather than reported as done again.
        /// </summary>
        [Fact]
        public async Task Deactivating_a_closed_provider_is_refused()
        {
            using var harness = AHarness();

            var provider = AProvider(VillageId, "Tholang Hardware");
            Assert.False((await harness.Providers.AddServiceProviderAsync(provider)).IsError);
            Assert.False((await harness.Providers.DeleteServiceProviderAsync(provider)).IsError);

            harness.Context.ChangeTracker.Clear();

            var response = await harness.Providers.DeleteServiceProviderAsync(provider);

            Assert.True(response.IsError);
            Assert.Contains("already deactivated", response.Message);
        }

        /// <summary>
        /// A confined clerk cannot deactivate another council's provider.
        /// </summary>
        [Fact]
        public async Task Deactivating_another_councils_provider_is_refused()
        {
            using var harness = AHarness();

            var theirs = AProvider(OtherVillageId, "Elsewhere Hardware");
            Assert.False((await harness.Providers.AddServiceProviderAsync(theirs)).IsError);

            harness.Context.ChangeTracker.Clear();
            harness.ConfineTo(CouncilId);

            var response = await harness.Providers.DeleteServiceProviderAsync(theirs);

            Assert.True(response.IsError);
            Assert.Contains("not found", response.Message);

            harness.Context.ChangeTracker.Clear();

            Assert.True(
                harness.Context.ServiceProviders.IgnoreQueryFilters().AsNoTracking()
                    .Single(p => p.Id == theirs.Id).IsActive);
        }

        #endregion

        #region The audit columns

        /// <summary>
        /// The audit columns record the signed-in user, not the word "System".
        /// </summary>
        /// <remarks>
        /// Every write on this service recorded <c>"System"</c> outright, so a requirement to
        /// record who performed each activity was met by a column that said nothing.
        /// </remarks>
        [Fact]
        public async Task The_audit_columns_record_the_signed_in_user()
        {
            using var harness = AHarness("nthabiseng@bakoena.test");

            var provider = AProvider(VillageId, "Tholang Hardware");
            Assert.False((await harness.Providers.AddServiceProviderAsync(provider)).IsError);

            harness.Context.ChangeTracker.Clear();

            var created = harness.Context.ServiceProviders.IgnoreQueryFilters().AsNoTracking()
                .Single(p => p.Id == provider.Id);

            Assert.Equal("nthabiseng@bakoena.test", created.CreatedBy);
            Assert.Equal("nthabiseng@bakoena.test", created.ModifiedBy);
        }

        /// <summary>
        /// With nobody signed in the columns say "System", which is the honest answer for a
        /// seed or a migration and the only case in which it is.
        /// </summary>
        [Fact]
        public async Task With_nobody_signed_in_the_audit_columns_say_System()
        {
            using var harness = AHarness(signedInUser: null);

            var provider = AProvider(VillageId, "Tholang Hardware");
            Assert.False((await harness.Providers.AddServiceProviderAsync(provider)).IsError);

            harness.Context.ChangeTracker.Clear();

            Assert.Equal(
                "System",
                harness.Context.ServiceProviders.IgnoreQueryFilters().AsNoTracking()
                    .Single(p => p.Id == provider.Id).CreatedBy);
        }

        #endregion

        #region Helpers

        /// <summary>
        /// Two councils in one tenant, each with a village - the arrangement every one of
        /// these tests needs, and the one the product is about.
        /// </summary>
        private static ServiceHarness AHarness(string signedInUser = "clerk@council.test")
        {
            var harness = new ServiceHarness(signedInUser);

            harness.GivenAMunicipality();
            harness.GivenACouncil(CouncilId, "Bakoena Traditional Council");
            harness.GivenACouncil(OtherCouncilId, "Batlokoa Traditional Council");
            harness.GivenAVillage(VillageId, "Tholang", CouncilId);
            harness.GivenAVillage(OtherVillageId, "Elsewhere", OtherCouncilId);
            harness.GivenAWard(WardId, 7, ServiceHarness.MunicipalityId);

            return harness;
        }

        /// <summary>
        /// A provider with the fields registration requires.
        /// </summary>
        /// <param name="villageId">The village it trades in, or null for a shared provider.</param>
        /// <param name="name">The provider's name.</param>
        /// <remarks>
        /// Nothing here names a council, and nothing can: the council is derived from the
        /// village by the save.
        /// </remarks>
        private static ServiceProviderViewModel AProvider(Guid? villageId, string name = "Tholang Hardware")
            => new()
            {
                Name = name,
                VillageId = villageId,
                Description = "General dealer.",
                ServiceProviderType = eServiceProviderType.Construction,
                BusinessType = eBusinessType.Individual,
                RegistrationNumber = "2019/123456/07",
                YearsOfExperience = 6,
                ContactPerson = "Thabo Letsie",
                PrimaryCellphoneNumber = "0821234567",
                Email = "info@tholanghardware.co.za",
            };

        /// <summary>A resident of the given village, with the fields registration requires.</summary>
        private static CommunityMemberViewModel AResident(Guid villageId)
            => new()
            {
                Title = eTitle.Ms,
                FullName = "Palesa",
                LastName = "Radebe",
                IDNumber = PalesasId,
                Gender = eGender.Female,
                DateOfBirth = new DateTime(1980, 1, 1),
                VillageId = villageId,
                WardId = WardId,
                YearOfOccupancy = 2005,
                StreetLine = "1 Main Road",
                City = "Phuthaditjhaba",
                Province = eProvince.FreeState,
                PostalCode = 9866,
            };

        #endregion
    }
}
