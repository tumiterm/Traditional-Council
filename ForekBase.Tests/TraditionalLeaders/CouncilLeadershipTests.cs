// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Purpose:         The leadership position: vacancy, installation and its own history.

#region Usings
using ForekBase.Domain.Entities.Enums;
using ForekBase.Domain.Entities.ViewModels;
using ForekBase.Tests.Infrastructure;

using Microsoft.EntityFrameworkCore;

using System;
using System.Linq;
using System.Threading.Tasks;

using Xunit;
#endregion

namespace ForekBase.Tests.TraditionalLeaders
{
    /// <summary>
    /// Covers the leadership position itself, which outlives whoever holds it: vacating it,
    /// filling it, and the history of both.
    /// </summary>
    public class CouncilLeadershipTests
    {
        /// <summary>Valid South African ID numbers, Luhn check digit included.</summary>
        private const string MosesId = "8001015009087";
        private const string ThabosId = "7505065800089";
        private const string NaledisId = "9202204720083";

        private static readonly Guid CouncilId = Guid.Parse("44444444-4444-4444-4444-444444444444");

        /// <summary>
        /// The point of the whole slice. Before this, <c>TraditionalCouncil.ChiefId</c> was
        /// required, so ending a leader's term left the council still naming them - the
        /// development database had a council led, on paper, by a retired chief.
        /// Requirement 70.
        /// </summary>
        [Fact]
        public async Task Ending_a_leaders_term_vacates_the_position_they_held()
        {
            using var harness = new ServiceHarness();
            var leader = await GivenALeaderLeadingACouncil(harness);

            Assert.Equal(leader, harness.ReloadCouncil(CouncilId).ChiefId);

            Assert.False((await harness.Chiefs.SetStatusAsync(
                leader, eAppointmentStatus.Retired, "Stood down in favour of his son.",
                new DateTime(2026, 4, 1))).IsError);

            Assert.Null(harness.ReloadCouncil(CouncilId).ChiefId);

            var vacancy = harness.Context.CouncilLeadershipChanges.AsNoTracking()
                .Single(c => c.TraditionalCouncilId == CouncilId);

            Assert.Equal(leader, vacancy.OutgoingChiefId);
            Assert.Null(vacancy.IncomingChiefId);
            Assert.Equal("Stood down in favour of his son.", vacancy.Reason);
            Assert.Equal(new DateTime(2026, 4, 1), vacancy.EffectiveOn);
            Assert.Equal("clerk@council.test", vacancy.CreatedBy);
        }

        /// <summary>
        /// A suspension does not end the term, so the suspended leader keeps the seat - which
        /// is the whole reason a regent can be appointed alongside them.
        /// </summary>
        [Fact]
        public async Task A_suspension_does_not_vacate_the_position()
        {
            using var harness = new ServiceHarness();
            var leader = await GivenALeaderLeadingACouncil(harness);

            Assert.False((await harness.Chiefs.SetStatusAsync(
                leader, eAppointmentStatus.Suspended, "Pending an inquiry.")).IsError);

            Assert.Equal(leader, harness.ReloadCouncil(CouncilId).ChiefId);
            Assert.Empty(harness.Context.CouncilLeadershipChanges.AsNoTracking());
        }

        /// <summary>
        /// Term Expired was left out of the ends-tenure set when it was first written,
        /// because it exists for councillors and a chief's appointment has no expiry. But a
        /// clerk can pick it, and a leader recorded as term-expired kept the seat.
        /// </summary>
        [Fact]
        public async Task A_term_that_expired_vacates_the_position()
        {
            using var harness = new ServiceHarness();
            var leader = await GivenALeaderLeadingACouncil(harness);

            Assert.False((await harness.Chiefs.SetStatusAsync(
                leader, eAppointmentStatus.TermExpired, "The term of office ran out.")).IsError);

            Assert.Null(harness.ReloadCouncil(CouncilId).ChiefId);
            Assert.False(harness.ReloadCouncil(CouncilId).ChiefId.HasValue);
        }

