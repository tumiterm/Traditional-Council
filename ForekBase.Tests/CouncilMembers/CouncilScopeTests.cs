// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Purpose:         Confining a user to their own traditional council

#region Usings
using ForekBase.Domain.Entities;
using ForekBase.Domain.Entities.Enums;
using ForekBase.Domain.Entities.ViewModels;
using ForekBase.Tests.Infrastructure;

using System;
using System.Linq;
using System.Threading.Tasks;

using Xunit;
#endregion

namespace ForekBase.Tests.CouncilMembers
{
    /// <summary>
    /// Covers Module 03 Phase H: confining a signed-in user to one traditional council.
    /// </summary>
    /// <remarks>
    /// <para>
    /// What the application did before this. Tenant isolation was built and works, but a
    /// tenant is a licensing boundary — one tenant holds many councils — so it separated
    /// customers and did nothing at all about a clerk of one council reading another council's
    /// records inside the same tenant. Nothing recorded which council a user belonged to, and
    /// every screen in the module took the council from the query string and trusted it. The
    /// test database used for this module has two councils in one tenant, which is exactly the
    /// shape the problem needed.
    /// </para>
    /// <para>
    /// Two halves are tested, and they are deliberately different mechanisms. Reads are
    /// confined by a conjunct added to the global query filter, so a confined user cannot load
    /// another council's row by any route, including one that never mentions a council. Writes
    /// are confined by a refusal at save time, because EF Core does not apply query filters to
    /// inserts and an update can move a row between councils — so the filter alone would have
    /// let a form post write into another council and then merely hidden the result from the
    /// person who wrote it, leaving the other council holding a record nobody there created.
    /// </para>
    /// <para>
    /// The seeding in each test runs unconfined, because that is what an administrator setting
    /// up two councils is. <see cref="ServiceHarness.ConfineTo"/> is then the moment the user
    /// becomes a clerk of one of them.
    /// </para>
    /// </remarks>
    public class CouncilScopeTests
    {
        private const string ThabosId = "7505065800089";
        private const string PalesasId = "8001015009087";

        private static readonly Guid CouncilId = Guid.Parse("33333333-3333-3333-3333-3333333333f1");
        private static readonly Guid OtherCouncilId = Guid.Parse("33333333-3333-3333-3333-3333333333f2");
        private static readonly Guid VillageId = Guid.Parse("55555555-5555-5555-5555-5555555555f1");
        private static readonly Guid OtherVillageId = Guid.Parse("55555555-5555-5555-5555-5555555555f2");

        #region Reading

        /// <summary>
        /// The register. Asking for everything used to mean everything in the tenant, which
        /// is both councils.
        /// </summary>
        [Fact]
        public async Task A_confined_clerk_sees_only_their_own_councils_members()
        {
            using var harness = AHarness();

            await AMemberAsync(harness, CouncilId);
            await AMemberAsync(harness, OtherCouncilId, PalesasId, "Palesa", OtherVillageId);

            Assert.Equal(2, (await harness.CouncilMembers.GetMembersAsync()).Count());

            harness.ConfineTo(CouncilId);

            var seen = (await harness.CouncilMembers.GetMembersAsync()).ToList();

            Assert.Single(seen);
            Assert.Equal(CouncilId, seen[0].TraditionalCouncilId);
        }

        /// <summary>
        /// The leak as it actually presented: the council came from the query string, so
        /// naming another council in the URL was all it took.
        /// </summary>
        [Fact]
        public async Task Naming_another_council_in_the_request_returns_nothing()
        {
            using var harness = AHarness();

            await AMemberAsync(harness, OtherCouncilId, PalesasId, "Palesa", OtherVillageId);

            Assert.Single(await harness.CouncilMembers.GetMembersAsync(OtherCouncilId));

            harness.ConfineTo(CouncilId);

            Assert.Empty(await harness.CouncilMembers.GetMembersAsync(OtherCouncilId));
        }

