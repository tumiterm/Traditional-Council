// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Purpose:         Registering, reading and correcting a council membership.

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
    /// Covers Module 03 Phase A: a membership that validates, knows who the member is, and
    /// can be read and corrected afterwards.
    /// </summary>
    public class CouncilMembershipRecordTests
    {
        /// <summary>Valid South African ID numbers, Luhn check digit included.</summary>
        private const string ThabosId = "7505065800089";
        private const string PalesasId = "8001015009087";

        private static readonly Guid CouncilId = Guid.Parse("33333333-3333-3333-3333-333333333331");
        private static readonly Guid OtherCouncilId = Guid.Parse("33333333-3333-3333-3333-333333333332");
        private static readonly Guid VillageId = Guid.Parse("55555555-5555-5555-5555-555555555551");
        private static readonly Guid ResidentId = Guid.Parse("66666666-6666-6666-6666-666666666661");

        /// <summary>
        /// Requirement 1, and the whole point of Phase A: a membership is recorded, with the
        /// signed-in user against it rather than the hardcoded "System" the service used.
        /// </summary>
        [Fact]
        public async Task A_membership_is_recorded_with_the_signed_in_user()
        {
            using var harness = new ServiceHarness("nthabiseng@council.test");
            GivenACouncil(harness);

            var model = AMembership();

            Assert.False((await harness.CouncilMembers.CreateTraditionalCouncilMemberAsync(model)).IsError);

            var stored = harness.ReloadMember(model.Id);

            Assert.Equal("nthabiseng@council.test", stored.CreatedBy);
            Assert.Equal("nthabiseng@council.test", stored.ModifiedBy);
            Assert.Equal(eAppointmentStatus.Active, stored.MembershipStatus);
            Assert.True(stored.IsActive);
        }

        /// <summary>
        /// Requirement 5's alternative identification reference, and one of the three keys
        /// requirement 62 searches on. Generated, because a council cannot be asked to invent
        /// one that is unique.
        /// </summary>
        [Fact]
        public async Task Every_membership_is_given_its_own_reference()
        {
            using var harness = new ServiceHarness();
            GivenACouncil(harness);

            var first = AMembership();
            var second = AMembership(position: eTraditionalCouncilMemberPosition.Secretary);
            second.FullName = "Palesa";
            second.IDNumber = PalesasId;

            Assert.False((await harness.CouncilMembers.CreateTraditionalCouncilMemberAsync(first)).IsError);
            Assert.False((await harness.CouncilMembers.CreateTraditionalCouncilMemberAsync(second)).IsError);

            Assert.StartsWith("TCM-", first.MembershipReference);
            Assert.NotEqual(first.MembershipReference, second.MembershipReference);
        }

        /// <summary>
        /// Requirements 2 and 3. Appointing a registered resident points at their record; it
        /// does not copy their name, and the resolved name comes from the resident.
        /// </summary>
        [Fact]
        public async Task Appointing_a_registered_resident_does_not_copy_their_particulars()
        {
            using var harness = new ServiceHarness();
            GivenACouncil(harness);
            harness.GivenACommunityMember(ResidentId, "Thabo", "Letsie", ThabosId, VillageId);

            var model = new TraditionalCouncilMemberViewModel
            {
                TraditionalCouncilId = CouncilId,
                CommunityMemberId = ResidentId,
                Position = eTraditionalCouncilMemberPosition.Chairperson,
                AppointmentDate = new DateTime(2024, 3, 1),
            };

            Assert.False((await harness.CouncilMembers.CreateTraditionalCouncilMemberAsync(model)).IsError);

            var stored = harness.ReloadMember(model.Id);

            // The particulars live on the resident record, not on the membership.
            Assert.Null(stored.FullName);
            Assert.Null(stored.LastName);
            Assert.Null(stored.IDNumber);

            // And the name on display is resolved from them.
            Assert.Contains("Thabo", stored.Name);
            Assert.Contains("Letsie", stored.Name);
        }

        /// <summary>
        /// Requirement 3 again, from the other side. The registration form used to offer a
        /// resident dropdown <i>and</i> a name box and store both, so one person's name was
        /// held twice with nothing keeping the two in step.
        /// </summary>
        [Fact]
        public async Task A_resident_cannot_also_carry_their_own_particulars()
        {
            using var harness = new ServiceHarness();
            GivenACouncil(harness);
            harness.GivenACommunityMember(ResidentId, "Thabo", "Letsie", ThabosId, VillageId);

            var model = new TraditionalCouncilMemberViewModel
            {
                TraditionalCouncilId = CouncilId,
                CommunityMemberId = ResidentId,
                FullName = "Thabo",
                LastName = "Letsie",
                Position = eTraditionalCouncilMemberPosition.Secretary,
                AppointmentDate = new DateTime(2024, 3, 1),
            };

            var response = await harness.CouncilMembers.CreateTraditionalCouncilMemberAsync(model);

            Assert.True(response.IsError);
            Assert.Contains("come from their community record", response.Message);
        }

        /// <summary>
        /// A membership that names neither a resident nor a person is not a membership. The
        /// old service accepted it and stored a row with no identity at all.
        /// </summary>
        [Fact]
        public async Task A_membership_must_say_who_the_member_is()
        {
            using var harness = new ServiceHarness();
            GivenACouncil(harness);

            var response = await harness.CouncilMembers.CreateTraditionalCouncilMemberAsync(
                new TraditionalCouncilMemberViewModel
                {
                    TraditionalCouncilId = CouncilId,
                    Position = eTraditionalCouncilMemberPosition.Treasurer,
                    AppointmentDate = new DateTime(2024, 1, 1),
                });

            Assert.True(response.IsError);
            Assert.Contains("Select the registered community member", response.Message);
        }

        /// <summary>
        /// Requirement 5. A member who is not on the residents' register is held to the same
        /// identification rules as every other person the system records - the old service
        /// validated nothing whatsoever.
        /// </summary>
        [Fact]
        public async Task An_identification_number_is_checked()
        {
            using var harness = new ServiceHarness();
            GivenACouncil(harness);

            var model = AMembership();
            model.IDNumber = "1234567890123";

            var response = await harness.CouncilMembers.CreateTraditionalCouncilMemberAsync(model);

            Assert.True(response.IsError);
            Assert.Contains("not a valid South African ID number", response.Message);
        }

        /// <summary>
        /// A foreign national holds a passport, which has no South African check digit. The
        /// shared validator already knows this; the point is that the membership path uses it.
        /// </summary>
        [Fact]
        public async Task A_passport_is_accepted_for_a_foreign_national()
        {
            using var harness = new ServiceHarness();
            GivenACouncil(harness);

            var model = AMembership();
            model.IDNumber = "A01234567";
            model.IsForeigner = true;

            Assert.False((await harness.CouncilMembers.CreateTraditionalCouncilMemberAsync(model)).IsError);
        }

        /// <summary>
        /// The council has to exist. Nothing checked it, so a membership could be recorded
        /// against an identifier that was never a council.
        /// </summary>
        [Fact]
        public async Task A_membership_needs_a_council_that_exists()
        {
            using var harness = new ServiceHarness();
            GivenACouncil(harness);

            var model = AMembership();
            model.TraditionalCouncilId = Guid.NewGuid();

            var response = await harness.CouncilMembers.CreateTraditionalCouncilMemberAsync(model);

            Assert.True(response.IsError);
            Assert.Contains("traditional council was not found", response.Message);
        }

        /// <summary>
        /// Requirements 12 and 13. An appointment in the future has not happened, and a term
        /// that ends before it starts is not a term.
        /// </summary>
        [Fact]
        public async Task Appointment_and_term_dates_have_to_make_sense()
        {
            using var harness = new ServiceHarness();
            GivenACouncil(harness);

            var future = AMembership();
            future.AppointmentDate = DateTime.UtcNow.Date.AddDays(1);

            Assert.Contains(
                "cannot be in the future",
                (await harness.CouncilMembers.CreateTraditionalCouncilMemberAsync(future)).Message);

            var backwards = AMembership();
            backwards.TermStart = new DateTime(2024, 1, 1);
            backwards.TermEnd = new DateTime(2023, 1, 1);

            Assert.Contains(
                "must end after it commences",
                (await harness.CouncilMembers.CreateTraditionalCouncilMemberAsync(backwards)).Message);

            var missing = AMembership();
            missing.AppointmentDate = default;

            Assert.Contains(
                "appointment or election date is required",
                (await harness.CouncilMembers.CreateTraditionalCouncilMemberAsync(missing)).Message);
        }

        /// <summary>
        /// Requirement 21. The check that was meant to do this queried the
        /// <c>TraditionalCouncil</c> table for a council whose name matched the member's, so
        /// it could never see a membership at all.
        /// </summary>
        [Fact]
        public async Task The_same_resident_cannot_hold_two_current_memberships_of_one_council()
        {
            using var harness = new ServiceHarness();
            GivenACouncil(harness);
            harness.GivenACommunityMember(ResidentId, "Thabo", "Letsie", ThabosId, VillageId);

            var first = new TraditionalCouncilMemberViewModel
            {
                TraditionalCouncilId = CouncilId,
                CommunityMemberId = ResidentId,
                Position = eTraditionalCouncilMemberPosition.Secretary,
                AppointmentDate = new DateTime(2024, 1, 1),
            };

            var second = first with { Position = eTraditionalCouncilMemberPosition.Member };

            Assert.False((await harness.CouncilMembers.CreateTraditionalCouncilMemberAsync(first)).IsError);

            var response = await harness.CouncilMembers.CreateTraditionalCouncilMemberAsync(second);

            Assert.True(response.IsError);
            Assert.Contains("already holds a current membership", response.Message);
        }

        /// <summary>
        /// Requirement 21 for a member who is not a registered resident: the identification
        /// number is the only thing that says it is the same person.
        /// </summary>
        [Fact]
        public async Task The_same_identification_number_cannot_hold_two_current_memberships()
        {
            using var harness = new ServiceHarness();
            GivenACouncil(harness);

            Assert.False((await harness.CouncilMembers.CreateTraditionalCouncilMemberAsync(AMembership())).IsError);

            var again = AMembership(position: eTraditionalCouncilMemberPosition.Treasurer);

            var response = await harness.CouncilMembers.CreateTraditionalCouncilMemberAsync(again);

            Assert.True(response.IsError);
            Assert.Contains("already holds a current membership", response.Message);
        }

        /// <summary>
        /// The rule is per council, not global. One person may serve on two councils, and the
        /// filtered indexes are keyed on the council for that reason.
        /// </summary>
        [Fact]
        public async Task One_person_may_serve_on_two_different_councils()
        {
            using var harness = new ServiceHarness();
            GivenACouncil(harness);
            harness.GivenACouncil(OtherCouncilId, "Mokoena Traditional Council");

            Assert.False((await harness.CouncilMembers.CreateTraditionalCouncilMemberAsync(AMembership())).IsError);

            var elsewhere = AMembership();
            elsewhere.TraditionalCouncilId = OtherCouncilId;

            Assert.False((await harness.CouncilMembers.CreateTraditionalCouncilMemberAsync(elsewhere)).IsError);
        }

        /// <summary>
        /// Requirement 35. There was no update path at all: a registered member could not be
        /// corrected, not even a mistyped surname.
        /// </summary>
        [Fact]
        public async Task A_membership_can_be_corrected()
        {
            using var harness = new ServiceHarness("clerk@council.test");
            GivenACouncil(harness);

            var model = AMembership();
            Assert.False((await harness.CouncilMembers.CreateTraditionalCouncilMemberAsync(model)).IsError);

            var correction = await harness.CouncilMembers.GetTraditionalCouncilMemberAsync(model.Id);
            correction.LastName = "Letsie-Mofokeng";
            correction.ContactNumber = "0821234567";
            correction.AppointingAuthority = "Royal family council";
            correction.AppointmentReference = "RES-2024-07";
            correction.Notes = "Elected at the general meeting.";

            Assert.False((await harness.CouncilMembers.UpdateTraditionalCouncilMemberAsync(correction)).IsError);

            var stored = harness.ReloadMember(model.Id);

            Assert.Equal("Letsie-Mofokeng", stored.LastName);
            Assert.Contains("Letsie-Mofokeng", stored.Name);
            Assert.Equal("Royal family council", stored.AppointingAuthority);
            Assert.Equal("RES-2024-07", stored.AppointmentReference);
        }

        /// <summary>
        /// Correcting details is not how a member changes position or standing. Each of those
        /// records history, and an update that quietly did them would lose the account of what
        /// happened - requirement 36 turns on exactly this.
        /// </summary>
        [Fact]
        public async Task Correcting_details_cannot_move_a_member_or_change_their_standing()
        {
            using var harness = new ServiceHarness();
            GivenACouncil(harness);

            var model = AMembership();
            Assert.False((await harness.CouncilMembers.CreateTraditionalCouncilMemberAsync(model)).IsError);

            var correction = await harness.CouncilMembers.GetTraditionalCouncilMemberAsync(model.Id);
            correction.Position = eTraditionalCouncilMemberPosition.Treasurer;
            correction.MembershipStatus = eAppointmentStatus.Resigned;
            correction.TraditionalCouncilId = OtherCouncilId;

            Assert.False((await harness.CouncilMembers.UpdateTraditionalCouncilMemberAsync(correction)).IsError);

            var stored = harness.ReloadMember(model.Id);

            Assert.Equal(eTraditionalCouncilMemberPosition.Chairperson, stored.Position);
            Assert.Equal(eAppointmentStatus.Active, stored.MembershipStatus);
            Assert.Equal(CouncilId, stored.TraditionalCouncilId);
        }

        /// <summary>
        /// Requirements 71 and 72. There is no delete, and the service says so rather than
        /// quietly doing nothing - which is what the generic repository would have done,
        /// because its soft delete is commented out.
        /// </summary>
        [Fact]
        public async Task A_membership_cannot_be_deleted()
        {
            using var harness = new ServiceHarness();
            GivenACouncil(harness);

            var model = AMembership();
            Assert.False((await harness.CouncilMembers.CreateTraditionalCouncilMemberAsync(model)).IsError);

            var response = await harness.CouncilMembers.DeleteTraditionalCouncilMemberAsync(model.Id);

            Assert.True(response.IsError);
            Assert.Contains("retained and cannot be deleted", response.Message);
            Assert.NotNull(harness.ReloadMember(model.Id));
        }

        /// <summary>
        /// Requirements 62, 63 and 64. There was no read method at all - three of the five
        /// service methods that could have answered this threw.
        /// </summary>
        [Fact]
        public async Task Members_can_be_searched_and_filtered()
        {
            using var harness = new ServiceHarness();
            GivenACouncil(harness);

            var thabo = AMembership();
            var palesa = AMembership(position: eTraditionalCouncilMemberPosition.Treasurer);
            palesa.FullName = "Palesa";
            palesa.LastName = "Mokoena";
            palesa.IDNumber = PalesasId;

            Assert.False((await harness.CouncilMembers.CreateTraditionalCouncilMemberAsync(thabo)).IsError);
            Assert.False((await harness.CouncilMembers.CreateTraditionalCouncilMemberAsync(palesa)).IsError);

            // By name.
            Assert.Single(await harness.CouncilMembers.GetMembersAsync(search: "Palesa"));

            // By identification number.
            Assert.Single(await harness.CouncilMembers.GetMembersAsync(search: ThabosId));

            // By membership reference.
            Assert.Single(await harness.CouncilMembers.GetMembersAsync(search: palesa.MembershipReference));

            // By position.
            Assert.Single(await harness.CouncilMembers.GetMembersAsync(
                position: eTraditionalCouncilMemberPosition.Treasurer));

            Assert.Equal(2, (await harness.CouncilMembers.GetAllTraditionalCouncilMembersAsync()).Count());
        }

        /// <summary>
        /// An unknown membership is not an error page, and an empty identifier is not a
        /// database round trip.
        /// </summary>
        [Fact]
        public async Task An_unknown_membership_reads_as_nothing()
        {
            using var harness = new ServiceHarness();

            Assert.Null(await harness.CouncilMembers.GetTraditionalCouncilMemberAsync(Guid.NewGuid()));
            Assert.Null(await harness.CouncilMembers.GetTraditionalCouncilMemberAsync(Guid.Empty));
            Assert.Empty(await harness.CouncilMembers.GetMembershipHistoryAsync(Guid.Empty));
        }

        /// <summary>
        /// Requirements 76 and 77. The appointment itself is the first entry in the history,
        /// so a membership is never a fact with no account of where it came from.
        /// </summary>
        [Fact]
        public async Task Recording_a_membership_starts_its_history()
        {
            using var harness = new ServiceHarness("registrar@council.test");
            GivenACouncil(harness);

            var model = AMembership();
            model.AppointingAuthority = "Premier of the Free State";
            model.AppointmentReference = "GN-2024-118";

            Assert.False((await harness.CouncilMembers.CreateTraditionalCouncilMemberAsync(model)).IsError);

            var entry = Assert.Single(await harness.CouncilMembers.GetMembershipHistoryAsync(model.Id));

            Assert.Equal(eCouncilMembershipChangeType.Appointment, entry.ChangeType);
            Assert.Equal("Chairperson", entry.NewValue);
            Assert.Equal("Premier of the Free State", entry.Authority);
            Assert.Equal("registrar@council.test", entry.RecordedBy);
            Assert.Equal(model.AppointmentDate.Date, entry.EffectiveOn);
        }

        /// <summary>Adds the council and the village a resident needs.</summary>
        /// <param name="harness">The harness under test.</param>
        private static void GivenACouncil(ServiceHarness harness)
        {
            harness.GivenAMunicipality();
            harness.GivenACouncil(CouncilId, "Bakoena Traditional Council");
            harness.GivenAVillage(VillageId, "Tholang", CouncilId);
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