        /// <summary>
        /// Before this existed, who leads a council could not be changed at all: the create
        /// path set <c>ChiefId</c> once and the update path never touched it.
        /// </summary>
        [Fact]
        public async Task A_leader_can_be_installed_into_a_vacant_position()
        {
            using var harness = new ServiceHarness();
            var outgoing = await GivenALeaderLeadingACouncil(harness);
            var successor = await GivenALeader(harness, ThabosId, "Thabo", "Letsie");

            Assert.False((await harness.Chiefs.SetStatusAsync(
                outgoing, eAppointmentStatus.Retired, "Age.")).IsError);

            var response = await harness.Chiefs.InstallLeaderAsync(
                CouncilId, successor, "Recognised by the royal family council.", new DateTime(2026, 5, 1));

            Assert.False(response.IsError, response.Message);
            Assert.Equal(successor, harness.ReloadCouncil(CouncilId).ChiefId);

            var installation = harness.Context.CouncilLeadershipChanges.AsNoTracking()
                .Single(c => c.IncomingChiefId == successor);

            Assert.Null(installation.OutgoingChiefId);
            Assert.Equal(new DateTime(2026, 5, 1), installation.EffectiveOn);
        }

        /// <summary>
        /// Requirement 26, enforced rather than assumed. A handover that silently displaced a
        /// serving chief would leave no record of their leaving, so the order is forced: end
        /// the incumbent's term first.
        /// </summary>
        [Fact]
        public async Task A_leader_cannot_be_installed_over_a_serving_one()
        {
            using var harness = new ServiceHarness();
            var serving = await GivenALeaderLeadingACouncil(harness);
            var other = await GivenALeader(harness, ThabosId, "Thabo", "Letsie");

            var response = await harness.Chiefs.InstallLeaderAsync(CouncilId, other, "Took over.");

            Assert.True(response.IsError);
            Assert.Contains("already held", response.Message, StringComparison.OrdinalIgnoreCase);
            Assert.Equal(serving, harness.ReloadCouncil(CouncilId).ChiefId);
        }

        /// <summary>
        /// A leader who has left office cannot be put back in the seat without a new
        /// appointment, which would be a fresh record.
        /// </summary>
        [Fact]
        public async Task A_leader_who_has_left_office_cannot_be_installed()
        {
            using var harness = new ServiceHarness();
            var leader = await GivenALeaderLeadingACouncil(harness);

            Assert.False((await harness.Chiefs.SetStatusAsync(
                leader, eAppointmentStatus.Retired, "Age.")).IsError);

            var response = await harness.Chiefs.InstallLeaderAsync(CouncilId, leader, "Reinstated.");

            Assert.True(response.IsError);
            Assert.Contains("retired", response.Message, StringComparison.OrdinalIgnoreCase);
            Assert.Null(harness.ReloadCouncil(CouncilId).ChiefId);
        }

        /// <summary>
        /// One chief, one council. Enforced by a unique index filtered on occupied seats, so
        /// several councils may be vacant at once without colliding.
        /// </summary>
        [Fact]
        public async Task A_leader_cannot_hold_two_positions()
        {
            using var harness = new ServiceHarness();
            var first = await GivenALeaderLeadingACouncil(harness);

            // A second council, with a placeholder leader, whose seat is then vacated.
            var secondCouncil = Guid.Parse("55555555-5555-5555-5555-555555555555");
            var placeholder = harness.GivenAChief(Guid.NewGuid(), "Placeholder");
            harness.GivenACouncil(secondCouncil, "Amazizi Traditional Council", placeholder);

            Assert.False((await harness.Chiefs.SetStatusAsync(
                placeholder, eAppointmentStatus.Deceased, "Passed away.")).IsError);

            var response = await harness.Chiefs.InstallLeaderAsync(secondCouncil, first, "Also leads this one.");

            Assert.True(response.IsError);
            Assert.Contains("already leads", response.Message, StringComparison.OrdinalIgnoreCase);
            Assert.Null(harness.ReloadCouncil(secondCouncil).ChiefId);
        }

        /// <summary>
        /// Two councils may be vacant at the same time. The old index was a plain unique one
        /// on a required column, which could not have expressed this.
        /// </summary>
        [Fact]
        public async Task Several_positions_may_be_vacant_at_once()
        {
            using var harness = new ServiceHarness();
            var first = await GivenALeaderLeadingACouncil(harness);

            var secondCouncil = Guid.Parse("55555555-5555-5555-5555-555555555555");
            var second = await GivenALeader(harness, ThabosId, "Thabo", "Letsie");
            harness.GivenACouncil(secondCouncil, "Amazizi Traditional Council", second);

            Assert.False((await harness.Chiefs.SetStatusAsync(first, eAppointmentStatus.Retired, "Age.")).IsError);
            Assert.False((await harness.Chiefs.SetStatusAsync(second, eAppointmentStatus.Resigned, "Moved away.")).IsError);

            Assert.Null(harness.ReloadCouncil(CouncilId).ChiefId);
            Assert.Null(harness.ReloadCouncil(secondCouncil).ChiefId);

            var vacant = (await harness.Chiefs.GetVacantPositionsAsync()).ToList();

            Assert.Equal(2, vacant.Count);
        }

