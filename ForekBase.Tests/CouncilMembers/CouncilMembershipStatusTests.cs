// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Purpose:         A membership's standing, position, term, vacancies and history.

#region Usings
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
    /// Covers Module 03 Phase B: how a membership ends, moves, is renewed and is accounted
    /// for, and what the council sees once a seat is empty.
    /// </summary>
    public class CouncilMembershipStatusTests
    {
        /// <summary>Valid South African ID numbers, Luhn check digit included.</summary>
        private const string ThabosId = "7505065800089";
        private const string PalesasId = "8001015009087";

        private static readonly Guid CouncilId = Guid.Parse("33333333-3333-3333-3333-333333333331");
        private static readonly Guid VillageId = Guid.Parse("55555555-5555-5555-5555-555555555551");

        /// <summary>
        /// Requirements 43 to 47 and 49. A membership ends by saying how it ended and why,
        /// and the person stops being a current member.
        /// </summary>
        [Theory]
        [InlineData(eAppointmentStatus.Resigned)]
        [InlineData(eAppointmentStatus.Retired)]
        [InlineData(eAppointmentStatus.Deceased)]
        [InlineData(eAppointmentStatus.Dismissed)]
        [InlineData(eAppointmentStatus.TermExpired)]
        public async Task Each_way_a_membership_ends_is_recorded_and_ends_it(eAppointmentStatus status)
        {
            using var harness = new ServiceHarness("secretary@council.test");
            GivenACouncil(harness);

            var member = await GivenAMemberAsync(harness);

            Assert.False((await harness.CouncilMembers.SetMembershipStatusAsync(
                member, status, "Recorded at the council meeting.", new DateTime(2025, 6, 30),
                "Traditional council resolution")).IsError);

            var stored = harness.ReloadMember(member);

            Assert.Equal(status, stored.MembershipStatus);
            Assert.False(stored.IsActive);

            var entry = (await harness.CouncilMembers.GetMembershipHistoryAsync(member))
                .First(h => h.ChangeType == eCouncilMembershipChangeType.Status);

            Assert.Equal("Active", entry.PreviousValue);
            Assert.Equal("Recorded at the council meeting.", entry.Reason);
            Assert.Equal("Traditional council resolution", entry.Authority);
            Assert.Equal(new DateTime(2025, 6, 30), entry.EffectiveOn);
            Assert.Equal("secretary@council.test", entry.RecordedBy);
        }

        /// <summary>
        /// Requirement 47. A removal nobody wrote a reason for cannot be answered for
        /// afterwards, and a traditional council's removals are more likely than most to be
        /// questioned later.
        /// </summary>
        [Fact]
        public async Task Ending_a_membership_needs_a_reason()
        {
            using var harness = new ServiceHarness();
            GivenACouncil(harness);

            var member = await GivenAMemberAsync(harness);

            var response = await harness.CouncilMembers.SetMembershipStatusAsync(
                member, eAppointmentStatus.Dismissed, "   ");

            Assert.True(response.IsError);
            Assert.Contains("reason is required", response.Message);
            Assert.True(harness.ReloadMember(member).IsActive);
        }

        /// <summary>
        /// Requirement 46 and 48. A suspension is not an ending: the member keeps their seat,
        /// which is what makes lifting it possible and stops the position being given away
        /// while the matter is being decided.
        /// </summary>
        [Fact]
        public async Task A_suspension_keeps_the_members_seat_and_can_be_lifted()
        {
            using var harness = new ServiceHarness();
            GivenACouncil(harness);

            var member = await GivenAMemberAsync(harness);

            Assert.False((await harness.CouncilMembers.SetMembershipStatusAsync(
                member, eAppointmentStatus.Suspended, "Pending the outcome of an inquiry.")).IsError);

            var suspended = harness.ReloadMember(member);

            Assert.Equal(eAppointmentStatus.Suspended, suspended.MembershipStatus);
            Assert.True(suspended.IsActive);

            // The seat is still theirs, so nobody else can be appointed to it.
            var usurper = AMembership();
            usurper.FullName = "Palesa";
            usurper.IDNumber = PalesasId;

            var blocked = await harness.CouncilMembers.CreateTraditionalCouncilMemberAsync(usurper);

            Assert.True(blocked.IsError);
            Assert.Contains("already held by", blocked.Message);

            // And the suspension can be lifted.
            Assert.False((await harness.CouncilMembers.SetMembershipStatusAsync(
                member, eAppointmentStatus.Active, "Inquiry found no wrongdoing.")).IsError);

            Assert.Equal(eAppointmentStatus.Active, harness.ReloadMember(member).MembershipStatus);
        }

        /// <summary>
        /// Requirement 48 is reinstatement of a <i>suspended</i> member. Somebody who resigned
        /// or was removed has no membership to reinstate - their return is a new appointment -
        /// and resurrecting the old row would make its history say something untrue.
        /// </summary>
        [Fact]
        public async Task An_ended_membership_cannot_be_reinstated()
        {
            using var harness = new ServiceHarness();
            GivenACouncil(harness);

            var member = await GivenAMemberAsync(harness);

            Assert.False((await harness.CouncilMembers.SetMembershipStatusAsync(
                member, eAppointmentStatus.Resigned, "Took up employment elsewhere.")).IsError);

            var response = await harness.CouncilMembers.SetMembershipStatusAsync(
                member, eAppointmentStatus.Active, "Came back.");

            Assert.True(response.IsError);
            Assert.Contains("Record a new appointment", response.Message);
        }

        /// <summary>
        /// A status this module does not use is refused rather than stored. The enum is shared
        /// with traditional leaders and councillors and carries several that mean nothing for
        /// a council membership, and a stored standing no screen can explain is worse than an
        /// error.
        /// </summary>
        [Theory]
        [InlineData(eAppointmentStatus.PendingRecognition)]
        [InlineData(eAppointmentStatus.Disputed)]
        [InlineData(eAppointmentStatus.Acting)]
        public async Task A_standing_that_is_not_a_membership_status_is_refused(eAppointmentStatus status)
        {
            using var harness = new ServiceHarness();
            GivenACouncil(harness);

            var member = await GivenAMemberAsync(harness);

            var response = await harness.CouncilMembers.SetMembershipStatusAsync(
                member, status, "Because.");

            Assert.True(response.IsError);
            Assert.Contains("not a council membership status", response.Message);
            Assert.Equal(eAppointmentStatus.Active, harness.ReloadMember(member).MembershipStatus);
        }

        /// <summary>
        /// Requirement 20. Nothing stopped three chairpersons on one council.
        /// </summary>
        [Fact]
        public async Task A_single_occupant_position_admits_one_serving_member()
        {
            using var harness = new ServiceHarness();
            GivenACouncil(harness);

            Assert.False((await harness.CouncilMembers.CreateTraditionalCouncilMemberAsync(AMembership())).IsError);

            var second = AMembership();
            second.FullName = "Palesa";
            second.IDNumber = PalesasId;

            var response = await harness.CouncilMembers.CreateTraditionalCouncilMemberAsync(second);

            Assert.True(response.IsError);
            Assert.Contains("Chairperson is already held by", response.Message);
        }

        /// <summary>
        /// The rule is about positions only one person may hold. A council has as many
        /// ordinary members and elders as it has appointed, and refusing the second one would
        /// make the register useless.
        /// </summary>
        [Fact]
        public async Task A_council_may_have_many_ordinary_members()
        {
            using var harness = new ServiceHarness();
            GivenACouncil(harness);

            var first = AMembership(eTraditionalCouncilMemberPosition.Member);
            var second = AMembership(eTraditionalCouncilMemberPosition.Member);
            second.FullName = "Palesa";
            second.IDNumber = PalesasId;

            Assert.False((await harness.CouncilMembers.CreateTraditionalCouncilMemberAsync(first)).IsError);
            Assert.False((await harness.CouncilMembers.CreateTraditionalCouncilMemberAsync(second)).IsError);

            Assert.Equal(2, (await harness.CouncilMembers.GetMembersAsync(CouncilId)).Count());
        }

        /// <summary>
        /// Requirement 20 once the seat is free: ending a membership releases the position for
        /// the next appointment, which the filtered index allows because it is keyed on
        /// IsActive and the service keeps that in step with the standing.
        /// </summary>
        [Fact]
        public async Task A_position_is_free_once_its_holder_has_left()
        {
            using var harness = new ServiceHarness();
            GivenACouncil(harness);

            var outgoing = await GivenAMemberAsync(harness);

            Assert.False((await harness.CouncilMembers.SetMembershipStatusAsync(
                outgoing, eAppointmentStatus.Retired, "Stood down at the end of the term.")).IsError);

            var successor = AMembership();
            successor.FullName = "Palesa";
            successor.IDNumber = PalesasId;

            Assert.False((await harness.CouncilMembers.CreateTraditionalCouncilMemberAsync(successor)).IsError);
        }

        /// <summary>
        /// Requirement 36. The point of a separate history record: the member moves, and where
        /// they came from survives the move.
        /// </summary>
        [Fact]
        public async Task A_member_moves_position_without_losing_where_they_came_from()
        {
            using var harness = new ServiceHarness();
            GivenACouncil(harness);

            var member = await GivenAMemberAsync(harness);

            Assert.False((await harness.CouncilMembers.ChangePositionAsync(
                member, eTraditionalCouncilMemberPosition.Treasurer,
                "Elected treasurer at the annual meeting.", new DateTime(2026, 2, 1))).IsError);

            Assert.Equal(
                eTraditionalCouncilMemberPosition.Treasurer,
                harness.ReloadMember(member).Position);

            var move = (await harness.CouncilMembers.GetMembershipHistoryAsync(member))
                .Single(h => h.ChangeType == eCouncilMembershipChangeType.Position);

            Assert.Equal("Chairperson", move.PreviousValue);
            Assert.Equal("Treasurer", move.NewValue);
            Assert.Equal(new DateTime(2026, 2, 1), move.EffectiveOn);
        }

        /// <summary>
        /// Requirement 20 applies to a move as much as to an appointment, and a member whose
        /// membership has ended is not moved anywhere.
        /// </summary>
        [Fact]
        public async Task A_member_cannot_move_into_an_occupied_seat_or_move_after_leaving()
        {
            using var harness = new ServiceHarness();
            GivenACouncil(harness);

            var chair = await GivenAMemberAsync(harness);

            var treasurer = AMembership(eTraditionalCouncilMemberPosition.Treasurer);
            treasurer.FullName = "Palesa";
            treasurer.IDNumber = PalesasId;
            Assert.False((await harness.CouncilMembers.CreateTraditionalCouncilMemberAsync(treasurer)).IsError);

            var occupied = await harness.CouncilMembers.ChangePositionAsync(
                chair, eTraditionalCouncilMemberPosition.Treasurer, "Swap.");

            Assert.True(occupied.IsError);
            Assert.Contains("already held by", occupied.Message);

            Assert.False((await harness.CouncilMembers.SetMembershipStatusAsync(
                chair, eAppointmentStatus.Resigned, "Resigned.")).IsError);

            var gone = await harness.CouncilMembers.ChangePositionAsync(
                chair, eTraditionalCouncilMemberPosition.Secretary, "Moved.");

            Assert.True(gone.IsError);
            Assert.Contains("membership has ended", gone.Message);
        }

        /// <summary>
        /// Requirement 37. A term is extended, and the extension is recorded rather than
        /// quietly overwriting the old end date.
        /// </summary>
        [Fact]
        public async Task A_term_can_be_extended_and_the_extension_is_recorded()
        {
            using var harness = new ServiceHarness();
            GivenACouncil(harness);

            var member = await GivenAMemberAsync(harness);
            var newEnd = DateTime.UtcNow.Date.AddYears(5);

            Assert.False((await harness.CouncilMembers.RenewTermAsync(
                member, newEnd, "Extended by council resolution.")).IsError);

            Assert.Equal(newEnd, harness.ReloadMember(member).TermEnd);

            var entry = (await harness.CouncilMembers.GetMembershipHistoryAsync(member))
                .Single(h => h.ChangeType == eCouncilMembershipChangeType.Term);

            Assert.Equal("2029-01-31", entry.PreviousValue);
            Assert.Equal(newEnd.ToString("yyyy-MM-dd"), entry.NewValue);
        }

        /// <summary>
        /// A renewal that expires in the past is not a renewal, and one that ends before it
        /// starts is not a term.
        /// </summary>
        [Fact]
        public async Task A_renewed_term_cannot_end_in_the_past_or_before_it_starts()
        {
            using var harness = new ServiceHarness();
            GivenACouncil(harness);

            var member = await GivenAMemberAsync(harness);

            Assert.Contains(
                "cannot expire in the past",
                (await harness.CouncilMembers.RenewTermAsync(
                    member, DateTime.UtcNow.Date.AddDays(-1), "Backdated.")).Message);

            Assert.Contains(
                "must end after it commences",
                (await harness.CouncilMembers.RenewTermAsync(
                    member,
                    DateTime.UtcNow.Date.AddDays(10),
                    "Backwards.",
                    DateTime.UtcNow.Date.AddDays(20))).Message);

            Assert.Contains(
                "reason is required",
                (await harness.CouncilMembers.RenewTermAsync(
                    member, DateTime.UtcNow.Date.AddYears(1), "  ")).Message);
        }

        /// <summary>
        /// Requirement 38. A re-elected member whose term had run out is serving again, and
        /// the standing has to say so or every screen goes on calling them a former member.
        /// </summary>
        [Fact]
        public async Task Renewing_an_expired_term_puts_the_member_back_in_office()
        {
            using var harness = new ServiceHarness();
            GivenACouncil(harness);

            var member = await GivenAMemberAsync(harness);

            Assert.False((await harness.CouncilMembers.SetMembershipStatusAsync(
                member, eAppointmentStatus.TermExpired, "Term of office ran out.")).IsError);

            Assert.False(harness.ReloadMember(member).IsActive);

            Assert.False((await harness.CouncilMembers.RenewTermAsync(
                member, DateTime.UtcNow.Date.AddYears(5), "Re-elected for a second term.")).IsError);

            var stored = harness.ReloadMember(member);

            Assert.Equal(eAppointmentStatus.Active, stored.MembershipStatus);
            Assert.True(stored.IsActive);

            // Both facts recorded, each in its own entry.
            var history = (await harness.CouncilMembers.GetMembershipHistoryAsync(member)).ToList();

            Assert.Contains(history, h => h.ChangeType == eCouncilMembershipChangeType.Term);
            Assert.Contains(history, h => h.NewValue == "Active");
        }

        /// <summary>
        /// A member whose term expired lost their seat, so somebody else may be serving in it.
        /// Restoring them without checking would put two people in a position only one may
        /// hold - and the index would then refuse the save with nothing to explain it.
        /// </summary>
        [Fact]
        public async Task An_expired_term_is_not_renewed_into_a_seat_someone_else_now_holds()
        {
            using var harness = new ServiceHarness();
            GivenACouncil(harness);

            var outgoing = await GivenAMemberAsync(harness);

            Assert.False((await harness.CouncilMembers.SetMembershipStatusAsync(
                outgoing, eAppointmentStatus.TermExpired, "Term of office ran out.")).IsError);

            var successor = AMembership();
            successor.FullName = "Palesa";
            successor.IDNumber = PalesasId;
            Assert.False((await harness.CouncilMembers.CreateTraditionalCouncilMemberAsync(successor)).IsError);

            var response = await harness.CouncilMembers.RenewTermAsync(
                outgoing, DateTime.UtcNow.Date.AddYears(5), "Re-elected.");

            Assert.True(response.IsError);
            Assert.Contains("has since been filled by", response.Message);
            Assert.False(harness.ReloadMember(outgoing).IsActive);
        }

        /// <summary>
        /// A membership that ended for any other reason has no term to renew: the person's
        /// return is a new appointment.
        /// </summary>
        [Fact]
        public async Task A_resigned_membership_has_no_term_to_renew()
        {
            using var harness = new ServiceHarness();
            GivenACouncil(harness);

            var member = await GivenAMemberAsync(harness);

            Assert.False((await harness.CouncilMembers.SetMembershipStatusAsync(
                member, eAppointmentStatus.Resigned, "Resigned.")).IsError);

            var response = await harness.CouncilMembers.RenewTermAsync(
                member, DateTime.UtcNow.Date.AddYears(1), "Back again.");

            Assert.True(response.IsError);
            Assert.Contains("no term to renew", response.Message);
        }

        /// <summary>
        /// Requirements 41 and 42. A vacancy is the absence of a serving holder in a position
        /// only one person may hold, derived rather than stored, and it names who held it last
        /// so the council can see what happened.
        /// </summary>
        [Fact]
        public async Task Vacant_council_offices_are_identified()
        {
            using var harness = new ServiceHarness();
            GivenACouncil(harness);

            // Nobody appointed to anything: every single-occupant office is vacant.
            var allVacant = (await harness.CouncilMembers.GetVacantPositionsAsync(CouncilId)).ToList();

            Assert.Equal(5, allVacant.Count);
            Assert.Contains(allVacant, v => v.Position == eTraditionalCouncilMemberPosition.DeputySecretary);
            Assert.All(allVacant, v => Assert.Null(v.PreviousHolder));

            var member = await GivenAMemberAsync(harness);

            Assert.DoesNotContain(
                (await harness.CouncilMembers.GetVacantPositionsAsync(CouncilId)),
                v => v.Position == eTraditionalCouncilMemberPosition.Chairperson);

            Assert.False((await harness.CouncilMembers.SetMembershipStatusAsync(
                member, eAppointmentStatus.Deceased, "Passed away.")).IsError);

            var chair = (await harness.CouncilMembers.GetVacantPositionsAsync(CouncilId))
                .Single(v => v.Position == eTraditionalCouncilMemberPosition.Chairperson);

            Assert.Contains("Letsie", chair.PreviousHolder);
            Assert.Equal("Deceased", chair.EndedBecause);
        }

        /// <summary>
        /// Requirement 41's other half. Where a council's determined size is recorded, the
        /// seats that are nobody's office in particular are listed as a count beside the named
        /// offices.
        /// </summary>
        /// <remarks>
        /// The arithmetic is the part worth pinning. Twelve determined seats, one chairperson
        /// serving, and the other four named offices vacant leaves seven seats unaccounted
        /// for — not eleven, which is what counting the whole shortfall would say while the
        /// four vacant offices are already listed above it.
        /// </remarks>
        [Fact]
        public async Task Empty_ordinary_seats_are_listed_once_a_size_is_determined()
        {
            using var harness = new ServiceHarness();
            GivenACouncil(harness);

            await GivenAMemberAsync(harness);

            // No size recorded: the named offices and nothing else.
            Assert.DoesNotContain(
                await harness.CouncilMembers.GetVacantPositionsAsync(CouncilId),
                v => v.IsOrdinarySeat);

            await GivenADeterminedSizeAsync(harness, 12);

            var vacancies = (await harness.CouncilMembers.GetVacantPositionsAsync(CouncilId)).ToList();

            var ordinary = Assert.Single(vacancies.Where(v => v.IsOrdinarySeat));

            Assert.Equal(7, ordinary.Seats);
            Assert.Equal(eTraditionalCouncilMemberPosition.Member, ordinary.Position);
            Assert.Null(ordinary.PreviousHolder);
            Assert.Null(ordinary.VacantSince);

            // The named offices keep a seat each, so the register's total is the shortfall.
            Assert.Equal(4, vacancies.Count(v => !v.IsOrdinarySeat));
            Assert.Equal(11, vacancies.Sum(v => v.Seats));
        }

        /// <summary>
        /// A council at or over its determined size has no empty ordinary seats, and is not
        /// told it has a negative number of them.
        /// </summary>
        [Fact]
        public async Task A_council_at_its_determined_size_has_no_empty_ordinary_seats()
        {
            using var harness = new ServiceHarness();
            GivenACouncil(harness);

            await GivenAMemberAsync(harness);

            // One serving member, four vacant named offices, five determined seats: full.
            await GivenADeterminedSizeAsync(harness, 5);

            Assert.DoesNotContain(
                await harness.CouncilMembers.GetVacantPositionsAsync(CouncilId),
                v => v.IsOrdinarySeat);

            // And a size smaller than the council, which is requirement 67's finding and must
            // not become a negative seat count here.
            await GivenADeterminedSizeAsync(harness, 2);

            Assert.DoesNotContain(
                await harness.CouncilMembers.GetVacantPositionsAsync(CouncilId),
                v => v.IsOrdinarySeat);
        }

        /// <summary>
        /// The determined size reaches the register's composition, so that a register listing
        /// no empty ordinary seats can say which of the two reasons it is.
        /// </summary>
        [Fact]
        public async Task The_composition_carries_the_determined_size()
        {
            using var harness = new ServiceHarness();
            GivenACouncil(harness);

            await GivenAMemberAsync(harness);

            Assert.Null((await harness.CouncilMembers.GetCompositionAsync(CouncilId)).DeterminedSize);

            await GivenADeterminedSizeAsync(harness, 12);

            var composition = await harness.CouncilMembers.GetCompositionAsync(CouncilId);

            Assert.Equal(12, composition.DeterminedSize);
            Assert.Equal(11, composition.Vacancies.Sum(v => v.Seats));
        }

        /// <summary>
        /// An unknown council has no vacancies and no composition, rather than five invented
        /// ones.
        /// </summary>
        [Fact]
        public async Task An_unknown_council_has_no_vacancies_or_composition()
        {
            using var harness = new ServiceHarness();
            GivenACouncil(harness);

            Assert.Empty(await harness.CouncilMembers.GetVacantPositionsAsync(Guid.NewGuid()));
            Assert.Empty(await harness.CouncilMembers.GetVacantPositionsAsync(Guid.Empty));
            Assert.Null(await harness.CouncilMembers.GetCompositionAsync(Guid.NewGuid()));
            Assert.Null(await harness.CouncilMembers.GetCompositionAsync(Guid.Empty));
        }

        /// <summary>
        /// Requirement 51. A term with an end date in the past has expired whether or not
        /// anybody has recorded it, so the query finds the ones nobody has acted on as well as
        /// the ones already marked.
        /// </summary>
        [Fact]
        public async Task Terms_that_have_run_out_are_identified_before_anyone_records_them()
        {
            using var harness = new ServiceHarness();
            GivenACouncil(harness);

            var lapsed = AMembership();
            lapsed.TermStart = new DateTime(2019, 1, 1);
            lapsed.TermEnd = new DateTime(2024, 1, 1);

            var current = AMembership(eTraditionalCouncilMemberPosition.Secretary);
            current.FullName = "Palesa";
            current.IDNumber = PalesasId;
            current.TermEnd = DateTime.UtcNow.Date.AddYears(3);

            var openEnded = AMembership(eTraditionalCouncilMemberPosition.Treasurer);
            openEnded.FullName = "Tsepo";
            openEnded.IDNumber = "9202204720083";
            openEnded.TermStart = null;
            openEnded.TermEnd = null;

            Assert.False((await harness.CouncilMembers.CreateTraditionalCouncilMemberAsync(lapsed)).IsError);
            Assert.False((await harness.CouncilMembers.CreateTraditionalCouncilMemberAsync(current)).IsError);
            Assert.False((await harness.CouncilMembers.CreateTraditionalCouncilMemberAsync(openEnded)).IsError);

            var expired = (await harness.CouncilMembers.GetExpiredTermsAsync(CouncilId)).ToList();

            // Still recorded as active, and still found.
            var found = Assert.Single(expired);

            Assert.Equal(lapsed.Id, found.Id);
            Assert.Equal(eAppointmentStatus.Active, found.MembershipStatus);
            Assert.True(found.HasExpiredTerm);
        }

        /// <summary>
        /// The part of requirement 66 this module can answer on its own. Deliberately not a
        /// composite score: the council detail page's "stability" figure was
        /// (yearsActive * 2) + (membersCount * 1.5), which measures nothing.
        /// </summary>
        [Fact]
        public async Task A_councils_composition_is_counted()
        {
            using var harness = new ServiceHarness();
            GivenACouncil(harness);

            var chair = await GivenAMemberAsync(harness);

            var secretary = AMembership(eTraditionalCouncilMemberPosition.Secretary);
            secretary.FullName = "Palesa";
            secretary.IDNumber = PalesasId;
            Assert.False((await harness.CouncilMembers.CreateTraditionalCouncilMemberAsync(secretary)).IsError);

            Assert.False((await harness.CouncilMembers.SetMembershipStatusAsync(
                secretary.Id, eAppointmentStatus.Suspended, "Inquiry pending.")).IsError);

            var composition = await harness.CouncilMembers.GetCompositionAsync(CouncilId);

            Assert.Equal("Bakoena Traditional Council", composition.TraditionalCouncilName);
            Assert.Equal(2, composition.ActiveMembers);
            Assert.Equal(0, composition.FormerMembers);
            Assert.Equal(1, composition.SuspendedMembers);
            Assert.Equal(0, composition.RegisteredResidents);

            // Three of the five single-occupant offices are still empty.
            Assert.Equal(3, composition.Vacancies.Count);

            var chairCount = composition.ByPosition
                .Single(p => p.Position == eTraditionalCouncilMemberPosition.Chairperson);

            Assert.Equal(1, chairCount.Count);
            Assert.True(chairCount.IsSingleOccupant);

            Assert.False((await harness.CouncilMembers.SetMembershipStatusAsync(
                chair, eAppointmentStatus.Resigned, "Resigned.")).IsError);

            var after = await harness.CouncilMembers.GetCompositionAsync(CouncilId);

            Assert.Equal(1, after.ActiveMembers);
            Assert.Equal(1, after.FormerMembers);
        }

        /// <summary>
        /// Requirements 64, 71 and 72. A membership that has ended is still there to be read,
        /// and the register distinguishes the two rather than hiding the one.
        /// </summary>
        [Fact]
        public async Task Former_members_are_retained_and_shown_only_when_asked_for()
        {
            using var harness = new ServiceHarness();
            GivenACouncil(harness);

            var member = await GivenAMemberAsync(harness);

            Assert.False((await harness.CouncilMembers.SetMembershipStatusAsync(
                member, eAppointmentStatus.Retired, "Retired after twenty years.")).IsError);

            Assert.Empty(await harness.CouncilMembers.GetMembersAsync(CouncilId));

            var withFormer = Assert.Single(
                await harness.CouncilMembers.GetMembersAsync(CouncilId, includeFormer: true));

            Assert.False(withFormer.IsActive);
            Assert.Equal(eAppointmentStatus.Retired, withFormer.MembershipStatus);

            // And the history survives with it - requirement 65.
            Assert.Equal(2, (await harness.CouncilMembers.GetMembershipHistoryAsync(member)).Count());
        }

        /// <summary>
        /// Recording the standing a membership already holds is refused rather than appending
        /// an entry saying nothing changed.
        /// </summary>
        [Fact]
        public async Task Recording_the_same_standing_twice_is_refused()
        {
            using var harness = new ServiceHarness();
            GivenACouncil(harness);

            var member = await GivenAMemberAsync(harness);

            var status = await harness.CouncilMembers.SetMembershipStatusAsync(
                member, eAppointmentStatus.Active, "Still serving.");

            Assert.True(status.IsError);
            Assert.Contains("already recorded as active", status.Message);

            var position = await harness.CouncilMembers.ChangePositionAsync(
                member, eTraditionalCouncilMemberPosition.Chairperson, "No change.");

            Assert.True(position.IsError);
            Assert.Contains("already holds the position", position.Message);
        }

        /// <summary>
        /// An unknown membership is reported, not thrown, and nothing is written.
        /// </summary>
        [Fact]
        public async Task Changing_an_unknown_membership_is_reported()
        {
            using var harness = new ServiceHarness();
            GivenACouncil(harness);

            Assert.Contains(
                "not found",
                (await harness.CouncilMembers.SetMembershipStatusAsync(
                    Guid.NewGuid(), eAppointmentStatus.Retired, "Retired.")).Message);

            Assert.Contains(
                "must be identified",
                (await harness.CouncilMembers.SetMembershipStatusAsync(
                    Guid.Empty, eAppointmentStatus.Retired, "Retired.")).Message);

            Assert.Contains(
                "not found",
                (await harness.CouncilMembers.ChangePositionAsync(
                    Guid.NewGuid(), eTraditionalCouncilMemberPosition.Secretary, "Moved.")).Message);

            Assert.Contains(
                "not found",
                (await harness.CouncilMembers.RenewTermAsync(
                    Guid.NewGuid(), DateTime.UtcNow.Date.AddYears(1), "Renewed.")).Message);
        }

        /// <summary>Adds the council and village the tests hang off.</summary>
        /// <param name="harness">The harness under test.</param>
        private static void GivenACouncil(ServiceHarness harness)
        {
            harness.GivenAMunicipality();
            harness.GivenACouncil(CouncilId, "Bakoena Traditional Council");
            harness.GivenAVillage(VillageId, "Tholang", CouncilId);
        }

        /// <summary>Records the council's determined size, as requirement 67's screen does.</summary>
        /// <param name="harness">The harness under test.</param>
        /// <param name="seats">The determined number of seats.</param>
        private static async Task GivenADeterminedSizeAsync(ServiceHarness harness, int seats)
        {
            var response = await harness.Compliance.SaveRuleAsync(new CouncilCompositionRuleViewModel
            {
                TraditionalCouncilId = CouncilId,
                MaximumMembers = seats,
                DeterminedBy = "The Premier's determination of 12 March 2024",
                DeterminedOn = new DateTime(2024, 3, 12),
            });

            Assert.False(response.IsError, response.Message);
        }

        /// <summary>Appoints a chairperson and returns the membership's identifier.</summary>
        /// <param name="harness">The harness under test.</param>
        /// <returns>The membership's identifier.</returns>
        private static async Task<Guid> GivenAMemberAsync(ServiceHarness harness)
        {
            var model = AMembership();

            Assert.False((await harness.CouncilMembers.CreateTraditionalCouncilMemberAsync(model)).IsError);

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
    }
}
