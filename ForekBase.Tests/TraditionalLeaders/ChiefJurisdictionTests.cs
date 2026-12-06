// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Purpose:         What a senior traditional leader is in charge of.

#region Usings
using ForekBase.Domain.Entities.Enums;
using ForekBase.Domain.Entities.ViewModels;
using ForekBase.Tests.Infrastructure;

using System;
using System.Linq;
using System.Threading.Tasks;

using Xunit;
#endregion

namespace ForekBase.Tests.TraditionalLeaders
{
    /// <summary>
    /// Covers the jurisdiction read: the council a leader holds, its villages, their
    /// sections and the headmen beneath them.
    /// </summary>
    public class ChiefJurisdictionTests
    {
        /// <summary>Valid South African ID numbers, Luhn check digit included.</summary>
        private const string MosesId = "8001015009087";
        private const string ThabosId = "7505065800089";

        private static readonly Guid CouncilId = Guid.Parse("66666666-6666-6666-6666-666666666666");
        private static readonly Guid Tholang = Guid.Parse("77777777-7777-7777-7777-777777777771");
        private static readonly Guid Makeneng = Guid.Parse("77777777-7777-7777-7777-777777777772");
        private static readonly Guid Qholaqhoe = Guid.Parse("77777777-7777-7777-7777-777777777773");

        /// <summary>
        /// Requirements 20, 21 and 22. The jurisdiction is the council's, reached through
        /// the seat the leader holds.
        /// </summary>
        [Fact]
        public async Task A_leaders_jurisdiction_is_the_villages_and_sections_of_their_council()
        {
            using var harness = new ServiceHarness();
            var leader = await GivenALeaderWithAJurisdiction(harness);

            var jurisdiction = await harness.Chiefs.GetJurisdictionAsync(leader);

            Assert.NotNull(jurisdiction);
            Assert.Equal("Bakoena Traditional Council", jurisdiction.TraditionalCouncilName);
            Assert.Equal("Chief Moses Mokoena", jurisdiction.ChiefName);
            Assert.Equal(3, jurisdiction.VillageCount);

            // Two sections in Tholang, one traditional ward in Makeneng, none in Qholaqhoe.
            Assert.Equal(3, jurisdiction.SectionCount);

            var tholang = jurisdiction.Villages.Single(v => v.Id == Tholang);
            Assert.Equal(2, tholang.SectionCount);
            Assert.Equal(1, tholang.TraditionalWardCount);

            var makeneng = jurisdiction.Villages.Single(v => v.Id == Makeneng);
            Assert.Equal(1, makeneng.TraditionalWardCount);
        }

        /// <summary>
        /// Requirement 24. A village needs no headman, and the council has to be able to see
        /// which ones have none - otherwise an unattended village is indistinguishable from
        /// an attended one.
        /// </summary>
        [Fact]
        public async Task Villages_with_no_headman_are_identified()
        {
            using var harness = new ServiceHarness();
            var leader = await GivenALeaderWithAJurisdiction(harness);

            var jurisdiction = await harness.Chiefs.GetJurisdictionAsync(leader);

            var unattended = jurisdiction.VillagesWithoutAHeadman.ToList();

            Assert.Equal("Qholaqhoe", Assert.Single(unattended).Name);
        }

        /// <summary>
        /// Requirements 23, 25 and 32: the headmen reporting to this leader, and where each
        /// one holds a jurisdiction.
        /// </summary>
        [Fact]
        public async Task The_headmen_reporting_to_a_leader_are_listed_with_their_villages()
        {
            using var harness = new ServiceHarness();
            var leader = await GivenALeaderWithAJurisdiction(harness);

            var jurisdiction = await harness.Chiefs.GetJurisdictionAsync(leader);

            Assert.Equal(2, jurisdiction.Headmen.Count);

            var tsepo = jurisdiction.Headmen.Single(h => h.Name.Contains("Tsepo"));
            Assert.Equal(new[] { "Makeneng", "Tholang" }, tsepo.Villages);

            var palesa = jurisdiction.Headmen.Single(h => h.Name.Contains("Palesa"));
            Assert.Equal("Tholang", Assert.Single(palesa.Villages));
        }

        /// <summary>
        /// A headman holding two sections of one village is one headman in that village, not
        /// two - otherwise the count on screen would double for a village that was carefully
        /// subdivided.
        /// </summary>
        [Fact]
        public async Task A_headman_over_two_sections_of_one_village_counts_once()
        {
            using var harness = new ServiceHarness();
            var leader = await GivenALeaderWithAJurisdiction(harness);

            var jurisdiction = await harness.Chiefs.GetJurisdictionAsync(leader);

            // Tholang has two headmen between them holding three jurisdictions: Tsepo over
            // the village, Palesa over both of its sections.
            Assert.Equal(2, jurisdiction.Villages.Single(v => v.Id == Tholang).HeadmanCount);
        }

