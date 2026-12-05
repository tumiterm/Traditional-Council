// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Purpose:         Standing, succession and history for senior traditional leaders.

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
    /// Covers a traditional leader's standing, the succession of a leadership position and
    /// the history both of those leave behind.
    /// </summary>
    public class ChiefStatusAndSuccessionTests
    {
        /// <summary>Valid South African ID numbers, Luhn check digit included.</summary>
        private const string MosesId = "8001015009087";
        private const string ThabosId = "7505065800089";

        private static readonly Guid CouncilId = Guid.Parse("33333333-3333-3333-3333-333333333333");

        /// <summary>
        /// A traditional leadership removal is more likely than most to be questioned
        /// later, and one with nothing on record cannot be answered for. Requirement 68.
        /// </summary>
        [Fact]
        public async Task Ending_a_term_of_office_requires_a_reason()
        {
            using var harness = new ServiceHarness();
            var leader = await GivenALeader(harness, MosesId, "Moses", "Mokoena");

            var response = await harness.Chiefs.SetStatusAsync(leader, eAppointmentStatus.Dismissed, null);

            Assert.True(response.IsError);
            Assert.Contains("reason", response.Message, StringComparison.OrdinalIgnoreCase);

            var stored = harness.Context.Chief.AsNoTracking().Single(c => c.Id == leader);
            Assert.Equal(eAppointmentStatus.Active, stored.AppointmentStatus);
        }

        /// <summary>
        /// Requirements 67, 69 and 70: the change is recorded with its reason and date, and
        /// the leader drops out of the register of serving leaders, which is what leaves the
        /// position vacant.
        /// </summary>
        [Fact]
        public async Task Retiring_a_leader_is_recorded_and_leaves_the_position_vacant()
        {
            using var harness = new ServiceHarness();
            var leader = await GivenALeader(harness, MosesId, "Moses", "Mokoena");

            var response = await harness.Chiefs.SetStatusAsync(
                leader,
                eAppointmentStatus.Retired,
                "  Stood down in favour of his son.  ",
                new DateTime(2026, 4, 1));

            Assert.False(response.IsError, response.Message);

            harness.Context.ChangeTracker.Clear();
            var stored = harness.Context.Chief.AsNoTracking().Single(c => c.Id == leader);

            Assert.Equal(eAppointmentStatus.Retired, stored.AppointmentStatus);
            Assert.False(stored.IsActive);

            var change = harness.Context.ChiefChanges.AsNoTracking().Single(c => c.ChiefId == leader);

            Assert.Equal(eChiefChangeType.Status, change.ChangeType);
            Assert.Equal("Active", change.PreviousValue);
            Assert.Equal("Retired", change.NewValue);
            Assert.Equal("Stood down in favour of his son.", change.Reason);
            Assert.Equal(new DateTime(2026, 4, 1), change.EffectiveOn);
            Assert.Equal("clerk@council.test", change.CreatedBy);

            Assert.Empty(await harness.Chiefs.GetAllChiefsAsync());
        }

        /// <summary>
        /// A suspended leader still holds the position - which is precisely why a regent can
        /// be appointed alongside them - so a suspension must not retire them out of the
        /// register the way a dismissal does.
        /// </summary>
        [Fact]
        public async Task A_suspension_does_not_end_a_leaders_term()
        {
            using var harness = new ServiceHarness();
            var leader = await GivenALeader(harness, MosesId, "Moses", "Mokoena");

            var response = await harness.Chiefs.SetStatusAsync(leader, eAppointmentStatus.Suspended, null);

            Assert.False(response.IsError, response.Message);

            harness.Context.ChangeTracker.Clear();
            var stored = harness.Context.Chief.AsNoTracking().Single(c => c.Id == leader);

            Assert.Equal(eAppointmentStatus.Suspended, stored.AppointmentStatus);
            Assert.True(stored.IsActive);
            Assert.Single(await harness.Chiefs.GetAllChiefsAsync());
        }

        /// <summary>
        /// Recording the standing a leader already has would add a history entry saying
        /// nothing changed.
        /// </summary>
        [Fact]
        public async Task Recording_the_standing_a_leader_already_has_is_refused()
        {
            using var harness = new ServiceHarness();
            var leader = await GivenALeader(harness, MosesId, "Moses", "Mokoena");

            var response = await harness.Chiefs.SetStatusAsync(leader, eAppointmentStatus.Active, null);

            Assert.True(response.IsError);
            Assert.Contains("already", response.Message, StringComparison.OrdinalIgnoreCase);
            Assert.Empty(harness.Context.ChiefChanges.AsNoTracking());
        }

        /// <summary>
        /// Requirement 73. A proposed successor and a recognised one are not the same thing;
        /// conflating them is how a contested succession becomes a fact in the register. The
        /// status is <see cref="BindNeverAttribute"/>-protected on the way in and the service
        /// forces it as well, so a posted status cannot promote anybody.
        /// </summary>
        [Fact]
        public async Task A_successor_is_recorded_as_proposed_whatever_was_posted()
        {
            using var harness = new ServiceHarness();
            await GivenACouncil(harness);

            var response = await harness.Chiefs.ProposeSuccessorAsync(new ChiefSuccessionViewModel
            {
                TraditionalCouncilId = CouncilId,
                SuccessorName = "  Lehlohonolo Mokoena  ",
                BasisOfClaim = "Eldest son",
                Status = eSuccessionStatus.Recognised,
                ProposedOn = new DateTime(2026, 2, 14),
            });

            Assert.False(response.IsError, response.Message);

            var stored = harness.Context.ChiefSuccessions.AsNoTracking().Single();

            Assert.Equal(eSuccessionStatus.Proposed, stored.Status);
            Assert.Equal("Lehlohonolo Mokoena", stored.SuccessorName);
            Assert.Null(stored.RecognisedOn);
            Assert.Null(stored.RecognisedBy);
        }

        /// <summary>
        /// Two names standing for one position at once is a dispute, and the register should
        /// say so rather than quietly hold both as pending.
        /// </summary>
        [Fact]
        public async Task A_second_successor_cannot_be_proposed_while_one_is_pending()
        {
            using var harness = new ServiceHarness();
            await GivenACouncil(harness);

            Assert.False((await harness.Chiefs.ProposeSuccessorAsync(AProposal("Lehlohonolo Mokoena"))).IsError);

            var second = await harness.Chiefs.ProposeSuccessorAsync(AProposal("Tshepo Mokoena"));

            Assert.True(second.IsError);
            Assert.Single(harness.Context.ChiefSuccessions.AsNoTracking());
        }

        /// <summary>
        /// Once the first proposal is settled the position is open to another name, which is
        /// what a declined or disputed succession has to allow for.
        /// </summary>
        [Fact]
        public async Task A_settled_succession_frees_the_position_for_another_name()
        {
            using var harness = new ServiceHarness();
            await GivenACouncil(harness);

            Assert.False((await harness.Chiefs.ProposeSuccessorAsync(AProposal("Lehlohonolo Mokoena"))).IsError);

            var first = harness.Context.ChiefSuccessions.AsNoTracking().Single().Id;

            Assert.False((await harness.Chiefs.SettleSuccessionAsync(
                first, eSuccessionStatus.Declined, "Royal family council")).IsError);

            var second = await harness.Chiefs.ProposeSuccessorAsync(AProposal("Tshepo Mokoena"));

            Assert.False(second.IsError, second.Message);
            Assert.Equal(2, harness.Context.ChiefSuccessions.AsNoTracking().Count());
        }

        /// <summary>
        /// Recognition that names no authority cannot be answered for later.
        /// </summary>
        [Fact]
        public async Task Recognition_requires_the_recognising_authority()
        {
            using var harness = new ServiceHarness();
            await GivenACouncil(harness);

            Assert.False((await harness.Chiefs.ProposeSuccessorAsync(AProposal("Lehlohonolo Mokoena"))).IsError);
            var id = harness.Context.ChiefSuccessions.AsNoTracking().Single().Id;

            var response = await harness.Chiefs.SettleSuccessionAsync(id, eSuccessionStatus.Recognised, "   ");

            Assert.True(response.IsError);

            harness.Context.ChangeTracker.Clear();
            Assert.Equal(
                eSuccessionStatus.Proposed,
                harness.Context.ChiefSuccessions.AsNoTracking().Single().Status);
        }

        /// <summary>
        /// Recognition carries a date; a refusal does not, because nothing was recognised.
        /// </summary>
        [Theory]
        [InlineData(eSuccessionStatus.Recognised, true)]
        [InlineData(eSuccessionStatus.Declined, false)]
        [InlineData(eSuccessionStatus.Disputed, false)]
        public async Task Only_recognition_records_a_recognition_date(eSuccessionStatus decision, bool expectADate)
        {
            using var harness = new ServiceHarness();
            await GivenACouncil(harness);

            Assert.False((await harness.Chiefs.ProposeSuccessorAsync(AProposal("Lehlohonolo Mokoena"))).IsError);
            var id = harness.Context.ChiefSuccessions.AsNoTracking().Single().Id;

            var response = await harness.Chiefs.SettleSuccessionAsync(
                id, decision, "Premier of the Free State", decidedOn: new DateTime(2026, 6, 1));

            Assert.False(response.IsError, response.Message);

            harness.Context.ChangeTracker.Clear();
            var stored = harness.Context.ChiefSuccessions.AsNoTracking().Single();

            Assert.Equal(decision, stored.Status);
            Assert.Equal("Premier of the Free State", stored.RecognisedBy);

            if (expectADate)
            {
                Assert.Equal(new DateTime(2026, 6, 1), stored.RecognisedOn);
            }
            else
            {
                Assert.Null(stored.RecognisedOn);
            }
        }

        /// <summary>
        /// A decision already taken is not re-taken: recognition cannot be quietly reversed
        /// by sending the form again.
        /// </summary>
        [Fact]
        public async Task A_settled_succession_cannot_be_settled_again()
        {
            using var harness = new ServiceHarness();
            await GivenACouncil(harness);

            Assert.False((await harness.Chiefs.ProposeSuccessorAsync(AProposal("Lehlohonolo Mokoena"))).IsError);
            var id = harness.Context.ChiefSuccessions.AsNoTracking().Single().Id;

            Assert.False((await harness.Chiefs.SettleSuccessionAsync(
                id, eSuccessionStatus.Recognised, "Premier of the Free State")).IsError);

            var again = await harness.Chiefs.SettleSuccessionAsync(
                id, eSuccessionStatus.Declined, "Royal family council");

            Assert.True(again.IsError);

            harness.Context.ChangeTracker.Clear();
            Assert.Equal(
                eSuccessionStatus.Recognised,
                harness.Context.ChiefSuccessions.AsNoTracking().Single().Status);
        }

        /// <summary>
        /// "Proposed" is where a succession starts, not a decision that can be made about
        /// it, so settling one back to proposed is refused.
        /// </summary>
        [Fact]
        public async Task A_succession_cannot_be_settled_as_proposed()
        {
            using var harness = new ServiceHarness();
            await GivenACouncil(harness);

            Assert.False((await harness.Chiefs.ProposeSuccessorAsync(AProposal("Lehlohonolo Mokoena"))).IsError);
            var id = harness.Context.ChiefSuccessions.AsNoTracking().Single().Id;

            Assert.True((await harness.Chiefs.SettleSuccessionAsync(
                id, eSuccessionStatus.Proposed, "Royal family council")).IsError);
        }

        /// <summary>
        /// A succession must belong to a leadership position that exists.
        /// </summary>
        [Fact]
        public async Task A_successor_cannot_be_proposed_for_a_council_that_does_not_exist()
        {
            using var harness = new ServiceHarness();

            var response = await harness.Chiefs.ProposeSuccessorAsync(AProposal("Lehlohonolo Mokoena"));

            Assert.True(response.IsError);
            Assert.Empty(harness.Context.ChiefSuccessions.AsNoTracking());
        }

        /// <summary>
        /// Requirements 74 and 75: the history reads newest first and carries the reason and
        /// the clerk who recorded each entry.
        /// </summary>
        [Fact]
        public async Task The_history_reads_newest_first()
        {
            using var harness = new ServiceHarness();
            var leader = await GivenALeader(harness, MosesId, "Moses", "Mokoena");

            Assert.False((await harness.Chiefs.SetStatusAsync(
                leader, eAppointmentStatus.Suspended, "Pending an inquiry.", new DateTime(2026, 1, 10))).IsError);

            Assert.False((await harness.Chiefs.SetStatusAsync(
                leader, eAppointmentStatus.Dismissed, "Inquiry upheld the complaint.", new DateTime(2026, 5, 20))).IsError);

            var history = (await harness.Chiefs.GetHistoryAsync(leader)).ToList();

            Assert.Equal(2, history.Count);
            Assert.Equal(new DateTime(2026, 5, 20), history[0].On);
            Assert.Equal("Inquiry upheld the complaint.", history[0].Reason);
            Assert.Equal(new DateTime(2026, 1, 10), history[1].On);
            Assert.Equal("clerk@council.test", history[1].RecordedBy);
        }

        /// <summary>
        /// One leader's history is not another's.
        /// </summary>
        [Fact]
        public async Task A_leaders_history_holds_only_their_own_changes()
        {
            using var harness = new ServiceHarness();
            var moses = await GivenALeader(harness, MosesId, "Moses", "Mokoena");
            var thabo = await GivenALeader(harness, ThabosId, "Thabo", "Letsie");

            Assert.False((await harness.Chiefs.SetStatusAsync(
                moses, eAppointmentStatus.Suspended, "Pending an inquiry.")).IsError);

            Assert.Single(await harness.Chiefs.GetHistoryAsync(moses));
            Assert.Empty(await harness.Chiefs.GetHistoryAsync(thabo));
        }

        /// <summary>
        /// The listing a screen reads shows the position, the outgoing leader and where the
        /// succession stands.
        /// </summary>
        [Fact]
        public async Task A_successions_listing_names_the_position_and_the_outgoing_leader()
        {
            using var harness = new ServiceHarness();
            var outgoing = await GivenALeader(harness, MosesId, "Moses", "Mokoena");
            await GivenACouncil(harness);

            Assert.False((await harness.Chiefs.ProposeSuccessorAsync(new ChiefSuccessionViewModel
            {
                TraditionalCouncilId = CouncilId,
                OutgoingChiefId = outgoing,
                SuccessorName = "Lehlohonolo Mokoena",
            })).IsError);

            var listed = Assert.Single(await harness.Chiefs.GetSuccessionsAsync());

            Assert.Equal("Bakoena Traditional Council", listed.TraditionalCouncilName);
            Assert.Equal("Chief Moses Mokoena", listed.OutgoingChiefName);
            Assert.Equal(eSuccessionStatus.Proposed, listed.Status);
        }

        /// <summary>Builds a proposal for the council these tests use.</summary>
        /// <param name="successorName">The successor's name.</param>
        /// <returns>The proposal.</returns>
        private static ChiefSuccessionViewModel AProposal(string successorName)
            => new()
            {
                TraditionalCouncilId = CouncilId,
                SuccessorName = successorName,
            };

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

        /// <summary>Adds the leadership position these tests succeed to.</summary>
        /// <param name="harness">The harness under test.</param>
        private static async Task GivenACouncil(ServiceHarness harness)
        {
            harness.GivenAMunicipality();

            var chief = harness.GivenAChief(Guid.NewGuid(), "Placeholder");

            harness.GivenACouncil(CouncilId, "Bakoena Traditional Council", chief);

            await Task.CompletedTask;
        }
    }
}