        /// <summary>
        /// Recognising a successor who already has a leader record is what puts them in the
        /// seat. Recognition that changes nothing on the ground is a form filled in.
        /// </summary>
        [Fact]
        public async Task Recognising_a_successor_installs_them_into_the_position()
        {
            using var harness = new ServiceHarness();
            var outgoing = await GivenALeaderLeadingACouncil(harness);
            var successor = await GivenALeader(harness, ThabosId, "Thabo", "Letsie");

            Assert.False((await harness.Chiefs.SetStatusAsync(
                outgoing, eAppointmentStatus.Retired, "Age.")).IsError);

            Assert.False((await harness.Chiefs.ProposeSuccessorAsync(new ChiefSuccessionViewModel
            {
                TraditionalCouncilId = CouncilId,
                OutgoingChiefId = outgoing,
                SuccessorName = "Thabo Letsie",
            })).IsError);

            var successionId = harness.Context.ChiefSuccessions.AsNoTracking().Single().Id;

            var response = await harness.Chiefs.SettleSuccessionAsync(
                successionId, eSuccessionStatus.Recognised, "Premier of the Free State", successor);

            Assert.False(response.IsError, response.Message);
            Assert.Equal(successor, harness.ReloadCouncil(CouncilId).ChiefId);
        }

        /// <summary>
        /// A successor recognised while the seat is still occupied is a real state: the
        /// recognition stands and the installation does not, and the clerk is told so rather
        /// than left to discover the seat never changed hands.
        /// </summary>
        [Fact]
        public async Task Recognition_stands_even_when_the_position_cannot_be_filled()
        {
            using var harness = new ServiceHarness();
            var serving = await GivenALeaderLeadingACouncil(harness);
            var successor = await GivenALeader(harness, ThabosId, "Thabo", "Letsie");

            Assert.False((await harness.Chiefs.ProposeSuccessorAsync(new ChiefSuccessionViewModel
            {
                TraditionalCouncilId = CouncilId,
                SuccessorName = "Thabo Letsie",
            })).IsError);

            var successionId = harness.Context.ChiefSuccessions.AsNoTracking().Single().Id;

            var response = await harness.Chiefs.SettleSuccessionAsync(
                successionId, eSuccessionStatus.Recognised, "Premier of the Free State", successor);

            Assert.True(response.IsError);
            Assert.Contains("Recognition was recorded", response.Message);

            harness.Context.ChangeTracker.Clear();

            // The recognition is committed; only the installation failed.
            Assert.Equal(
                eSuccessionStatus.Recognised,
                harness.Context.ChiefSuccessions.AsNoTracking().Single().Status);

            Assert.Equal(serving, harness.ReloadCouncil(CouncilId).ChiefId);
        }

        /// <summary>
        /// A successor with no leader record of their own is recognised and nothing more.
        /// That is a real state: the register says who will lead, and they are registered as
        /// a leader afterwards.
        /// </summary>
        [Fact]
        public async Task Recognising_a_successor_with_no_leader_record_fills_nothing()
        {
            using var harness = new ServiceHarness();
            var outgoing = await GivenALeaderLeadingACouncil(harness);

            Assert.False((await harness.Chiefs.SetStatusAsync(
                outgoing, eAppointmentStatus.Retired, "Age.")).IsError);

            Assert.False((await harness.Chiefs.ProposeSuccessorAsync(new ChiefSuccessionViewModel
            {
                TraditionalCouncilId = CouncilId,
                SuccessorName = "Lehlohonolo Mokoena",
            })).IsError);

            var successionId = harness.Context.ChiefSuccessions.AsNoTracking().Single().Id;

            var response = await harness.Chiefs.SettleSuccessionAsync(
                successionId, eSuccessionStatus.Recognised, "Premier of the Free State");

            Assert.False(response.IsError, response.Message);
            Assert.Null(harness.ReloadCouncil(CouncilId).ChiefId);
        }