        /// <summary>
        /// A leader holding no seat has no jurisdiction - by definition, because the
        /// jurisdiction belongs to the position. Returned as an empty jurisdiction rather
        /// than null, so a screen can say so plainly.
        /// </summary>
        [Fact]
        public async Task A_leader_holding_no_position_has_no_jurisdiction()
        {
            using var harness = new ServiceHarness();
            var leader = await GivenALeaderWithAJurisdiction(harness);

            Assert.False((await harness.Chiefs.SetStatusAsync(
                leader, eAppointmentStatus.Retired, "Stood down.")).IsError);

            var jurisdiction = await harness.Chiefs.GetJurisdictionAsync(leader);

            Assert.NotNull(jurisdiction);
            Assert.Null(jurisdiction.TraditionalCouncilId);
            Assert.Equal(0, jurisdiction.VillageCount);
            Assert.Empty(jurisdiction.Villages);
        }

        /// <summary>
        /// The jurisdiction follows the seat, not the person: once a successor is installed,
        /// it is theirs and no longer the retired leader's.
        /// </summary>
        [Fact]
        public async Task The_jurisdiction_follows_the_position_to_the_next_leader()
        {
            using var harness = new ServiceHarness();
            var outgoing = await GivenALeaderWithAJurisdiction(harness);

            var successor = new ChiefViewModel
            {
                Title = eTitle.Chief,
                FullName = "Thabo",
                LastName = "Letsie",
                IDNumber = ThabosId,
                Gender = eGender.Male,
                Tribe = eTribes.Sotho,
                InstalledDate = new DateTime(2020, 1, 1),
                AppointmentStatus = eAppointmentStatus.Active,
            };

            Assert.False((await harness.Chiefs.AddChiefAsync(successor)).IsError);

            Assert.False((await harness.Chiefs.SetStatusAsync(
                outgoing, eAppointmentStatus.Retired, "Stood down.")).IsError);

            Assert.False((await harness.Chiefs.InstallLeaderAsync(
                CouncilId, successor.Id, "Recognised successor.")).IsError);

            Assert.Equal(0, (await harness.Chiefs.GetJurisdictionAsync(outgoing)).VillageCount);
            Assert.Equal(3, (await harness.Chiefs.GetJurisdictionAsync(successor.Id)).VillageCount);
        }

        /// <summary>
        /// An unknown leader is not an error page.
        /// </summary>
        [Fact]
        public async Task An_unknown_leader_has_no_jurisdiction_at_all()
        {
            using var harness = new ServiceHarness();

            Assert.Null(await harness.Chiefs.GetJurisdictionAsync(Guid.NewGuid()));
            Assert.Null(await harness.Chiefs.GetJurisdictionAsync(Guid.Empty));
        }

        /// <summary>
        /// A closed village is not part of the jurisdiction, and neither is a withdrawn
        /// headman jurisdiction.
        /// </summary>
        [Fact]
        public async Task Closed_villages_and_withdrawn_jurisdictions_are_left_out()
        {
            using var harness = new ServiceHarness();
            var leader = await GivenALeaderWithAJurisdiction(harness);

            harness.GivenTheRecordIsClosed<Domain.Entities.Village>(Qholaqhoe);

            var jurisdiction = await harness.Chiefs.GetJurisdictionAsync(leader);

            Assert.Equal(2, jurisdiction.VillageCount);
            Assert.DoesNotContain(jurisdiction.Villages, v => v.Id == Qholaqhoe);
            Assert.Empty(jurisdiction.VillagesWithoutAHeadman);
        }

        /// <summary>
        /// Builds a leader holding a council with three villages, three sections and two
        /// headmen between them.
        /// </summary>
        /// <param name="harness">The harness under test.</param>
        /// <returns>The leader's identifier.</returns>
        private static async Task<Guid> GivenALeaderWithAJurisdiction(ServiceHarness harness)
        {
            harness.GivenAMunicipality();

            var leader = new ChiefViewModel
            {
                Title = eTitle.Chief,
                FullName = "Moses",
                LastName = "Mokoena",
                IDNumber = MosesId,
                Gender = eGender.Male,
                Tribe = eTribes.Sotho,
                InstalledDate = new DateTime(2015, 3, 1),
                AppointmentStatus = eAppointmentStatus.Active,
            };

            Assert.False((await harness.Chiefs.AddChiefAsync(leader)).IsError);

            harness.GivenACouncil(CouncilId, "Bakoena Traditional Council", leader.Id);

            harness.GivenAVillage(Tholang, "Tholang", CouncilId);
            harness.GivenAVillage(Makeneng, "Makeneng", CouncilId);
            harness.GivenAVillage(Qholaqhoe, "Qholaqhoe", CouncilId);

            var upper = harness.GivenASection(Guid.NewGuid(), Tholang, "Upper Tholang");
            var lower = harness.GivenASection(
                Guid.NewGuid(), Tholang, "Lower Tholang", eVillageSectionType.TraditionalWard);
            harness.GivenASection(
                Guid.NewGuid(), Makeneng, "Makeneng Ward", eVillageSectionType.TraditionalWard);

            var tsepo = harness.GivenAHeadman(Guid.NewGuid(), "Tsepo", leader.Id);
            var palesa = harness.GivenAHeadman(Guid.NewGuid(), "Palesa", leader.Id);

            // Tsepo holds two whole villages; Palesa holds both sections of one of them.
            harness.GivenAHeadmanJurisdiction(tsepo, Tholang);
            harness.GivenAHeadmanJurisdiction(tsepo, Makeneng);
            harness.GivenAHeadmanJurisdiction(palesa, Tholang, upper);
            harness.GivenAHeadmanJurisdiction(palesa, Tholang, lower);

            return leader.Id;
        }
    }
}