        /// <summary>
        /// A membership is opened by its own identifier, which names no council at all — so
        /// nothing in the request could have been checked. The filter is what closes this.
        /// </summary>
        [Fact]
        public async Task Another_councils_member_cannot_be_opened_by_their_own_identifier()
        {
            using var harness = AHarness();

            var member = await AMemberAsync(harness, OtherCouncilId, PalesasId, "Palesa", OtherVillageId);

            Assert.NotNull(await harness.CouncilMembers.GetTraditionalCouncilMemberAsync(member.Id));

            harness.ConfineTo(CouncilId);

            Assert.Null(await harness.CouncilMembers.GetTraditionalCouncilMemberAsync(member.Id));
        }

        /// <summary>
        /// The history of a membership that cannot be opened must not be readable either. It
        /// is a separate call, and it was the kind of thing a filter on the parent alone
        /// would have missed.
        /// </summary>
        [Fact]
        public async Task Another_councils_member_has_no_readable_history()
        {
            using var harness = AHarness();

            // A member of this clerk's own council as well, and not for symmetry: with only
            // the other council's member in the database, a lookup that ignored the
            // identifier altogether would find nobody and return empty for the wrong reason,
            // and the test would pass while proving nothing. A mutation that replaced the
            // membership lookup's predicate with "true" survived on exactly that.
            await AMemberAsync(harness, CouncilId);

            var member = await AMemberAsync(harness, OtherCouncilId, PalesasId, "Palesa", OtherVillageId);

            Assert.False((await harness.CouncilMembers.SetMembershipStatusAsync(
                member.Id, eAppointmentStatus.Suspended, "Pending an inquiry", null, "Council resolution")).IsError);

            Assert.NotEmpty(await harness.CouncilMembers.GetMembershipHistoryAsync(member.Id));

            harness.ConfineTo(CouncilId);

            Assert.Empty(await harness.CouncilMembers.GetMembershipHistoryAsync(member.Id));
        }

        /// <summary>
        /// The council itself is confined too, keyed on its own primary key. Without it a
        /// clerk would still be offered every council in the register's picker, select one,
        /// and be shown an empty screen with no explanation.
        /// </summary>
        [Fact]
        public async Task A_confined_clerk_is_offered_only_their_own_council()
        {
            using var harness = AHarness();

            Assert.Equal(2, (await harness.Service.GetTraditionalCouncilsAsync()).Count());

            harness.ConfineTo(CouncilId);

            var offered = (await harness.Service.GetTraditionalCouncilsAsync()).ToList();

            Assert.Single(offered);
            Assert.Equal(CouncilId, offered[0].Id);
        }

        /// <summary>
        /// Requirement 67's composition requirements belong to one council, so they are
        /// confined with it.
        /// </summary>
        [Fact]
        public async Task Another_councils_composition_requirements_are_not_readable()
        {
            using var harness = AHarness();

            Assert.False((await harness.Compliance.SaveRuleAsync(new CouncilCompositionRuleViewModel
            {
                TraditionalCouncilId = OtherCouncilId,
                MinimumMembers = 6,
                DeterminedBy = "Premier's determination",
            })).IsError);

            Assert.Equal(6, (await harness.Compliance.GetRuleAsync(OtherCouncilId))?.MinimumMembers);

            harness.ConfineTo(CouncilId);

            // Null rather than a blank model: a blank model is what a council of your own
            // with no requirements recorded looks like, and this is not a council of yours.
            Assert.Null(await harness.Compliance.GetRuleAsync(OtherCouncilId));

            // And the row itself, asked for directly. The assertion above passes on the
            // council lookup alone, so removing the rule from the confined list survived it:
            // the requirements were protected by the council being invisible rather than by
            // anything about the requirements. This is the entity's own filter.
            Assert.Empty(harness.Context.CouncilCompositionRules
                .Where(r => r.TraditionalCouncilId == OtherCouncilId)
                .ToList());
        }

        /// <summary>
        /// No council context at all is not the same as "confined to nothing", and the
        /// difference is what lets migrations run. The EF tooling constructs the context with
        /// no request in scope; if that were read as a confinement to an empty council, every
        /// filter would match nothing and a migration would see an empty database.
        /// </summary>
        [Fact]
        public async Task A_context_with_no_council_context_reads_everything()
        {
            using var harness = AHarness();

            await AMemberAsync(harness, CouncilId);
            await AMemberAsync(harness, OtherCouncilId, PalesasId, "Palesa", OtherVillageId);

            harness.ConfineTo(CouncilId);

            using var designTime = harness.OpenContextWithoutCouncilContext();

            Assert.Equal(2, designTime.CouncilMembers.Count());
        }

