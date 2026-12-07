// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Purpose:         A council's committees and subcommittees, and the seats on them.

#region Usings
using ForekBase.Domain.Entities;
using ForekBase.Domain.Entities.Enums;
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
    /// Covers Module 03 Phase F: requirements 22 and 23, and the committee half of 70.
    /// </summary>
    /// <remarks>
    /// What the module could not do before this. There was no committee anywhere in the
    /// codebase, so a council could record who its members were and which offices they held,
    /// but not that six of them sit on the finance committee and one of them chairs it -
    /// requirement 22 had nowhere to live and requirement 23, the positions within a
    /// committee, nothing to be a position within. Requirement 70 asks the member's profile
    /// to consolidate what the person does on the council, and could only ever answer half of
    /// that while the committees did not exist.
    /// </remarks>
    public class CouncilCommitteeTests
    {
        private const string ThabosId = "7505065800089";
        private const string PalesasId = "8001015009087";
        private const string DineosId = "7506155800005";

        private static readonly Guid CouncilId = Guid.Parse("33333333-3333-3333-3333-33333333333a");
        private static readonly Guid OtherCouncilId = Guid.Parse("33333333-3333-3333-3333-33333333333b");
        private static readonly Guid VillageId = Guid.Parse("55555555-5555-5555-5555-55555555555a");

        private static readonly DateTime Established = new(2025, 3, 1);

        #region Establishing a committee

        /// <summary>
        /// Requirement 22. A council establishes a committee, which nothing could record.
        /// </summary>
        [Fact]
        public async Task A_council_establishes_a_committee()
        {
            using var harness = AHarness();

            var response = await harness.Committees.SaveCommitteeAsync(new CouncilCommitteeViewModel
            {
                TraditionalCouncilId = CouncilId,
                Name = "Finance Committee",
                TermsOfReference = "Oversees the council's books.",
                EstablishedOn = Established,
            });

            Assert.False(response.IsError, response.Message);
            Assert.Contains("Bakoena Traditional Council", response.Message);

            var stored = harness.Context.CouncilCommittees.AsNoTracking()
                .Single(c => c.Name == "Finance Committee");

            Assert.Equal(CouncilId, stored.TraditionalCouncilId);
            Assert.Null(stored.ParentCommitteeId);
            Assert.Null(stored.DisbandedOn);
            Assert.Equal(Established, stored.EstablishedOn);
            Assert.Equal("Oversees the council's books.", stored.TermsOfReference);
            Assert.Equal("clerk@council.test", stored.CreatedBy);
        }

        /// <summary>
        /// Two committees of one council sharing a name would make every reference to either
        /// of them ambiguous - which seat belongs to which finance committee.
        /// </summary>
        [Fact]
        public async Task A_committee_name_is_not_used_twice_in_one_council()
        {
            using var harness = AHarness();
            await ACommitteeAsync(harness, "Finance Committee");

            var response = await harness.Committees.SaveCommitteeAsync(new CouncilCommitteeViewModel
            {
                TraditionalCouncilId = CouncilId,
                Name = "Finance Committee",
                EstablishedOn = Established,
            });

            Assert.True(response.IsError);
            Assert.Contains("already has a committee called", response.Message);
            Assert.Single(harness.Context.CouncilCommittees.AsNoTracking());
        }

        /// <summary>
        /// The name is only taken within the council. Two councils each having a finance
        /// committee is the ordinary case, not a clash.
        /// </summary>
        [Fact]
        public async Task Two_councils_may_each_have_a_committee_of_the_same_name()
        {
            using var harness = AHarness();
            await ACommitteeAsync(harness, "Finance Committee");

            var response = await harness.Committees.SaveCommitteeAsync(new CouncilCommitteeViewModel
            {
                TraditionalCouncilId = OtherCouncilId,
                Name = "Finance Committee",
                EstablishedOn = Established,
            });

            Assert.False(response.IsError, response.Message);
            Assert.Equal(2, harness.Context.CouncilCommittees.AsNoTracking().Count());
        }

        /// <summary>
        /// A committee established tomorrow does not exist yet, and every seat on it would
        /// have to start before the committee did.
        /// </summary>
        [Fact]
        public async Task A_committee_is_not_established_in_the_future()
        {
            using var harness = AHarness();

            var response = await harness.Committees.SaveCommitteeAsync(new CouncilCommitteeViewModel
            {
                TraditionalCouncilId = CouncilId,
                Name = "Finance Committee",
                EstablishedOn = DateTime.UtcNow.Date.AddDays(1),
            });

            Assert.True(response.IsError);
            Assert.Contains("future", response.Message);
            Assert.Empty(harness.Context.CouncilCommittees.AsNoTracking());
        }

        /// <summary>A committee with no name cannot be referred to at all.</summary>
        [Fact]
        public async Task A_committee_needs_a_name()
        {
            using var harness = AHarness();

            var response = await harness.Committees.SaveCommitteeAsync(new CouncilCommitteeViewModel
            {
                TraditionalCouncilId = CouncilId,
                Name = "   ",
                EstablishedOn = Established,
            });

            Assert.True(response.IsError);
            Assert.Contains("name", response.Message);
        }

        /// <summary>
        /// Phase H. A clerk confined to one council may not establish a committee on another
        /// council's behalf, which is the same refusal every other write path in the module
        /// makes and the reason this service takes the council context at all.
        /// </summary>
        [Fact]
        public async Task A_confined_clerk_cannot_establish_another_councils_committee()
        {
            using var harness = AHarness();
            harness.ConfineTo(CouncilId);

            var response = await harness.Committees.SaveCommitteeAsync(new CouncilCommitteeViewModel
            {
                TraditionalCouncilId = OtherCouncilId,
                Name = "Finance Committee",
                EstablishedOn = Established,
            });

            Assert.True(response.IsError);
            Assert.Empty(harness.Context.CouncilCommittees.IgnoreQueryFilters().AsNoTracking());
        }

        /// <summary>The terms of reference and the name are corrected in place.</summary>
        [Fact]
        public async Task A_committee_is_corrected()
        {
            using var harness = AHarness();
            var id = await ACommitteeAsync(harness, "Finance Comittee");

            var response = await harness.Committees.SaveCommitteeAsync(new CouncilCommitteeViewModel
            {
                Id = id,
                TraditionalCouncilId = CouncilId,
                Name = "Finance Committee",
                TermsOfReference = "Oversees the books.",
                EstablishedOn = Established,
            });

            Assert.False(response.IsError, response.Message);

            harness.Context.ChangeTracker.Clear();

            var stored = harness.Context.CouncilCommittees.AsNoTracking().Single();

            Assert.Equal("Finance Committee", stored.Name);
            Assert.Equal("Oversees the books.", stored.TermsOfReference);
        }

        #endregion

        #region Subcommittees

        /// <summary>
        /// Requirement 23. A subcommittee is a committee with a parent, and is returned under
        /// that parent rather than beside it.
        /// </summary>
        [Fact]
        public async Task A_committee_has_a_subcommittee()
        {
            using var harness = AHarness();
            var parentId = await ACommitteeAsync(harness, "Finance Committee");

            var response = await harness.Committees.SaveCommitteeAsync(new CouncilCommitteeViewModel
            {
                TraditionalCouncilId = CouncilId,
                ParentCommitteeId = parentId,
                Name = "Audit Subcommittee",
                EstablishedOn = Established,
            });

            Assert.False(response.IsError, response.Message);

            var committees = (await harness.Committees.GetCommitteesAsync(CouncilId)).ToList();

            var parent = Assert.Single(committees);

            Assert.Equal("Finance Committee", parent.Name);

            var sub = Assert.Single(parent.Subcommittees);

            // A subcommittee carries its own seats too, because the screen renders it with
            // the same partial as its parent.
            Assert.NotNull(sub.Seats);
            Assert.Equal("Audit Subcommittee", sub.Name);
            Assert.Equal(parentId, sub.ParentCommitteeId);
            Assert.Equal("Finance Committee", sub.ParentCommitteeName);
        }

        /// <summary>
        /// One level only. A self-referencing table with no depth limit admits a chain as long
        /// as anybody cares to build, and every screen that renders the structure then has to
        /// defend itself against a cycle.
        /// </summary>
        [Fact]
        public async Task A_subcommittee_has_no_subcommittees_of_its_own()
        {
            using var harness = AHarness();
            var parentId = await ACommitteeAsync(harness, "Finance Committee");
            var subId = await ACommitteeAsync(harness, "Audit Subcommittee", parentId);

            var response = await harness.Committees.SaveCommitteeAsync(new CouncilCommitteeViewModel
            {
                TraditionalCouncilId = CouncilId,
                ParentCommitteeId = subId,
                Name = "Audit Working Group",
                EstablishedOn = Established,
            });

            Assert.True(response.IsError);
            Assert.Contains("itself a subcommittee", response.Message);
        }

        /// <summary>
        /// A committee of one council under a committee of another would be answerable to a
        /// body with no standing over it, and its seats would point at memberships of two
        /// different councils.
        /// </summary>
        [Fact]
        public async Task A_subcommittees_parent_belongs_to_the_same_council()
        {
            using var harness = AHarness();

            var theirs = await harness.Committees.SaveCommitteeAsync(new CouncilCommitteeViewModel
            {
                TraditionalCouncilId = OtherCouncilId,
                Name = "Their Finance Committee",
                EstablishedOn = Established,
            });

            Assert.False(theirs.IsError, theirs.Message);

            var parentId = harness.Context.CouncilCommittees.AsNoTracking()
                .Single(c => c.Name == "Their Finance Committee").Id;

            var response = await harness.Committees.SaveCommitteeAsync(new CouncilCommitteeViewModel
            {
                TraditionalCouncilId = CouncilId,
                ParentCommitteeId = parentId,
                Name = "Our Audit Subcommittee",
                EstablishedOn = Established,
            });

            Assert.True(response.IsError);
            Assert.Contains("same traditional council", response.Message);
        }

        /// <summary>A committee filed under itself would be its own ancestor.</summary>
        [Fact]
        public async Task A_committee_is_not_a_subcommittee_of_itself()
        {
            using var harness = AHarness();
            var id = await ACommitteeAsync(harness, "Finance Committee");

            var response = await harness.Committees.SaveCommitteeAsync(new CouncilCommitteeViewModel
            {
                Id = id,
                TraditionalCouncilId = CouncilId,
                ParentCommitteeId = id,
                Name = "Finance Committee",
                EstablishedOn = Established,
            });

            Assert.True(response.IsError);
            Assert.Contains("subcommittee of itself", response.Message);
        }

        /// <summary>
        /// The other direction of the one-level rule: a committee that already has children
        /// cannot be moved under a parent, which would leave its children two levels down.
        /// </summary>
        [Fact]
        public async Task A_committee_with_subcommittees_does_not_become_one()
        {
            using var harness = AHarness();
            var parentId = await ACommitteeAsync(harness, "Finance Committee");
            await ACommitteeAsync(harness, "Audit Subcommittee", parentId);
            var otherId = await ACommitteeAsync(harness, "Land Committee");

            var response = await harness.Committees.SaveCommitteeAsync(new CouncilCommitteeViewModel
            {
                Id = parentId,
                TraditionalCouncilId = CouncilId,
                ParentCommitteeId = otherId,
                Name = "Finance Committee",
                EstablishedOn = Established,
            });

            Assert.True(response.IsError);
            Assert.Contains("subcommittees of its own", response.Message);
        }

        /// <summary>
        /// Nothing is filed under a committee that no longer exists. A subcommittee of a
        /// disbanded parent would be answerable to a body that has been dissolved.
        /// </summary>
        [Fact]
        public async Task A_disbanded_committee_takes_no_subcommittees()
        {
            using var harness = AHarness();
            var parentId = await ACommitteeAsync(harness, "Finance Committee");

            var disbanded = await harness.Committees.DisbandCommitteeAsync(
                parentId, Established.AddYears(1), "Dissolved.");

            Assert.False(disbanded.IsError, disbanded.Message);

            harness.Context.ChangeTracker.Clear();

            var response = await harness.Committees.SaveCommitteeAsync(new CouncilCommitteeViewModel
            {
                TraditionalCouncilId = CouncilId,
                ParentCommitteeId = parentId,
                Name = "Audit Subcommittee",

                // After the parent was disbanded but still in the past: a date in the future
                // is refused earlier, by a different guard, which would make this test pass
                // for the wrong reason.
                EstablishedOn = Established.AddYears(1).AddMonths(3),
            });

            Assert.True(response.IsError);
            Assert.Contains("nothing can be filed under it", response.Message);
        }

        #endregion

        #region Seats

        /// <summary>
        /// Requirements 22 and 23. A member is seated on a committee in a position within it,
        /// and the denormalised columns the unique indexes need are written from the records
        /// rather than from what was posted.
        /// </summary>
        [Fact]
        public async Task A_member_is_seated_on_a_committee()
        {
            using var harness = AHarness();
            var committeeId = await ACommitteeAsync(harness, "Finance Committee");
            var memberId = await AMemberAsync(harness);

            var response = await harness.Committees.AssignSeatAsync(new CouncilCommitteeSeatViewModel
            {
                CouncilCommitteeId = committeeId,
                TraditionalCouncilMemberId = memberId,
                Position = eCommitteePosition.Chairperson,
                ServedFrom = Established,
            });

            Assert.False(response.IsError, response.Message);

            var seat = harness.Context.CouncilCommitteeMembers.AsNoTracking().Single();

            Assert.Equal(committeeId, seat.CouncilCommitteeId);
            Assert.Equal(memberId, seat.TraditionalCouncilMemberId);
            Assert.Equal(eCommitteePosition.Chairperson, seat.Position);
            Assert.Null(seat.ServedUntil);

            // Both written by the service: the council from the committee, the flag from the
            // position's own rule. A posted form that got either wrong would defeat the
            // filtered unique index that depends on them.
            Assert.Equal(CouncilId, seat.TraditionalCouncilId);
            Assert.True(seat.IsSingleOccupant);
        }

        /// <summary>
        /// Requirement 23's occupancy rule. Two chairpersons at once is not a committee with
        /// two chairs, it is a record that cannot say who chairs it.
        /// </summary>
        [Fact]
        public async Task A_committee_has_one_chairperson_at_a_time()
        {
            using var harness = AHarness();
            var committeeId = await ACommitteeAsync(harness, "Finance Committee");
            var first = await AMemberAsync(harness);
            var second = await AMemberAsync(
                harness, PalesasId, "Palesa", eTraditionalCouncilMemberPosition.Secretary);

            await ASeatAsync(harness, committeeId, first, eCommitteePosition.Chairperson);

            var response = await harness.Committees.AssignSeatAsync(new CouncilCommitteeSeatViewModel
            {
                CouncilCommitteeId = committeeId,
                TraditionalCouncilMemberId = second,
                Position = eCommitteePosition.Chairperson,
                ServedFrom = Established,
            });

            Assert.True(response.IsError);
            Assert.Contains("already has a chairperson", response.Message);
            Assert.Single(harness.Context.CouncilCommitteeMembers.AsNoTracking());
        }

        /// <summary>
        /// Occupancy is within a committee, not within the council. The same position on two
        /// committees is two different seats, and refusing it would stop a council seating the
        /// same office on each of its committees.
        /// </summary>
        [Fact]
        public async Task Two_committees_may_each_have_a_chairperson()
        {
            using var harness = AHarness();
            var finance = await ACommitteeAsync(harness, "Finance Committee");
            var land = await ACommitteeAsync(harness, "Land Committee");
            var first = await AMemberAsync(harness);
            var second = await AMemberAsync(
                harness, PalesasId, "Palesa", eTraditionalCouncilMemberPosition.Secretary);

            await ASeatAsync(harness, finance, first, eCommitteePosition.Chairperson);

            var response = await harness.Committees.AssignSeatAsync(new CouncilCommitteeSeatViewModel
            {
                CouncilCommitteeId = land,
                TraditionalCouncilMemberId = second,
                Position = eCommitteePosition.Chairperson,
                ServedFrom = Established,
            });

            Assert.False(response.IsError, response.Message);
            Assert.Equal(2, harness.Context.CouncilCommitteeMembers.AsNoTracking().Count());
        }

        /// <summary>
        /// A member sits on a committee once. Two open seats for one person would show them
        /// twice in the membership and leave the committee's size wrong.
        /// </summary>
        [Fact]
        public async Task A_member_sits_on_one_committee_once()
        {
            using var harness = AHarness();
            var committeeId = await ACommitteeAsync(harness, "Finance Committee");
            var memberId = await AMemberAsync(harness);

            await ASeatAsync(harness, committeeId, memberId, eCommitteePosition.Member);

            var response = await harness.Committees.AssignSeatAsync(new CouncilCommitteeSeatViewModel
            {
                CouncilCommitteeId = committeeId,
                TraditionalCouncilMemberId = memberId,
                Position = eCommitteePosition.Secretary,
                ServedFrom = Established,
            });

            Assert.True(response.IsError);
            Assert.Contains("already sits on", response.Message);
        }

        /// <summary>
        /// A committee of this council is sat on by members of this council. Without the
        /// refusal the committee appears to be made up of people who have no standing on the
        /// council that formed it.
        /// </summary>
        [Fact]
        public async Task A_member_of_another_council_is_not_seated()
        {
            using var harness = AHarness();
            var committeeId = await ACommitteeAsync(harness, "Finance Committee");
            var outsider = await AMemberAsync(
                harness, DineosId, "Dineo", councilId: OtherCouncilId);

            var response = await harness.Committees.AssignSeatAsync(new CouncilCommitteeSeatViewModel
            {
                CouncilCommitteeId = committeeId,
                TraditionalCouncilMemberId = outsider,
                Position = eCommitteePosition.Member,
                ServedFrom = Established,
            });

            Assert.True(response.IsError);
            Assert.Contains("does not serve on the council", response.Message);
            Assert.Empty(harness.Context.CouncilCommitteeMembers.AsNoTracking());
        }

        /// <summary>
        /// Somebody who has resigned from the council cannot be put onto its finance
        /// committee. A unique index can say "not twice"; it cannot say "not any more".
        /// </summary>
        [Fact]
        public async Task A_member_whose_membership_ended_is_not_seated()
        {
            using var harness = AHarness();
            var committeeId = await ACommitteeAsync(harness, "Finance Committee");
            var memberId = await AMemberAsync(harness);

            var ended = await harness.CouncilMembers.SetMembershipStatusAsync(
                memberId, eAppointmentStatus.Resigned, "Resigned.", Established);

            Assert.False(ended.IsError, ended.Message);

            harness.Context.ChangeTracker.Clear();

            var response = await harness.Committees.AssignSeatAsync(new CouncilCommitteeSeatViewModel
            {
                CouncilCommitteeId = committeeId,
                TraditionalCouncilMemberId = memberId,
                Position = eCommitteePosition.Member,
                ServedFrom = Established,
            });

            Assert.True(response.IsError);
            Assert.Contains("cannot be given a committee seat", response.Message);
        }

        /// <summary>
        /// A seat that began before the committee did is a date nobody can act on: either the
        /// committee was established earlier or the seat started later.
        /// </summary>
        [Fact]
        public async Task A_seat_does_not_start_before_the_committee_existed()
        {
            using var harness = AHarness();
            var committeeId = await ACommitteeAsync(harness, "Finance Committee");
            var memberId = await AMemberAsync(harness);

            var response = await harness.Committees.AssignSeatAsync(new CouncilCommitteeSeatViewModel
            {
                CouncilCommitteeId = committeeId,
                TraditionalCouncilMemberId = memberId,
                Position = eCommitteePosition.Member,
                ServedFrom = Established.AddDays(-1),
            });

            Assert.True(response.IsError);
            Assert.Contains("nobody can have taken a seat on it before then", response.Message);
        }

        /// <summary>A seat ends with a date and a reason, and the member is free to be reseated.</summary>
        [Fact]
        public async Task A_seat_ends_and_frees_the_position()
        {
            using var harness = AHarness();
            var committeeId = await ACommitteeAsync(harness, "Finance Committee");
            var first = await AMemberAsync(harness);
            var second = await AMemberAsync(
                harness, PalesasId, "Palesa", eTraditionalCouncilMemberPosition.Secretary);

            var seatId = await ASeatAsync(
                harness, committeeId, first, eCommitteePosition.Chairperson);

            var ended = await harness.Committees.EndSeatAsync(
                seatId, Established.AddMonths(6), "Stood down.");

            Assert.False(ended.IsError, ended.Message);

            harness.Context.ChangeTracker.Clear();

            var closed = harness.Context.CouncilCommitteeMembers.AsNoTracking()
                .Single(s => s.Id == seatId);

            Assert.Equal(Established.AddMonths(6), closed.ServedUntil);
            Assert.Equal("Stood down.", closed.EndReason);

            var response = await harness.Committees.AssignSeatAsync(new CouncilCommitteeSeatViewModel
            {
                CouncilCommitteeId = committeeId,
                TraditionalCouncilMemberId = second,
                Position = eCommitteePosition.Chairperson,
                ServedFrom = Established.AddMonths(6),
            });

            Assert.False(response.IsError, response.Message);
        }

        /// <summary>
        /// A seat that ends with no reason given leaves the next reader guessing whether the
        /// member resigned or the record is simply wrong.
        /// </summary>
        [Fact]
        public async Task A_seat_does_not_end_without_a_reason()
        {
            using var harness = AHarness();
            var committeeId = await ACommitteeAsync(harness, "Finance Committee");
            var memberId = await AMemberAsync(harness);
            var seatId = await ASeatAsync(harness, committeeId, memberId, eCommitteePosition.Member);

            var response = await harness.Committees.EndSeatAsync(seatId, Established, "  ");

            Assert.True(response.IsError);
            Assert.Contains("why", response.Message);
        }

        /// <summary>A seat already closed is not closed a second time on a different date.</summary>
        [Fact]
        public async Task A_seat_that_has_ended_does_not_end_again()
        {
            using var harness = AHarness();
            var committeeId = await ACommitteeAsync(harness, "Finance Committee");
            var memberId = await AMemberAsync(harness);
            var seatId = await ASeatAsync(harness, committeeId, memberId, eCommitteePosition.Member);

            var first = await harness.Committees.EndSeatAsync(
                seatId, Established.AddMonths(1), "Stood down.");

            Assert.False(first.IsError, first.Message);

            harness.Context.ChangeTracker.Clear();

            var second = await harness.Committees.EndSeatAsync(
                seatId, Established.AddMonths(2), "Stood down again.");

            Assert.True(second.IsError);
            Assert.Contains("already ended", second.Message);
        }

        #endregion

        #region Disbanding

        /// <summary>
        /// Disbanding is not deleting, and it closes every seat still open. A committee that
        /// no longer exists cannot still have members sitting on it, and leaving those seats
        /// open is how a profile ends up listing a body dissolved years ago as a current duty.
        /// </summary>
        [Fact]
        public async Task Disbanding_a_committee_closes_the_seats_on_it()
        {
            using var harness = AHarness();
            var committeeId = await ACommitteeAsync(harness, "Finance Committee");
            var first = await AMemberAsync(harness);
            var second = await AMemberAsync(
                harness, PalesasId, "Palesa", eTraditionalCouncilMemberPosition.Secretary);

            await ASeatAsync(harness, committeeId, first, eCommitteePosition.Chairperson);
            await ASeatAsync(harness, committeeId, second, eCommitteePosition.Member);

            var disbandedOn = Established.AddYears(1);

            var response = await harness.Committees.DisbandCommitteeAsync(
                committeeId, disbandedOn, "The council took the work back.");

            Assert.False(response.IsError, response.Message);
            Assert.Contains("2 seats still open on it have been closed", response.Message);

            harness.Context.ChangeTracker.Clear();

            var committee = harness.Context.CouncilCommittees.AsNoTracking().Single();

            Assert.Equal(disbandedOn, committee.DisbandedOn);
            Assert.Equal("The council took the work back.", committee.DisbandReason);

            var seats = harness.Context.CouncilCommitteeMembers.AsNoTracking().ToList();

            Assert.Equal(2, seats.Count);
            Assert.All(seats, s => Assert.Equal(disbandedOn, s.ServedUntil));
            Assert.All(seats, s => Assert.Equal("The council took the work back.", s.EndReason));
        }

        /// <summary>A committee that no longer exists takes no new members.</summary>
        [Fact]
        public async Task A_disbanded_committee_takes_no_new_members()
        {
            using var harness = AHarness();
            var committeeId = await ACommitteeAsync(harness, "Finance Committee");
            var memberId = await AMemberAsync(harness);

            var disbanded = await harness.Committees.DisbandCommitteeAsync(
                committeeId, Established.AddYears(1), "Dissolved.");

            Assert.False(disbanded.IsError, disbanded.Message);

            harness.Context.ChangeTracker.Clear();

            var response = await harness.Committees.AssignSeatAsync(new CouncilCommitteeSeatViewModel
            {
                CouncilCommitteeId = committeeId,
                TraditionalCouncilMemberId = memberId,
                Position = eCommitteePosition.Member,
                ServedFrom = Established.AddYears(2),
            });

            Assert.True(response.IsError);
            Assert.Contains("takes no new members", response.Message);
        }

        /// <summary>
        /// A parent cannot be disbanded over the top of subcommittees that still exist. What
        /// happened to them should be recorded rather than implied.
        /// </summary>
        [Fact]
        public async Task A_committee_with_subcommittees_in_existence_is_not_disbanded()
        {
            using var harness = AHarness();
            var parentId = await ACommitteeAsync(harness, "Finance Committee");
            await ACommitteeAsync(harness, "Audit Subcommittee", parentId);

            var response = await harness.Committees.DisbandCommitteeAsync(
                parentId, Established.AddYears(1), "Dissolved.");

            Assert.True(response.IsError);
            Assert.Contains("1 subcommittee", response.Message);

            harness.Context.ChangeTracker.Clear();

            Assert.Null(harness.Context.CouncilCommittees.AsNoTracking()
                .Single(c => c.Id == parentId).DisbandedOn);
        }

        /// <summary>
        /// A committee cannot have been disbanded before the council established it.
        /// </summary>
        [Fact]
        public async Task A_committee_is_not_disbanded_before_it_existed()
        {
            using var harness = AHarness();
            var committeeId = await ACommitteeAsync(harness, "Finance Committee");

            var response = await harness.Committees.DisbandCommitteeAsync(
                committeeId, Established.AddDays(-1), "Dissolved.");

            Assert.True(response.IsError);
            Assert.Contains("before it was established", response.Message);
        }

        /// <summary>
        /// Reversing a disbanding does not restore the seats it closed. Those members left on
        /// a date with a reason recorded; putting them back silently would invent an unbroken
        /// service nobody recorded, so the message says as much.
        /// </summary>
        [Fact]
        public async Task Reinstating_a_committee_does_not_put_its_members_back()
        {
            using var harness = AHarness();
            var committeeId = await ACommitteeAsync(harness, "Finance Committee");
            var memberId = await AMemberAsync(harness);

            await ASeatAsync(harness, committeeId, memberId, eCommitteePosition.Chairperson);

            var disbanded = await harness.Committees.DisbandCommitteeAsync(
                committeeId, Established.AddYears(1), "Dissolved.");

            Assert.False(disbanded.IsError, disbanded.Message);

            // One seat, so the sentence has to say "has", not "have". It said "have" until
            // reading the real message on the real screen caught it: the pluralisation
            // handled "seat/seats" and left the verb alone.
            Assert.Contains("1 seat still open on it has been closed", disbanded.Message);

            harness.Context.ChangeTracker.Clear();

            var response = await harness.Committees.DisbandCommitteeAsync(committeeId, null);

            Assert.False(response.IsError, response.Message);
            Assert.Contains("not been put back", response.Message);

            harness.Context.ChangeTracker.Clear();

            Assert.Null(harness.Context.CouncilCommittees.AsNoTracking().Single().DisbandedOn);
            Assert.NotNull(harness.Context.CouncilCommitteeMembers.AsNoTracking().Single().ServedUntil);
        }

        /// <summary>
        /// The list hides committees already disbanded unless they are asked for, because the
        /// ordinary question of the screen is which committees the council has.
        /// </summary>
        [Fact]
        public async Task A_disbanded_committee_is_listed_only_when_asked_for()
        {
            using var harness = AHarness();
            var committeeId = await ACommitteeAsync(harness, "Finance Committee");
            await ACommitteeAsync(harness, "Land Committee");

            var disbanded = await harness.Committees.DisbandCommitteeAsync(
                committeeId, Established.AddYears(1), "Dissolved.");

            Assert.False(disbanded.IsError, disbanded.Message);

            harness.Context.ChangeTracker.Clear();

            var current = (await harness.Committees.GetCommitteesAsync(CouncilId)).ToList();

            Assert.Equal("Land Committee", Assert.Single(current).Name);

            var all = (await harness.Committees.GetCommitteesAsync(
                CouncilId, includeDisbanded: true)).ToList();

            Assert.Equal(2, all.Count);
            Assert.Contains(all, c => c.Name == "Finance Committee" && c.IsDisbanded);
        }

        #endregion

        #region Ending a membership

        /// <summary>
        /// A membership that ends takes its committee seats with it, in the same save. A seat
        /// left open holds the chair of that committee against whoever actually holds it now -
        /// the same harm the position holdings are released for.
        /// </summary>
        [Fact]
        public async Task A_membership_that_ends_closes_its_committee_seats()
        {
            using var harness = AHarness();
            var finance = await ACommitteeAsync(harness, "Finance Committee");
            var land = await ACommitteeAsync(harness, "Land Committee");
            var memberId = await AMemberAsync(harness);

            await ASeatAsync(harness, finance, memberId, eCommitteePosition.Chairperson);
            await ASeatAsync(harness, land, memberId, eCommitteePosition.Member);

            var endedOn = Established.AddMonths(8);

            var response = await harness.CouncilMembers.SetMembershipStatusAsync(
                memberId, eAppointmentStatus.Resigned, "Took other work.", endedOn);

            Assert.False(response.IsError, response.Message);

            harness.Context.ChangeTracker.Clear();

            var seats = harness.Context.CouncilCommitteeMembers.AsNoTracking().ToList();

            Assert.Equal(2, seats.Count);
            Assert.All(seats, s => Assert.Equal(endedOn, s.ServedUntil));
            Assert.All(seats, s => Assert.Contains("Membership ended", s.EndReason));
        }

        /// <summary>
        /// A suspension is not an ending. A suspended member keeps their seat on the council,
        /// which is what lets requirement 48 reinstate them into it, so their committee seats
        /// stay open too.
        /// </summary>
        [Fact]
        public async Task A_suspension_leaves_the_committee_seats_open()
        {
            using var harness = AHarness();
            var committeeId = await ACommitteeAsync(harness, "Finance Committee");
            var memberId = await AMemberAsync(harness);

            await ASeatAsync(harness, committeeId, memberId, eCommitteePosition.Chairperson);

            var response = await harness.CouncilMembers.SetMembershipStatusAsync(
                memberId,
                eAppointmentStatus.Suspended,
                "Pending an inquiry.",
                Established.AddMonths(4));

            Assert.False(response.IsError, response.Message);

            harness.Context.ChangeTracker.Clear();

            Assert.Null(harness.Context.CouncilCommitteeMembers.AsNoTracking().Single().ServedUntil);
        }

        /// <summary>
        /// A seat that began after the membership ended would otherwise be written with an end
        /// before its start, which no reader can make sense of. It closes on its own start
        /// date instead: the member held it for no time at all.
        /// </summary>
        [Fact]
        public async Task A_seat_is_never_closed_before_it_started()
        {
            using var harness = AHarness();
            var committeeId = await ACommitteeAsync(harness, "Finance Committee");
            var memberId = await AMemberAsync(harness);

            var startedOn = Established.AddMonths(6);

            await ASeatAsync(
                harness, committeeId, memberId, eCommitteePosition.Member, startedOn);

            // Backdated, as a resignation recorded late is. The seat postdates it.
            var response = await harness.CouncilMembers.SetMembershipStatusAsync(
                memberId, eAppointmentStatus.Resigned, "Backdated.", Established.AddMonths(2));

            Assert.False(response.IsError, response.Message);

            harness.Context.ChangeTracker.Clear();

            var seat = harness.Context.CouncilCommitteeMembers.AsNoTracking().Single();

            Assert.Equal(startedOn, seat.ServedUntil);
            Assert.True(seat.ServedUntil >= seat.ServedFrom);
        }

        #endregion

        #region The member's profile

        /// <summary>
        /// Requirement 70's committee half. The profile answers what this person does on this
        /// council, and sitting on the finance committee is part of that answer.
        /// </summary>
        [Fact]
        public async Task The_profile_lists_the_committees_a_member_sits_on()
        {
            using var harness = AHarness();
            var finance = await ACommitteeAsync(harness, "Finance Committee");
            var audit = await ACommitteeAsync(harness, "Audit Subcommittee", finance);
            var land = await ACommitteeAsync(harness, "Land Committee");
            var memberId = await AMemberAsync(harness);

            await ASeatAsync(harness, finance, memberId, eCommitteePosition.Chairperson);
            await ASeatAsync(harness, audit, memberId, eCommitteePosition.Secretary);

            var left = await ASeatAsync(harness, land, memberId, eCommitteePosition.Member);

            var ended = await harness.Committees.EndSeatAsync(
                left, Established.AddMonths(3), "Stood down.");

            Assert.False(ended.IsError, ended.Message);

            harness.Context.ChangeTracker.Clear();

            var committees = (await harness.Committees.GetMemberCommitteesAsync(memberId)).ToList();

            Assert.Equal(3, committees.Count);

            // Current seats first, then by committee name, so the question "what do they do
            // now" is answered before the question "what did they do".
            Assert.Equal(
                new[] { "Audit Subcommittee", "Finance Committee", "Land Committee" },
                committees.Select(c => c.CommitteeName).ToArray());

            Assert.True(committees[0].IsServing);
            Assert.True(committees[1].IsServing);
            Assert.False(committees[2].IsServing);

            // The parent is named, because "Audit Subcommittee" on its own does not say which
            // committee the member is doing that work under.
            Assert.Equal("Finance Committee", committees[0].ParentCommitteeName);
            Assert.Null(committees[1].ParentCommitteeName);
            Assert.Equal("Secretary", committees[0].PositionName);
            Assert.Equal("Stood down.", committees[2].EndReason);
        }

        /// <summary>
        /// A seat on a committee since disbanded is still service the member gave, so it is
        /// reported with the committee marked as gone rather than left out.
        /// </summary>
        [Fact]
        public async Task The_profile_marks_a_seat_on_a_disbanded_committee()
        {
            using var harness = AHarness();
            var committeeId = await ACommitteeAsync(harness, "Finance Committee");
            var memberId = await AMemberAsync(harness);

            await ASeatAsync(harness, committeeId, memberId, eCommitteePosition.Chairperson);

            var disbanded = await harness.Committees.DisbandCommitteeAsync(
                committeeId, Established.AddYears(1), "Dissolved.");

            Assert.False(disbanded.IsError, disbanded.Message);

            harness.Context.ChangeTracker.Clear();

            var seat = Assert.Single(await harness.Committees.GetMemberCommitteesAsync(memberId));

            Assert.True(seat.IsCommitteeDisbanded);
            Assert.False(seat.IsServing);
        }

        /// <summary>
        /// Phase H found a leak of exactly this shape: a child table queried straight by its
        /// parent's identifier answers for a parent the caller may not be allowed to see. The
        /// membership is resolved first so the read passes through the membership's own
        /// filters, and a confined clerk is told nothing about another council's member.
        /// </summary>
        [Fact]
        public async Task A_confined_clerk_reads_no_other_councils_committee_seats()
        {
            using var harness = AHarness();
            var committeeId = await ACommitteeAsync(harness, "Their Committee", councilId: OtherCouncilId);
            var outsider = await AMemberAsync(
                harness, DineosId, "Dineo", councilId: OtherCouncilId);

            await ASeatAsync(harness, committeeId, outsider, eCommitteePosition.Chairperson);

            harness.Context.ChangeTracker.Clear();
            harness.ConfineTo(CouncilId);

            Assert.Empty(await harness.Committees.GetMemberCommitteesAsync(outsider));
        }

        /// <summary>
        /// The committee list reports how many members are serving, which is what the screen
        /// says beside each committee - and it counts current seats only.
        /// </summary>
        [Fact]
        public async Task The_list_counts_the_members_currently_serving()
        {
            using var harness = AHarness();
            var committeeId = await ACommitteeAsync(harness, "Finance Committee");
            var first = await AMemberAsync(harness);
            var second = await AMemberAsync(
                harness, PalesasId, "Palesa", eTraditionalCouncilMemberPosition.Secretary);

            await ASeatAsync(harness, committeeId, first, eCommitteePosition.Chairperson);

            var leaving = await ASeatAsync(
                harness, committeeId, second, eCommitteePosition.Member);

            var ended = await harness.Committees.EndSeatAsync(
                leaving, Established.AddMonths(2), "Stood down.");

            Assert.False(ended.IsError, ended.Message);

            harness.Context.ChangeTracker.Clear();

            var committee = Assert.Single(await harness.Committees.GetCommitteesAsync(CouncilId));

            Assert.Equal(1, committee.ServingMembers);

            // The list carries the seats, not only the count. It did not at first, and the
            // screen renders them straight off this collection - so every committee on it
            // read "nobody has been seated on this committee" however many members sat on
            // it. Asserted here rather than only on the single-committee read, which is
            // exactly the mistake that let it through: the test asked the read that worked.
            Assert.Equal(2, committee.Seats.Count);
            // The stored name carries the title, as the membership service writes it.
            Assert.Equal("Mr Thabo Letsie", committee.Seats[0].MemberName);
            Assert.True(committee.Seats[0].IsServing);
            Assert.Equal("Chairperson", committee.Seats[0].PositionName);
            Assert.Equal("Chairperson", committee.Seats[0].CouncilPositionName);
            Assert.False(committee.Seats[1].IsServing);

            // The committee read on its own carries both seats, because that screen is about
            // the committee's whole record and not only who is on it today.
            var detail = await harness.Committees.GetCommitteeAsync(committeeId);

            Assert.Equal(2, detail.Seats.Count);
            Assert.Equal(1, detail.ServingMembers);
            Assert.Equal("Bakoena Traditional Council", detail.TraditionalCouncilName);
        }

        /// <summary>
        /// The named offices lead and the ordinary members follow. Ordering on the raw enum
        /// ordinal put them the other way round, because <c>eCommitteePosition</c> numbers
        /// Member 0 so that it is the default of an unset field — the stored ordinal and the
        /// reading order are two different things. The screen showed a committee whose
        /// ordinary member stood above its chairperson, which I found by reading the page
        /// rather than by running a test. The ordinary member is seated first here so that
        /// insertion order cannot be what makes this pass.
        /// </summary>
        [Fact]
        public async Task The_committees_officers_are_listed_before_its_ordinary_members()
        {
            using var harness = AHarness();
            var committeeId = await ACommitteeAsync(harness, "Finance Committee");

            var ordinary = await AMemberAsync(
                harness, PalesasId, "Palesa", eTraditionalCouncilMemberPosition.Secretary);
            var chair = await AMemberAsync(harness);

            await ASeatAsync(harness, committeeId, ordinary, eCommitteePosition.Member);
            await ASeatAsync(harness, committeeId, chair, eCommitteePosition.Chairperson);

            harness.Context.ChangeTracker.Clear();

            var committee = await harness.Committees.GetCommitteeAsync(committeeId);

            Assert.Equal(
                new[] { eCommitteePosition.Chairperson, eCommitteePosition.Member },
                committee.Seats.Select(s => s.Position).ToArray());

            // And the same order on the list, which is the read the screen actually uses.
            var listed = Assert.Single(await harness.Committees.GetCommitteesAsync(CouncilId));

            Assert.Equal(
                new[] { eCommitteePosition.Chairperson, eCommitteePosition.Member },
                listed.Seats.Select(s => s.Position).ToArray());
        }

        #endregion

        #region Fixture

        /// <summary>A municipality, two councils and a village, which a membership needs.</summary>
        /// <param name="signedInUser">Who is recording the changes.</param>
        /// <returns>A prepared harness.</returns>
        private static ServiceHarness AHarness(string signedInUser = "clerk@council.test")
        {
            var harness = new ServiceHarness(signedInUser);

            harness.GivenAMunicipality();
            harness.GivenACouncil(CouncilId, "Bakoena Traditional Council");
            harness.GivenACouncil(OtherCouncilId, "Batlokoa Traditional Council");
            harness.GivenAVillage(VillageId, "Tholang", CouncilId);

            return harness;
        }

        /// <summary>Establishes a committee through the service and returns its identifier.</summary>
        /// <param name="harness">The harness.</param>
        /// <param name="name">The committee's name.</param>
        /// <param name="parentId">The committee it sits under, where it is a subcommittee.</param>
        /// <param name="councilId">The council, defaulting to Bakoena.</param>
        /// <returns>The committee's identifier.</returns>
        private static async Task<Guid> ACommitteeAsync(
            ServiceHarness harness, string name, Guid? parentId = null, Guid? councilId = null)
        {
            var response = await harness.Committees.SaveCommitteeAsync(new CouncilCommitteeViewModel
            {
                TraditionalCouncilId = councilId ?? CouncilId,
                ParentCommitteeId = parentId,
                Name = name,
                EstablishedOn = Established,
            });

            Assert.False(response.IsError, response.Message);

            harness.Context.ChangeTracker.Clear();

            return harness.Context.CouncilCommittees.IgnoreQueryFilters().AsNoTracking()
                .Single(c => c.Name == name).Id;
        }

        /// <summary>Seats a member on a committee and returns the seat's identifier.</summary>
        /// <param name="harness">The harness.</param>
        /// <param name="committeeId">The committee.</param>
        /// <param name="memberId">The membership taking the seat.</param>
        /// <param name="position">The position within the committee.</param>
        /// <param name="servedFrom">When the seat began, defaulting to the establishment.</param>
        /// <returns>The seat's identifier.</returns>
        private static async Task<Guid> ASeatAsync(
            ServiceHarness harness,
            Guid committeeId,
            Guid memberId,
            eCommitteePosition position,
            DateTime? servedFrom = null)
        {
            var response = await harness.Committees.AssignSeatAsync(new CouncilCommitteeSeatViewModel
            {
                CouncilCommitteeId = committeeId,
                TraditionalCouncilMemberId = memberId,
                Position = position,
                ServedFrom = servedFrom ?? Established,
            });

            Assert.False(response.IsError, response.Message);

            harness.Context.ChangeTracker.Clear();

            return harness.Context.CouncilCommitteeMembers.IgnoreQueryFilters().AsNoTracking()
                .Single(s => s.CouncilCommitteeId == committeeId
                    && s.TraditionalCouncilMemberId == memberId
                    && s.ServedUntil == null)
                .Id;
        }

        /// <summary>Registers a member and returns their membership identifier.</summary>
        /// <param name="harness">The harness.</param>
        /// <param name="idNumber">Their identification number.</param>
        /// <param name="firstName">Their given name.</param>
        /// <param name="position">The substantive seat they take.</param>
        /// <param name="councilId">The council they serve on, defaulting to Bakoena.</param>
        /// <returns>The membership's identifier.</returns>
        private static async Task<Guid> AMemberAsync(
            ServiceHarness harness,
            string idNumber = ThabosId,
            string firstName = "Thabo",
            eTraditionalCouncilMemberPosition position = eTraditionalCouncilMemberPosition.Chairperson,
            Guid? councilId = null)
        {
            var model = new TraditionalCouncilMemberViewModel
            {
                TraditionalCouncilId = councilId ?? CouncilId,
                Position = position,
                Title = eTitle.Mr,
                FullName = firstName,
                LastName = "Letsie",
                IDNumber = idNumber,
                AppointmentDate = new DateTime(2024, 1, 15),
                TermStart = new DateTime(2024, 2, 1),
                TermEnd = new DateTime(2029, 1, 31),
            };

            var response = await harness.CouncilMembers.CreateTraditionalCouncilMemberAsync(model);

            Assert.False(response.IsError, response.Message);

            harness.Context.ChangeTracker.Clear();

            return model.Id;
        }

        #endregion
    }
}