        /// <summary>
        /// Requirements 27 and 74: the position's own history, newest first, naming who left
        /// and who arrived.
        /// </summary>
        [Fact]
        public async Task The_positions_history_reads_newest_first()
        {
            using var harness = new ServiceHarness();
            var outgoing = await GivenALeaderLeadingACouncil(harness);
            var successor = await GivenALeader(harness, ThabosId, "Thabo", "Letsie");

            Assert.False((await harness.Chiefs.SetStatusAsync(
                outgoing, eAppointmentStatus.Retired, "Age.", new DateTime(2026, 3, 1))).IsError);

            Assert.False((await harness.Chiefs.InstallLeaderAsync(
                CouncilId, successor, "Recognised successor.", new DateTime(2026, 6, 1))).IsError);

            var history = (await harness.Chiefs.GetLeadershipHistoryAsync(CouncilId)).ToList();

            Assert.Equal(2, history.Count);

            Assert.Equal("Installed", history[0].What);
            Assert.Equal("Chief Thabo Letsie", history[0].IncomingChiefName);
            Assert.Null(history[0].OutgoingChiefName);

            Assert.Equal("Vacated", history[1].What);
            Assert.Equal("Chief Moses Mokoena", history[1].OutgoingChiefName);
            Assert.Equal("Age.", history[1].Reason);
            Assert.Equal("clerk@council.test", history[1].RecordedBy);
        }

        /// <summary>
        /// A council that has never changed hands has no history, rather than an invented
        /// entry for its establishment.
        /// </summary>
        [Fact]
        public async Task A_position_that_never_changed_hands_has_no_history()
        {
            using var harness = new ServiceHarness();
            await GivenALeaderLeadingACouncil(harness);

            Assert.Empty(await harness.Chiefs.GetLeadershipHistoryAsync(CouncilId));
        }

        /// <summary>
        /// A vacated seat is a vacancy; a filled one is not.
        /// </summary>
        [Fact]
        public async Task Only_unfilled_positions_are_reported_vacant()
        {
            using var harness = new ServiceHarness();
            var outgoing = await GivenALeaderLeadingACouncil(harness);
            var successor = await GivenALeader(harness, ThabosId, "Thabo", "Letsie");

            Assert.Empty(await harness.Chiefs.GetVacantPositionsAsync());

            Assert.False((await harness.Chiefs.SetStatusAsync(
                outgoing, eAppointmentStatus.Dismissed, "Misconduct upheld.")).IsError);

            var vacancy = Assert.Single(await harness.Chiefs.GetVacantPositionsAsync());
            Assert.Equal("Bakoena Traditional Council", vacancy.DisplayText);

            Assert.False((await harness.Chiefs.InstallLeaderAsync(
                CouncilId, successor, "Recognised successor.")).IsError);

            Assert.Empty(await harness.Chiefs.GetVacantPositionsAsync());
        }

        /// <summary>
        /// Installing into a council that does not exist, or with no leader named, is
        /// refused rather than throwing.
        /// </summary>
        [Fact]
        public async Task Installing_needs_a_real_council_and_a_real_leader()
        {
            using var harness = new ServiceHarness();
            var leader = await GivenALeader(harness, NaledisId, "Naledi", "Dlamini");

            Assert.True((await harness.Chiefs.InstallLeaderAsync(Guid.Empty, leader, "x")).IsError);
            Assert.True((await harness.Chiefs.InstallLeaderAsync(CouncilId, Guid.Empty, "x")).IsError);
            Assert.True((await harness.Chiefs.InstallLeaderAsync(Guid.NewGuid(), leader, "x")).IsError);
        }

        /// <summary>Registers a traditional leader through the service.</summary>
        /// <param name="harness">The harness under test.</param>
        /// <param name="idNumber">The leader's ID number.</param>
        /// <param name="givenName">The leader's given name.</param>
        /// <param name="surname">The leader's surname.</param>
        /// <returns>The leader's identifier.</returns>
        private static async Task<Guid> GivenALeader(
            ServiceHarness harness, string idNumber, string givenName, string surname)
        {
            var leader = new ChiefViewModel
            {
                Title = eTitle.Chief,
                FullName = givenName,
                LastName = surname,
                IDNumber = idNumber,
                Gender = eGender.Male,
                Tribe = eTribes.Sotho,
                InstalledDate = new DateTime(2015, 3, 1),
                AppointmentStatus = eAppointmentStatus.Active,
            };

            var response = await harness.Chiefs.AddChiefAsync(leader);

            Assert.False(response.IsError, response.Message);

            return leader.Id;
        }

        /// <summary>
        /// Registers a leader and gives them a council to lead.
        /// </summary>
        /// <param name="harness">The harness under test.</param>
        /// <returns>The leader's identifier.</returns>
        private static async Task<Guid> GivenALeaderLeadingACouncil(ServiceHarness harness)
        {
            harness.GivenAMunicipality();

            var leader = await GivenALeader(harness, MosesId, "Moses", "Mokoena");

            harness.GivenACouncil(CouncilId, "Bakoena Traditional Council", leader);

            return leader;
        }
    }
}