        /// <summary>
        /// An unconfined account is not a restricted one. Administrators have no council, and
        /// an empty application for them would be a worse failure than the leak.
        /// </summary>
        [Fact]
        public async Task An_unconfined_administrator_still_sees_every_council()
        {
            using var harness = AHarness();

            await AMemberAsync(harness, CouncilId);
            await AMemberAsync(harness, OtherCouncilId, PalesasId, "Palesa", OtherVillageId);

            harness.ConfineTo(CouncilId);
            Assert.Single(await harness.CouncilMembers.GetMembersAsync());

            harness.Unconfine();
            Assert.Equal(2, (await harness.CouncilMembers.GetMembersAsync()).Count());
        }

        /// <summary>
        /// Seeding and the migrations run with no user and legitimately span councils, so the
        /// confinement can be suppressed — deliberately, by the few callers that must.
        /// </summary>
        [Fact]
        public async Task Suppressing_council_filtering_lifts_the_confinement()
        {
            using var harness = AHarness();

            await AMemberAsync(harness, CouncilId);
            await AMemberAsync(harness, OtherCouncilId, PalesasId, "Palesa", OtherVillageId);

            harness.ConfineTo(CouncilId);

            Assert.Single(await harness.CouncilMembers.GetMembersAsync());

            using (harness.SuppressCouncilFiltering())
            {
                Assert.Equal(2, (await harness.CouncilMembers.GetMembersAsync()).Count());
            }

            // And it is restored on the way out, which is the whole reason the depth is
            // counted rather than a flag.
            Assert.Single(await harness.CouncilMembers.GetMembersAsync());
        }

        /// <summary>
        /// The two scopes are separate, and this is the test behind that claim. Sign-in
        /// suppresses tenant filtering because it has to find a user before any tenant is
        /// known; that must not hand the caller every council in the database as well. One
        /// shared suppression property would have done exactly that, and a mutation that
        /// shared them survived until this existed.
        /// </summary>
        [Fact]
        public async Task Suppressing_tenant_filtering_does_not_lift_the_council_confinement()
        {
            using var harness = AHarness();

            await AMemberAsync(harness, CouncilId);
            await AMemberAsync(harness, OtherCouncilId, PalesasId, "Palesa", OtherVillageId);

            harness.ConfineTo(CouncilId);

            using (harness.SuppressTenantFiltering())
            {
                Assert.Single(await harness.CouncilMembers.GetMembersAsync());
            }
        }

        /// <summary>
        /// Suppression lifts the write refusal as well as the read filter, which is the
        /// documented escape hatch for work that legitimately spans councils — reassigning a
        /// village, or a migration that has to touch every council's rows.
        /// </summary>
        /// <remarks>
        /// It is deliberately symmetrical with the tenant stamping, which honours suppression
        /// for the same reason. In practice the two conditions rarely meet: seeding and
        /// migrations run with no signed-in user, so nothing is confined and the refusal does
        /// not apply in the first place. This covers the case where they do meet, which is a
        /// confined user running a deliberate cross-council operation — and without it, a
        /// mutation that dropped the suppression check from the write path survived.
        /// </remarks>
        [Fact]
        public async Task Suppressing_council_filtering_also_lifts_the_write_refusal()
        {
            using var harness = AHarness();
            harness.ConfineTo(CouncilId);

            harness.Context.CouncilCompositionRules.Add(new CouncilCompositionRule
            {
                Id = Guid.NewGuid(),
                TraditionalCouncilId = OtherCouncilId,
                MinimumMembers = 6,
                DeterminedBy = "A deliberate cross-council operation",
            });

            using (harness.SuppressCouncilFiltering())
            {
                await harness.Context.SaveChangesAsync();
            }

            // Written, and then invisible again the moment the suppression ends - which is
            // the pair of facts that says the suppression did the work and not the absence of
            // a confinement.
            using (harness.SuppressCouncilFiltering())
            {
                Assert.Single(harness.Context.CouncilCompositionRules
                    .Where(r => r.TraditionalCouncilId == OtherCouncilId)
                    .ToList());
            }

            Assert.Empty(harness.Context.CouncilCompositionRules
                .Where(r => r.TraditionalCouncilId == OtherCouncilId)
                .ToList());
        }

