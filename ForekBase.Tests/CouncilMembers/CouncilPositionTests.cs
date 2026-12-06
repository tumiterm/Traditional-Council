// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Purpose:         Configurable positions, the positions members hold, and what they carry.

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
    /// Covers Module 03 Phase C: requirements 9, 10, 11, 18, 19, 24, 39 and 40.
    /// </summary>
    /// <remarks>
    /// What the module could not do before this. The positions were an enum, so requirement 9
    /// - that they be configurable - could not be met without a deployment, and requirement
    /// 24 could not be met at all, because an enum member carries no responsibilities. A
    /// member held exactly one position, because it was a column, so requirement 19 had no
    /// answer and requirements 39 and 40 (acting appointments, with dates) had nowhere to
    /// live. Requirements 10 and 11 were simply absent: every member looked the same however
    /// they came to hold their seat.
    /// </remarks>
    public class CouncilPositionTests
    {
        private const string ThabosId = "7505065800089";
        private const string PalesasId = "8001015009087";
        private const string NtsikisId = "8502105800087";

        private static readonly Guid CouncilId = Guid.Parse("33333333-3333-3333-3333-33333333333a");
        private static readonly Guid OtherCouncilId = Guid.Parse("33333333-3333-3333-3333-33333333333b");
        private static readonly Guid VillageId = Guid.Parse("55555555-5555-5555-5555-55555555555a");

        #region The positions themselves

        /// <summary>
        /// Requirement 9. A council adds a position of its own, which an enum could not do.
        /// </summary>
        [Fact]
        public async Task A_council_adds_a_position_of_its_own()
        {
            using var harness = AHarness();

            var response = await harness.Positions.SavePositionAsync(new CouncilPositionViewModel
            {
                Name = "Headman Liaison",
                IsSingleOccupant = true,
                DisplayOrder = 35,
                IsActive = true,
            });

            Assert.False(response.IsError, response.Message);

            var stored = harness.Context.CouncilPositions.AsNoTracking()
                .Single(p => p.Name == "Headman Liaison");

            Assert.True(stored.IsSingleOccupant);
            Assert.False(stored.IsSystem);
            Assert.Null(stored.LegacyOrdinal);
            Assert.Equal("clerk@council.test", stored.CreatedBy);
        }

        /// <summary>
        /// Two positions of the same name within a tenant would make the dropdown ambiguous
        /// and the register unreadable.
        /// </summary>
        [Fact]
        public async Task A_position_name_is_not_used_twice()
        {
            using var harness = AHarness();
            harness.GivenTheCouncilPositions();

            var response = await harness.Positions.SavePositionAsync(new CouncilPositionViewModel
            {
                Name = "Secretary",
                IsActive = true,
            });

            Assert.True(response.IsError);
            Assert.Contains("already exists", response.Message);
        }

        /// <summary>
        /// A seeded position's name and occupancy rule are what stored memberships point at
        /// through the legacy ordinal, so neither is the screen's to rewrite.
        /// </summary>
        [Fact]
        public async Task A_standard_positions_name_and_occupancy_rule_are_protected()
        {
            using var harness = AHarness();
            var positions = harness.GivenTheCouncilPositions();

            var renamed = await harness.Positions.SavePositionAsync(new CouncilPositionViewModel
            {
                Id = positions[eTraditionalCouncilMemberPosition.Secretary],
                Name = "Scribe",
                IsSingleOccupant = true,
                IsActive = true,
            });

            Assert.True(renamed.IsError);
            Assert.Contains("standard council positions", renamed.Message);

            var loosened = await harness.Positions.SavePositionAsync(new CouncilPositionViewModel
            {
                Id = positions[eTraditionalCouncilMemberPosition.Secretary],
                Name = "Secretary",
                IsSingleOccupant = false,
                IsActive = true,
            });

            Assert.True(loosened.IsError);
        }

        /// <summary>
        /// A standard position can still be reordered and taken out of use, which is the part
        /// a council does control.
        /// </summary>
        [Fact]
        public async Task A_standard_position_can_be_reordered()
        {
            using var harness = AHarness();
            var positions = harness.GivenTheCouncilPositions();
            var id = positions[eTraditionalCouncilMemberPosition.Elder];

            var response = await harness.Positions.SavePositionAsync(new CouncilPositionViewModel
            {
                Id = id,
                Name = "Elder",
                IsSingleOccupant = false,
                DisplayOrder = 5,
                IsActive = true,
            });

            Assert.False(response.IsError, response.Message);
            Assert.Equal(5, harness.Context.CouncilPositions.AsNoTracking().Single(p => p.Id == id).DisplayOrder);
        }

        /// <summary>
        /// The occupancy flag is denormalised onto the holding rows for the filtered unique
        /// index to read. A change that reached the position but not its holdings would leave
        /// the two disagreeing and the guarantee quietly weaker.
        /// </summary>
        [Fact]
        public async Task Tightening_occupancy_reaches_the_holdings_that_carry_the_flag()
        {
            using var harness = AHarness();
            harness.GivenTheCouncilPositions();

            var liaison = await AddedPositionAsync(harness, "Headman Liaison", single: false);
            var member = await AMemberAsync(harness);

            Assert.False((await harness.Positions.AssignPositionAsync(
                member, liaison, isActing: false)).IsError);

            var response = await harness.Positions.SavePositionAsync(new CouncilPositionViewModel
            {
                Id = liaison,
                Name = "Headman Liaison",
                IsSingleOccupant = true,
                IsActive = true,
            });

            Assert.False(response.IsError, response.Message);

            var holding = harness.ReloadHoldings(member).Single(h => h.CouncilPositionId == liaison);

            Assert.True(holding.IsSingleOccupant);
        }

        /// <summary>
        /// Turning single occupancy on while two members hold the position cannot be stored -
        /// the index would refuse it - so it is refused with an explanation rather than
        /// reaching the user as an index violation.
        /// </summary>
        [Fact]
        public async Task Occupancy_cannot_be_tightened_while_two_members_hold_the_position()
        {
            using var harness = AHarness();
            harness.GivenTheCouncilPositions();

            var liaison = await AddedPositionAsync(harness, "Headman Liaison", single: false);
            var first = await AMemberAsync(harness);
            var second = await AMemberAsync(
                harness, PalesasId, "Palesa", eTraditionalCouncilMemberPosition.Secretary);

            Assert.False((await harness.Positions.AssignPositionAsync(first, liaison, false)).IsError);
            Assert.False((await harness.Positions.AssignPositionAsync(second, liaison, false)).IsError);

            var response = await harness.Positions.SavePositionAsync(new CouncilPositionViewModel
            {
                Id = liaison,
                Name = "Headman Liaison",
                IsSingleOccupant = true,
                IsActive = true,
            });

            Assert.True(response.IsError);
            Assert.Contains("held by 2 members", response.Message);
        }

        /// <summary>
        /// Taking a position out of use is about what may be appointed to next. Quietly
        /// ending the holdings of whoever occupies it would be a removal nobody recorded.
        /// </summary>
        [Fact]
        public async Task A_position_that_is_still_held_cannot_be_taken_out_of_use()
        {
            using var harness = AHarness();
            harness.GivenTheCouncilPositions();

            var liaison = await AddedPositionAsync(harness, "Headman Liaison", single: false);
            var member = await AMemberAsync(harness);

            Assert.False((await harness.Positions.AssignPositionAsync(member, liaison, false)).IsError);

            var response = await harness.Positions.SetPositionAvailabilityAsync(liaison, available: false);

            Assert.True(response.IsError);
            Assert.Contains("still held by 1 member", response.Message);
        }

        /// <summary>A position nobody holds goes out of use, and comes back.</summary>
        [Fact]
        public async Task A_position_goes_out_of_use_and_comes_back()
        {
            using var harness = AHarness();

            var liaison = await AddedPositionAsync(harness, "Headman Liaison", single: false);

            Assert.False((await harness.Positions.SetPositionAvailabilityAsync(liaison, false)).IsError);
            Assert.False(harness.Context.CouncilPositions.AsNoTracking().Single(p => p.Id == liaison).IsActive);

            Assert.False((await harness.Positions.SetPositionAvailabilityAsync(liaison, true)).IsError);
            Assert.True(harness.Context.CouncilPositions.AsNoTracking().Single(p => p.Id == liaison).IsActive);
        }

        /// <summary>A position out of use is not offered for a new appointment.</summary>
        [Fact]
        public async Task A_position_out_of_use_is_not_assigned()
        {
            using var harness = AHarness();
            harness.GivenTheCouncilPositions();

            var liaison = await AddedPositionAsync(harness, "Headman Liaison", single: false);
            var member = await AMemberAsync(harness);

            Assert.False((await harness.Positions.SetPositionAvailabilityAsync(liaison, false)).IsError);

            var response = await harness.Positions.AssignPositionAsync(member, liaison, false);

            Assert.True(response.IsError);
            Assert.Contains("taken out of use", response.Message);
        }

        /// <summary>The register of positions is listed in display order, retired ones apart.</summary>
        [Fact]
        public async Task The_positions_are_listed_in_display_order()
        {
            using var harness = AHarness();
            harness.GivenTheCouncilPositions();

            var liaison = await AddedPositionAsync(harness, "Headman Liaison", single: false);

            Assert.False((await harness.Positions.SetPositionAvailabilityAsync(liaison, false)).IsError);

            var offered = (await harness.Positions.GetPositionsAsync()).ToList();

            Assert.Equal("Chairperson", offered.First().Name);
            Assert.DoesNotContain(offered, p => p.Name == "Headman Liaison");

            var all = (await harness.Positions.GetPositionsAsync(includeRetired: true)).ToList();

            Assert.Contains(all, p => p.Name == "Headman Liaison");
        }

        #endregion

        #region The substantive seat and its mirror

        /// <summary>
        /// Registration mirrors the member's substantive seat into a holding row. Without the
        /// mirror a position could be one member's substantive seat and another's additional
        /// one with neither filtered index able to see the clash.
        /// </summary>
        [Fact]
        public async Task Registration_mirrors_the_substantive_seat()
        {
            using var harness = AHarness();
            var positions = harness.GivenTheCouncilPositions();

            var member = await AMemberAsync(harness);
            var holdings = harness.ReloadHoldings(member);

            var mirror = Assert.Single(holdings);

            Assert.True(mirror.IsSubstantive);
            Assert.False(mirror.IsActing);
            Assert.Null(mirror.HeldUntil);
            Assert.True(mirror.IsSingleOccupant);
            Assert.Equal(positions[eTraditionalCouncilMemberPosition.Chairperson], mirror.CouncilPositionId);
            Assert.Equal(CouncilId, mirror.TraditionalCouncilId);
            Assert.Equal(new DateTime(2024, 1, 15), mirror.HeldFrom);
        }

        /// <summary>
        /// A change of position moves the mirror with the column. If the two disagreed, the
        /// member would show one position and be enforced against another.
        /// </summary>
        [Fact]
        public async Task A_change_of_position_moves_the_mirror()
        {
            using var harness = AHarness();
            var positions = harness.GivenTheCouncilPositions();

            var member = await AMemberAsync(harness);

            Assert.False((await harness.CouncilMembers.ChangePositionAsync(
                member,
                eTraditionalCouncilMemberPosition.Treasurer,
                "Took over the books.",
                new DateTime(2025, 3, 1))).IsError);

            var holdings = harness.ReloadHoldings(member);

            Assert.Equal(2, holdings.Count);

            var ended = holdings.Single(h => h.CouncilPositionId
                == positions[eTraditionalCouncilMemberPosition.Chairperson]);
            var current = holdings.Single(h => h.CouncilPositionId
                == positions[eTraditionalCouncilMemberPosition.Treasurer]);

            Assert.Equal(new DateTime(2025, 3, 1), ended.HeldUntil);
            Assert.Contains("Treasurer", ended.EndReason);
            Assert.Null(current.HeldUntil);
            Assert.True(current.IsSubstantive);
        }

        /// <summary>
        /// A membership that ends holds nothing. Leaving the holdings open would keep a
        /// departed member on the composition and hold their position against whoever
        /// actually serves in it.
        /// </summary>
        [Fact]
        public async Task A_departed_member_releases_every_position_they_held()
        {
            using var harness = AHarness();
            harness.GivenTheCouncilPositions();

            var liaison = await AddedPositionAsync(harness, "Headman Liaison", single: false);
            var member = await AMemberAsync(harness);

            Assert.False((await harness.Positions.AssignPositionAsync(member, liaison, false)).IsError);

            Assert.False((await harness.CouncilMembers.SetMembershipStatusAsync(
                member,
                eAppointmentStatus.Resigned,
                "Moved away.",
                effectiveOn: new DateTime(2025, 6, 30))).IsError);

            var holdings = harness.ReloadHoldings(member);

            Assert.Equal(2, holdings.Count);
            Assert.All(holdings, h => Assert.Equal(new DateTime(2025, 6, 30), h.HeldUntil));
            Assert.All(holdings, h => Assert.Contains("resigned", h.EndReason));
        }

        /// <summary>
        /// An acting appointment that would have run on past the departure is brought forward
        /// to it, not left standing.
        /// </summary>
        /// <remarks>
        /// Found over HTTP, not here: a resigned secretary was still acting as chairperson
        /// until the following March, because the release looked only for holdings with no end
        /// date and an acting appointment always has one. That is somebody who has left the
        /// council exercising its most senior position for months.
        /// </remarks>
        [Fact]
        public async Task A_departure_brings_a_later_acting_end_date_forward()
        {
            using var harness = AHarness();
            var positions = harness.GivenTheCouncilPositions();

            var chair = await AMemberAsync(harness);
            var secretary = await AMemberAsync(
                harness, PalesasId, "Palesa", eTraditionalCouncilMemberPosition.Secretary);

            Assert.False((await harness.Positions.AssignPositionAsync(
                secretary,
                positions[eTraditionalCouncilMemberPosition.Chairperson],
                isActing: true,
                heldUntil: DateTime.UtcNow.Date.AddYears(1))).IsError);

            Assert.False((await harness.CouncilMembers.SetMembershipStatusAsync(
                secretary,
                eAppointmentStatus.Resigned,
                "Moved away.",
                effectiveOn: new DateTime(2026, 12, 5))).IsError);

            var acting = harness.ReloadHoldings(secretary)
                .Single(h => h.IsActing);

            Assert.Equal(new DateTime(2026, 12, 5), acting.HeldUntil);
            Assert.Contains("resigned", acting.EndReason);
        }

        /// <summary>
        /// A holding that already ended before the departure is left as it was, because its
        /// own end date and reason are the record of what happened.
        /// </summary>
        [Fact]
        public async Task A_departure_leaves_an_already_ended_holding_alone()
        {
            using var harness = AHarness();
            harness.GivenTheCouncilPositions();

            var liaison = await AddedPositionAsync(harness, "Headman Liaison", single: false);
            var member = await AMemberAsync(harness);

            Assert.False((await harness.Positions.AssignPositionAsync(
                member, liaison, isActing: false, heldFrom: new DateTime(2025, 1, 10))).IsError);

            var holding = harness.ReloadHoldings(member).Single(h => h.CouncilPositionId == liaison);

            Assert.False((await harness.Positions.EndHoldingAsync(
                holding.Id, "Handed over.", new DateTime(2025, 9, 30))).IsError);

            Assert.False((await harness.CouncilMembers.SetMembershipStatusAsync(
                member,
                eAppointmentStatus.Retired,
                "Age.",
                effectiveOn: new DateTime(2026, 12, 5))).IsError);

            var ended = harness.ReloadHoldings(member).Single(h => h.CouncilPositionId == liaison);

            Assert.Equal(new DateTime(2025, 9, 30), ended.HeldUntil);
            Assert.Equal("Handed over.", ended.EndReason);
        }

        /// <summary>
        /// A suspension is not an ending. A suspended member keeps their seat, which is what
        /// lets requirement 48 reinstate them into it.
        /// </summary>
        [Fact]
        public async Task A_suspended_member_keeps_their_positions()
        {
            using var harness = AHarness();
            harness.GivenTheCouncilPositions();

            var member = await AMemberAsync(harness);

            Assert.False((await harness.CouncilMembers.SetMembershipStatusAsync(
                member, eAppointmentStatus.Suspended, "Pending an inquiry.")).IsError);

            Assert.Null(Assert.Single(harness.ReloadHoldings(member)).HeldUntil);
        }

        /// <summary>
        /// The substantive seat is a mirror of the membership's own column, so ending it from
        /// the holdings screen would leave the member showing a position they do not hold.
        /// </summary>
        [Fact]
        public async Task The_substantive_holding_is_not_ended_from_the_holdings_screen()
        {
            using var harness = AHarness();
            harness.GivenTheCouncilPositions();

            var member = await AMemberAsync(harness);
            var mirror = Assert.Single(harness.ReloadHoldings(member));

            var response = await harness.Positions.EndHoldingAsync(mirror.Id, "No longer chairs.");

            Assert.True(response.IsError);
            Assert.Contains("substantive position", response.Message);
        }

        #endregion

        #region Additional and acting positions

        /// <summary>
        /// Requirement 19. A member holds a second position beside their substantive seat,
        /// which the single Position column could not express at all.
        /// </summary>
        [Fact]
        public async Task A_member_holds_an_additional_position()
        {
            using var harness = AHarness();
            harness.GivenTheCouncilPositions();

            var liaison = await AddedPositionAsync(harness, "Headman Liaison", single: false);
            var member = await AMemberAsync(harness);

            Assert.False((await harness.Positions.AssignPositionAsync(
                member, liaison, isActing: false, heldFrom: new DateTime(2025, 1, 10))).IsError);

            var added = harness.ReloadHoldings(member).Single(h => h.CouncilPositionId == liaison);

            Assert.False(added.IsSubstantive);
            Assert.False(added.IsActing);
            Assert.Equal(new DateTime(2025, 1, 10), added.HeldFrom);
        }

        /// <summary>
        /// Requirement 39. Acting without an end date is not acting, it is holding the
        /// position, and the limit is the whole value of the distinction.
        /// </summary>
        [Fact]
        public async Task An_acting_appointment_needs_an_end_date()
        {
            using var harness = AHarness();
            harness.GivenTheCouncilPositions();

            var liaison = await AddedPositionAsync(harness, "Headman Liaison", single: false);
            var member = await AMemberAsync(harness);

            var response = await harness.Positions.AssignPositionAsync(member, liaison, isActing: true);

            Assert.True(response.IsError);
            Assert.Contains("needs an end date", response.Message);
        }

        /// <summary>A holding cannot end before it began.</summary>
        [Fact]
        public async Task A_holding_cannot_end_before_it_began()
        {
            using var harness = AHarness();
            harness.GivenTheCouncilPositions();

            var liaison = await AddedPositionAsync(harness, "Headman Liaison", single: false);
            var member = await AMemberAsync(harness);

            var response = await harness.Positions.AssignPositionAsync(
                member,
                liaison,
                isActing: true,
                heldFrom: new DateTime(2025, 6, 1),
                heldUntil: new DateTime(2025, 5, 1));

            Assert.True(response.IsError);
            Assert.Contains("before the start date", response.Message);
        }

        /// <summary>
        /// Requirement 20, across the two places a position can be held. A member cannot take
        /// as an additional position what somebody else holds as their substantive seat - the
        /// mirror is what makes this visible to one query.
        /// </summary>
        [Fact]
        public async Task A_single_occupant_position_held_substantively_is_not_given_to_another()
        {
            using var harness = AHarness();
            var positions = harness.GivenTheCouncilPositions();

            var chair = await AMemberAsync(harness);
            var secretary = await AMemberAsync(
                harness, PalesasId, "Palesa", eTraditionalCouncilMemberPosition.Secretary);

            var response = await harness.Positions.AssignPositionAsync(
                secretary,
                positions[eTraditionalCouncilMemberPosition.Chairperson],
                isActing: false);

            Assert.True(response.IsError);
            Assert.Contains("already held by", response.Message);
            Assert.Contains("Thabo", response.Message);
        }

        /// <summary>
        /// The same rule where the mirror is <b>missing</b>, which is the case the membership's
        /// own Position column still has to answer.
        /// </summary>
        /// <remarks>
        /// A membership registered before its position existed as a row has no mirror: the
        /// service logs that and carries on, because the column is authoritative. The seat is
        /// occupied all the same, so the position must not be handed to somebody else - and
        /// the holding rows cannot say so, because there are none. This is the one path the
        /// mirror does not cover, and without it the fallback would be untested code standing
        /// between a guarantee and two people holding one position.
        /// </remarks>
        [Fact]
        public async Task A_seat_held_without_a_mirror_is_still_occupied()
        {
            using var harness = AHarness();

            // No positions yet, so registration writes the column and no mirror row.
            var chair = await AMemberAsync(harness);

            Assert.Empty(harness.ReloadHoldings(chair));

            var positions = harness.GivenTheCouncilPositions();

            var secretary = await AMemberAsync(
                harness, PalesasId, "Palesa", eTraditionalCouncilMemberPosition.Secretary);

            var response = await harness.Positions.AssignPositionAsync(
                secretary,
                positions[eTraditionalCouncilMemberPosition.Chairperson],
                isActing: false);

            Assert.True(response.IsError);
            Assert.Contains("already held by", response.Message);
        }

        /// <summary>
        /// Acting is the usual arrangement when the substantive holder is suspended, so an
        /// acting appointment does not take the seat and is not refused by it.
        /// </summary>
        [Fact]
        public async Task Acting_in_an_occupied_position_is_allowed()
        {
            using var harness = AHarness();
            var positions = harness.GivenTheCouncilPositions();

            var chair = await AMemberAsync(harness);
            var secretary = await AMemberAsync(
                harness, PalesasId, "Palesa", eTraditionalCouncilMemberPosition.Secretary);

            Assert.False((await harness.CouncilMembers.SetMembershipStatusAsync(
                chair, eAppointmentStatus.Suspended, "Pending an inquiry.")).IsError);

            var response = await harness.Positions.AssignPositionAsync(
                secretary,
                positions[eTraditionalCouncilMemberPosition.Chairperson],
                isActing: true,
                heldUntil: DateTime.UtcNow.Date.AddMonths(3));

            Assert.False(response.IsError, response.Message);
        }

        /// <summary>The same position is not given to one member twice over.</summary>
        [Fact]
        public async Task A_member_is_not_given_the_same_position_twice()
        {
            using var harness = AHarness();
            harness.GivenTheCouncilPositions();

            var liaison = await AddedPositionAsync(harness, "Headman Liaison", single: false);
            var member = await AMemberAsync(harness);

            Assert.False((await harness.Positions.AssignPositionAsync(member, liaison, false)).IsError);

            var response = await harness.Positions.AssignPositionAsync(member, liaison, false);

            Assert.True(response.IsError);
            Assert.Contains("already holds", response.Message);
        }

        /// <summary>A member whose membership has ended takes on nothing further.</summary>
        [Fact]
        public async Task A_former_member_is_given_no_position()
        {
            using var harness = AHarness();
            harness.GivenTheCouncilPositions();

            var liaison = await AddedPositionAsync(harness, "Headman Liaison", single: false);
            var member = await AMemberAsync(harness);

            Assert.False((await harness.CouncilMembers.SetMembershipStatusAsync(
                member, eAppointmentStatus.Retired, "Age.")).IsError);

            var response = await harness.Positions.AssignPositionAsync(member, liaison, false);

            Assert.True(response.IsError);
            Assert.Contains("membership has ended", response.Message);
        }

        /// <summary>An additional holding ends with a date and a reason, and is not deleted.</summary>
        [Fact]
        public async Task An_additional_holding_ends_with_a_reason()
        {
            using var harness = AHarness();
            harness.GivenTheCouncilPositions();

            var liaison = await AddedPositionAsync(harness, "Headman Liaison", single: false);
            var member = await AMemberAsync(harness);

            Assert.False((await harness.Positions.AssignPositionAsync(
                member, liaison, false, heldFrom: new DateTime(2025, 1, 10))).IsError);

            var holding = harness.ReloadHoldings(member).Single(h => h.CouncilPositionId == liaison);

            Assert.False((await harness.Positions.EndHoldingAsync(
                holding.Id, "Handed over to the new liaison.", new DateTime(2025, 9, 30))).IsError);

            var ended = harness.ReloadHoldings(member).Single(h => h.CouncilPositionId == liaison);

            Assert.Equal(new DateTime(2025, 9, 30), ended.HeldUntil);
            Assert.Equal("Handed over to the new liaison.", ended.EndReason);
            Assert.True(ended.IsActive);
        }

        /// <summary>
        /// Requirement 40. An acting appointment nobody closed is somebody exercising a
        /// position they are no longer entitled to, so it is surfaced rather than left to be
        /// noticed.
        /// </summary>
        [Fact]
        public async Task A_lapsed_acting_appointment_is_surfaced()
        {
            using var harness = AHarness();
            harness.GivenTheCouncilPositions();

            var liaison = await AddedPositionAsync(harness, "Headman Liaison", single: false);
            var member = await AMemberAsync(harness);

            Assert.False((await harness.Positions.AssignPositionAsync(
                member,
                liaison,
                isActing: true,
                heldFrom: DateTime.UtcNow.Date.AddMonths(-6),
                heldUntil: DateTime.UtcNow.Date.AddDays(-1))).IsError);

            var lapsed = (await harness.Positions.GetLapsedActingAsync(CouncilId)).ToList();

            var one = Assert.Single(lapsed);

            Assert.Equal("Headman Liaison", one.PositionName);
            Assert.True(one.HasLapsed);
            Assert.Equal("Mr Thabo Letsie", one.MemberName);

            Assert.Empty(await harness.Positions.GetLapsedActingAsync(OtherCouncilId));
        }

        /// <summary>An acting appointment still running has not lapsed.</summary>
        [Fact]
        public async Task An_acting_appointment_still_running_has_not_lapsed()
        {
            using var harness = AHarness();
            harness.GivenTheCouncilPositions();

            var liaison = await AddedPositionAsync(harness, "Headman Liaison", single: false);
            var member = await AMemberAsync(harness);

            Assert.False((await harness.Positions.AssignPositionAsync(
                member,
                liaison,
                isActing: true,
                heldUntil: DateTime.UtcNow.Date.AddMonths(2))).IsError);

            Assert.Empty(await harness.Positions.GetLapsedActingAsync(CouncilId));
        }

        #endregion

        #region Responsibilities

        /// <summary>
        /// Requirement 24. A responsibility of the position, which whoever holds it inherits -
        /// the thing an enum member could not carry.
        /// </summary>
        [Fact]
        public async Task A_position_carries_its_own_responsibilities()
        {
            using var harness = AHarness();
            var positions = harness.GivenTheCouncilPositions();
            var secretary = positions[eTraditionalCouncilMemberPosition.Secretary];

            Assert.False((await harness.Positions.SaveResponsibilityAsync(
                new CouncilResponsibilityViewModel
                {
                    Description = "Keep the minutes of every council sitting.",
                    Detail = "Circulated within seven days.",
                    AssignedOn = new DateTime(2025, 1, 1),
                },
                positionId: secretary,
                memberId: null)).IsError);

            var listed = (await harness.Positions.GetPositionsAsync())
                .Single(p => p.Id == secretary);

            var duty = Assert.Single(listed.Responsibilities);

            Assert.Equal("Keep the minutes of every council sitting.", duty.Description);
            Assert.Equal("Position", duty.Source);
            Assert.True(duty.IsCurrent);
        }

        /// <summary>
        /// Requirements 18 and 24 as one answer. Nobody asks what the secretary does and what
        /// this person was given separately; they ask what this member is responsible for.
        /// </summary>
        [Fact]
        public async Task A_members_responsibilities_are_the_positions_and_their_own()
        {
            using var harness = AHarness();
            var positions = harness.GivenTheCouncilPositions();

            var member = await AMemberAsync(harness);

            Assert.False((await harness.Positions.SaveResponsibilityAsync(
                new CouncilResponsibilityViewModel { Description = "Chair every sitting." },
                positionId: positions[eTraditionalCouncilMemberPosition.Chairperson],
                memberId: null)).IsError);

            Assert.False((await harness.Positions.SaveResponsibilityAsync(
                new CouncilResponsibilityViewModel { Description = "Represent the council at the district forum." },
                positionId: null,
                memberId: member)).IsError);

            var answer = await harness.Positions.GetMemberResponsibilitiesAsync(member);

            Assert.Equal("Mr Thabo Letsie", answer.MemberName);
            Assert.Equal(2, answer.Responsibilities.Count);
            Assert.Contains(answer.Responsibilities, r => r.Source == "Position" && r.Description == "Chair every sitting.");
            Assert.Contains(answer.Responsibilities, r => r.Source == "Member");
            Assert.Single(answer.Positions);
        }

        /// <summary>
        /// A responsibility belongs to a position or to a person, never both and never
        /// neither - a check constraint backs the same rule up in the database.
        /// </summary>
        [Fact]
        public async Task A_responsibility_has_exactly_one_owner()
        {
            using var harness = AHarness();
            var positions = harness.GivenTheCouncilPositions();

            var member = await AMemberAsync(harness);

            var both = await harness.Positions.SaveResponsibilityAsync(
                new CouncilResponsibilityViewModel { Description = "Chair every sitting." },
                positionId: positions[eTraditionalCouncilMemberPosition.Chairperson],
                memberId: member);

            Assert.True(both.IsError);
            Assert.Contains("not to both", both.Message);

            var neither = await harness.Positions.SaveResponsibilityAsync(
                new CouncilResponsibilityViewModel { Description = "Chair every sitting." },
                positionId: null,
                memberId: null);

            Assert.True(neither.IsError);

            // The message matters, not merely the failure. The check constraint refuses an
            // ownerless row too, so a service that did not check would still "fail" here -
            // with "an unexpected error occurred", which tells the user nothing.
            Assert.Contains("not to neither", neither.Message);
        }

        /// <summary>
        /// Moving a responsibility to another owner is not a correction, it is a different
        /// responsibility, and the move would rewrite history for whoever held it.
        /// </summary>
        [Fact]
        public async Task A_responsibility_is_not_moved_to_another_owner()
        {
            using var harness = AHarness();
            var positions = harness.GivenTheCouncilPositions();

            var member = await AMemberAsync(harness);
            var chair = positions[eTraditionalCouncilMemberPosition.Chairperson];

            Assert.False((await harness.Positions.SaveResponsibilityAsync(
                new CouncilResponsibilityViewModel { Description = "Chair every sitting." },
                positionId: chair,
                memberId: null)).IsError);

            var stored = harness.Context.CouncilResponsibilities.AsNoTracking()
                .Single(r => r.CouncilPositionId == chair);

            var response = await harness.Positions.SaveResponsibilityAsync(
                new CouncilResponsibilityViewModel
                {
                    Id = stored.Id,
                    Description = "Chair every sitting.",
                },
                positionId: null,
                memberId: member);

            Assert.True(response.IsError);
            Assert.Contains("cannot be moved", response.Message);
        }

        /// <summary>A responsibility is ended rather than deleted, so the record survives it.</summary>
        [Fact]
        public async Task A_responsibility_is_ended_rather_than_deleted()
        {
            using var harness = AHarness();
            var positions = harness.GivenTheCouncilPositions();
            var chair = positions[eTraditionalCouncilMemberPosition.Chairperson];

            Assert.False((await harness.Positions.SaveResponsibilityAsync(
                new CouncilResponsibilityViewModel
                {
                    Description = "Chair every sitting.",
                    AssignedOn = new DateTime(2025, 1, 1),
                },
                positionId: chair,
                memberId: null)).IsError);

            var stored = harness.Context.CouncilResponsibilities.AsNoTracking()
                .Single(r => r.CouncilPositionId == chair);

            Assert.False((await harness.Positions.EndResponsibilityAsync(
                stored.Id, new DateTime(2025, 12, 1))).IsError);

            harness.Context.ChangeTracker.Clear();

            var ended = harness.Context.CouncilResponsibilities.AsNoTracking().Single(r => r.Id == stored.Id);

            Assert.Equal(new DateTime(2025, 12, 1), ended.EndedOn);
            Assert.True(ended.IsActive);

            Assert.True((await harness.Positions.EndResponsibilityAsync(stored.Id)).IsError);
        }

        /// <summary>A responsibility cannot end before it was taken on.</summary>
        [Fact]
        public async Task A_responsibility_cannot_end_before_it_was_taken_on()
        {
            using var harness = AHarness();
            var positions = harness.GivenTheCouncilPositions();
            var chair = positions[eTraditionalCouncilMemberPosition.Chairperson];

            Assert.False((await harness.Positions.SaveResponsibilityAsync(
                new CouncilResponsibilityViewModel
                {
                    Description = "Chair every sitting.",
                    AssignedOn = new DateTime(2025, 6, 1),
                },
                positionId: chair,
                memberId: null)).IsError);

            var stored = harness.Context.CouncilResponsibilities.AsNoTracking()
                .Single(r => r.CouncilPositionId == chair);

            var response = await harness.Positions.EndResponsibilityAsync(
                stored.Id, new DateTime(2025, 1, 1));

            Assert.True(response.IsError);
            Assert.Contains("before the date", response.Message);
        }

        #endregion

        #region How the member came to hold the seat

        /// <summary>
        /// Requirements 10 and 11. The record could make neither distinction, so every member
        /// looked the same however they came to hold their seat.
        /// </summary>
        [Fact]
        public async Task How_a_member_was_appointed_is_recorded()
        {
            using var harness = AHarness();
            harness.GivenTheCouncilPositions();

            var model = AMembership();
            model.AppointmentType = eCouncilAppointmentType.Elected;
            model.AppointmentMethod = "  Elected at the community meeting of 12 March 2024.  ";

            Assert.False((await harness.CouncilMembers.CreateTraditionalCouncilMemberAsync(model)).IsError);

            var stored = harness.ReloadMember(model.Id);

            Assert.Equal(eCouncilAppointmentType.Elected, stored.AppointmentType);
            Assert.Equal("Elected at the community meeting of 12 March 2024.", stored.AppointmentMethod);
        }

        /// <summary>
        /// The appointment route is a correctable particular, unlike the position and the
        /// standing, which have their own methods because each writes history.
        /// </summary>
        [Fact]
        public async Task How_a_member_was_appointed_is_corrected()
        {
            using var harness = AHarness();
            harness.GivenTheCouncilPositions();

            var member = await AMemberAsync(harness);

            var correction = AMembership();
            correction.Id = member;
            correction.AppointmentType = eCouncilAppointmentType.ExOfficio;
            correction.AppointmentMethod = "Holds the seat by virtue of office.";

            Assert.False((await harness.CouncilMembers.UpdateTraditionalCouncilMemberAsync(correction)).IsError);

            var stored = harness.ReloadMember(member);

            Assert.Equal(eCouncilAppointmentType.ExOfficio, stored.AppointmentType);
            Assert.Equal("Holds the seat by virtue of office.", stored.AppointmentMethod);
        }

        /// <summary>
        /// An ordinal outside the enum reaches the service only from a tampered form, and
        /// storing it would show the member with no appointment route at all.
        /// </summary>
        [Fact]
        public async Task An_unknown_appointment_type_is_refused()
        {
            using var harness = AHarness();
            harness.GivenTheCouncilPositions();

            var model = AMembership();
            model.AppointmentType = (eCouncilAppointmentType)42;

            var response = await harness.CouncilMembers.CreateTraditionalCouncilMemberAsync(model);

            Assert.True(response.IsError);
            Assert.Contains("appointment type", response.Message);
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

        /// <summary>Adds a position a council created for itself, through the service.</summary>
        /// <param name="harness">The harness.</param>
        /// <param name="name">The position's name.</param>
        /// <param name="single">Whether only one member may hold it.</param>
        /// <returns>The position's identifier.</returns>
        private static async Task<Guid> AddedPositionAsync(
            ServiceHarness harness, string name, bool single)
        {
            var response = await harness.Positions.SavePositionAsync(new CouncilPositionViewModel
            {
                Name = name,
                IsSingleOccupant = single,
                DisplayOrder = 500,
                IsActive = true,
            });

            Assert.False(response.IsError, response.Message);

            harness.Context.ChangeTracker.Clear();

            return harness.Context.CouncilPositions.AsNoTracking().Single(p => p.Name == name).Id;
        }

        /// <summary>Registers a member and returns their membership identifier.</summary>
        /// <param name="harness">The harness.</param>
        /// <param name="idNumber">Their identification number.</param>
        /// <param name="firstName">Their given name.</param>
        /// <param name="position">The substantive seat they take.</param>
        /// <returns>The membership's identifier.</returns>
        private static async Task<Guid> AMemberAsync(
            ServiceHarness harness,
            string idNumber = ThabosId,
            string firstName = "Thabo",
            eTraditionalCouncilMemberPosition position = eTraditionalCouncilMemberPosition.Chairperson)
        {
            var model = AMembership(position);
            model.IDNumber = idNumber;
            model.FullName = firstName;

            var response = await harness.CouncilMembers.CreateTraditionalCouncilMemberAsync(model);

            Assert.False(response.IsError, response.Message);

            return model.Id;
        }

        /// <summary>Builds a membership for a person who is not a registered resident.</summary>
        /// <param name="position">The position to appoint them to.</param>
        /// <returns>The membership to post.</returns>
        private static TraditionalCouncilMemberViewModel AMembership(
            eTraditionalCouncilMemberPosition position = eTraditionalCouncilMemberPosition.Chairperson)
            => new()
            {
                TraditionalCouncilId = CouncilId,
                Position = position,
                Title = eTitle.Mr,
                FullName = "Thabo",
                LastName = "Letsie",
                IDNumber = ThabosId,
                AppointmentDate = new DateTime(2024, 1, 15),
                TermStart = new DateTime(2024, 2, 1),
                TermEnd = new DateTime(2029, 1, 31),
            };

        #endregion
    }
}