        /// <summary>
        /// The council positions are configured per tenant, not per council — they have no
        /// council column, and a query filter cannot invent one. This pins the deliberate
        /// exclusion so that a later change to it has to be a decision rather than a surprise.
        /// </summary>
        [Fact]
        public async Task The_council_positions_are_shared_and_stay_visible()
        {
            using var harness = AHarness();

            var positions = (await harness.Positions.GetPositionsAsync()).Count();

            Assert.True(positions > 0);

            harness.ConfineTo(CouncilId);

            Assert.Equal(positions, (await harness.Positions.GetPositionsAsync()).Count());
        }

        #endregion

        #region Writing

        /// <summary>
        /// The write half, and the reason the read filter is not enough on its own: a form
        /// post carries the council in a hidden field, and an insert is not filtered.
        /// </summary>
        [Fact]
        public async Task Registering_a_member_into_another_council_is_refused()
        {
            using var harness = AHarness();
            harness.ConfineTo(CouncilId);

            var response = await harness.CouncilMembers.CreateTraditionalCouncilMemberAsync(
                AMembership(OtherCouncilId, PalesasId, "Palesa", OtherVillageId));

            Assert.True(response.IsError);
            Assert.Contains("your own traditional council", response.Message);

            // Refused, not hidden. The other council must not be left holding a record
            // nobody there created, which is what a read-only filter would have produced.
            harness.Unconfine();
            Assert.Empty(await harness.CouncilMembers.GetMembersAsync(OtherCouncilId));
        }

        /// <summary>
        /// The same refusal with the service taken out of the picture, which is the half that
        /// is actually load-bearing.
        /// </summary>
        /// <remarks>
        /// The test above it passes on the service's own friendly check alone, so it says
        /// nothing about the save-time guarantee behind it — a mutation that made the
        /// save-time check ignore inserts entirely survived the whole suite. That check is
        /// what covers the other four modules, every service that has not been given the
        /// friendly check, and anything written in future by code nobody has thought about
        /// yet, so it is tested on its own terms: straight at the context, as a service that
        /// forgot would write.
        /// </remarks>
        [Fact]
        public async Task An_insert_into_another_council_is_refused_without_any_service()
        {
            using var harness = AHarness();
            harness.ConfineTo(CouncilId);

            harness.Context.CouncilCompositionRules.Add(new CouncilCompositionRule
            {
                Id = Guid.NewGuid(),
                TraditionalCouncilId = OtherCouncilId,
                MinimumMembers = 6,
                DeterminedBy = "Bypassing the service",
            });

            var refusal = await Assert.ThrowsAsync<InvalidOperationException>(
                () => harness.Context.SaveChangesAsync());

            Assert.Contains("signed in to council", refusal.Message);
        }

        /// <summary>
        /// Claiming another council's row into your own, which is the case the original-value
        /// check exists for and the only one it alone can catch: the new council is yours, so
        /// the new value is innocent, and only where the row came from gives it away.
        /// </summary>
        [Fact]
        public async Task Claiming_another_councils_member_as_your_own_is_refused()
        {
            using var harness = AHarness();

            var member = await AMemberAsync(harness, OtherCouncilId, PalesasId, "Palesa", OtherVillageId);

            var stored = harness.Context.CouncilMembers.First(m => m.Id == member.Id);

            harness.ConfineTo(CouncilId);

            stored.TraditionalCouncilId = CouncilId;

            var refusal = await Assert.ThrowsAsync<InvalidOperationException>(
                () => harness.Context.SaveChangesAsync());

            Assert.Contains("signed in to council", refusal.Message);
        }

        /// <summary>
        /// The refusal says what happened. The save-time check behind it throws, and a
        /// service's generic catch turns a throw into "an unexpected error occurred", which
        /// is untrue of the most expected outcome there is.
        /// </summary>
        [Fact]
        public async Task The_refusal_is_a_message_and_not_an_unexpected_error()
        {
            using var harness = AHarness();
            harness.ConfineTo(CouncilId);

            var response = await harness.CouncilMembers.CreateTraditionalCouncilMemberAsync(
                AMembership(OtherCouncilId, PalesasId, "Palesa", OtherVillageId));

            Assert.DoesNotContain("unexpected", response.Message, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("not found", response.Message, StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>
        /// Requirement 67's requirements are a write path of their own, reached by a different
        /// form, so it gets its own refusal rather than relying on the member one.
        /// </summary>
        [Fact]
        public async Task Recording_another_councils_composition_requirements_is_refused()
        {
            using var harness = AHarness();
            harness.ConfineTo(CouncilId);

            var response = await harness.Compliance.SaveRuleAsync(new CouncilCompositionRuleViewModel
            {
                TraditionalCouncilId = OtherCouncilId,
                MinimumMembers = 6,
                DeterminedBy = "Premier's determination",
            });

            Assert.True(response.IsError);
            Assert.Contains("your own traditional council", response.Message);

            // Nothing was written: unconfined, the other council's requirements are still
            // the blank model that means "none recorded", not the six members just refused.
            harness.Unconfine();
            Assert.Null((await harness.Compliance.GetRuleAsync(OtherCouncilId))?.MinimumMembers);
        }

        /// <summary>
        /// The write a clerk is supposed to be able to make. A confinement that broke ordinary
        /// work would be removed within a week, so this is as important as the refusals.
        /// </summary>
        [Fact]
        public async Task A_confined_clerk_still_registers_members_of_their_own_council()
        {
            using var harness = AHarness();
            harness.ConfineTo(CouncilId);

            var model = AMembership(CouncilId, ThabosId, "Thabo", VillageId);

            Assert.False((await harness.CouncilMembers.CreateTraditionalCouncilMemberAsync(model)).IsError);

            Assert.Single(await harness.CouncilMembers.GetMembersAsync());
        }

        /// <summary>
        /// A confined clerk registers a member while the next membership reference is already
        /// taken by a council they cannot see.
        /// </summary>
        /// <remarks>
        /// This is the defect the HTTP pass found and no test here would have: the reference
        /// is unique per <i>tenant</i>, but once the clerk was confined, both the count it is
        /// derived from and the collision check could only see their own council. A clerk whose
        /// council held one member therefore generated the reference a member of another
        /// council already had, every candidate looked free, and the unique index refused the
        /// save as "an unexpected error" — ordinary registration, broken outright. It needed
        /// two councils whose numbering overlaps, which is the arrangement nobody thinks to
        /// arrange, so it is arranged here on purpose.
        /// </remarks>
        [Fact]
        public async Task A_confined_clerk_registers_a_member_when_another_council_holds_the_next_reference()
        {
            using var harness = AHarness();

            // Two in the other council and one in this one, so this council's own count is 1
            // while TCM-00002 and TCM-00003 are already spoken for elsewhere.
            await AMemberAsync(harness, OtherCouncilId, PalesasId, "Palesa", OtherVillageId);
            await AMemberAsync(harness, OtherCouncilId, "8502105800087", "Ntsiki", OtherVillageId);
            await AMemberAsync(harness, CouncilId);

            harness.ConfineTo(CouncilId);

            var response = await harness.CouncilMembers.CreateTraditionalCouncilMemberAsync(
                AMembership(CouncilId, "6203015800000", "Lerato", VillageId));

            Assert.False(response.IsError, response.Message);

            // And the reference it was given is genuinely free across the tenant, which is
            // what the index requires.
            using (harness.SuppressCouncilFiltering())
            {
                var references = harness.Context.CouncilMembers
                    .Select(m => m.MembershipReference)
                    .ToList();

                Assert.Equal(references.Count, references.Distinct().Count());
            }
        }

        /// <summary>
        /// Taking one of this council's rows out is as much an escape as reaching into
        /// another council's, so the save-time check reads the original value as well as the
        /// new one. Written against the context directly because no screen offers this —
        /// which is the point: the guarantee cannot depend on which screens exist today.
        /// </summary>
        [Fact]
        public async Task Moving_a_member_to_another_council_is_refused()
        {
            using var harness = AHarness();

            var member = await AMemberAsync(harness, CouncilId);

            harness.ConfineTo(CouncilId);

            var stored = harness.Context.CouncilMembers.First(m => m.Id == member.Id);
            stored.TraditionalCouncilId = OtherCouncilId;

            var refusal = await Assert.ThrowsAsync<InvalidOperationException>(
                () => harness.Context.SaveChangesAsync());

            Assert.Contains("signed in to council", refusal.Message);
        }

        /// <summary>
        /// The other direction, and the reason the save-time check reads the original value
        /// too: a row of another council's that is already being tracked — loaded before the
        /// confinement, which a long-lived context makes possible — must not become writable
        /// just because the change leaves its council alone.
        /// </summary>
        [Fact]
        public async Task A_tracked_row_of_another_council_does_not_become_writable()
        {
            using var harness = AHarness();

            var member = await AMemberAsync(harness, OtherCouncilId, PalesasId, "Palesa", OtherVillageId);

            var stored = harness.Context.CouncilMembers.First(m => m.Id == member.Id);

            harness.ConfineTo(CouncilId);

            // The council is untouched, so the new value is innocent. The original value is
            // what gives it away.
            stored.Notes = "Edited from another council.";

            var refusal = await Assert.ThrowsAsync<InvalidOperationException>(
                () => harness.Context.SaveChangesAsync());

            Assert.Contains("signed in to council", refusal.Message);
        }

        /// <summary>
        /// And the same check does not stand in the way of an administrator, who is confined
        /// to nothing and may legitimately move a record between councils.
        /// </summary>
        [Fact]
        public async Task An_unconfined_administrator_may_write_to_either_council()
        {
            using var harness = AHarness();
            harness.Unconfine();

            Assert.False((await harness.CouncilMembers.CreateTraditionalCouncilMemberAsync(
                AMembership(CouncilId, ThabosId, "Thabo", VillageId))).IsError);

            Assert.False((await harness.CouncilMembers.CreateTraditionalCouncilMemberAsync(
                AMembership(OtherCouncilId, PalesasId, "Palesa", OtherVillageId))).IsError);

            Assert.Equal(2, (await harness.CouncilMembers.GetMembersAsync()).Count());
        }

        #endregion

        #region Helpers

        /// <summary>
        /// Two councils in one tenant, each with a village, which is the arrangement the
        /// whole of Phase H is about.
        /// </summary>
        private static ServiceHarness AHarness()
        {
            var harness = new ServiceHarness();

            harness.GivenAMunicipality();
            harness.GivenACouncil(CouncilId, "Bakoena Traditional Council");
            harness.GivenACouncil(OtherCouncilId, "Batlokoa Traditional Council");
            harness.GivenAVillage(VillageId, "Tholang", CouncilId);
            harness.GivenAVillage(OtherVillageId, "Elsewhere", OtherCouncilId);
            harness.GivenTheCouncilPositions();

            return harness;
        }

        /// <summary>Registers a member and returns the model it was registered from.</summary>
        private static async Task<TraditionalCouncilMemberViewModel> AMemberAsync(
            ServiceHarness harness,
            Guid councilId,
            string idNumber = ThabosId,
            string firstName = "Thabo",
            Guid? villageId = null)
        {
            var model = AMembership(councilId, idNumber, firstName, villageId ?? VillageId);

            Assert.False((await harness.CouncilMembers.CreateTraditionalCouncilMemberAsync(model)).IsError);

            return model;
        }

        /// <summary>A membership that passes validation, on the council given.</summary>
        private static TraditionalCouncilMemberViewModel AMembership(
            Guid councilId, string idNumber, string firstName, Guid villageId)
            => new()
            {
                TraditionalCouncilId = councilId,
                VillageId = villageId,
                Title = eTitle.Mr,
                FullName = firstName,
                LastName = "Letsie",
                IDNumber = idNumber,
                Position = eTraditionalCouncilMemberPosition.Member,
                AppointmentType = eCouncilAppointmentType.Elected,
                AppointmentDate = new DateTime(2024, 1, 15),
                TermStart = new DateTime(2024, 2, 1),
                TermEnd = new DateTime(2029, 1, 31),
            };

        #endregion
    }
}
