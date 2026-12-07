// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Purpose:         Where a council member answers for, where they work, and leaders who serve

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

namespace ForekBase.Tests.CouncilMembers
{
    /// <summary>
    /// Covers Module 03 Phase D: requirements 7, 25 and 28.
    /// </summary>
    /// <remarks>
    /// What the module could not do before this. A membership knew its council and nothing
    /// finer, so requirement 7 - the village, section and ward the member is associated with
    /// - had nowhere to live, and requirement 67's "one member per village" had nothing to
    /// count. Requirement 25, the Traditional Council Office the member is based at, was
    /// absent although the offices themselves have existed all along. Requirement 28, a
    /// traditional leader also serving as a council member, could only be recorded by typing
    /// the chief's name and identification number into the membership by hand - a second copy
    /// of a person this system already holds, which is exactly what requirement 3 forbids.
    /// </remarks>
    public class CouncilMemberPlaceTests
    {
        private const string ThabosId = "7505065800089";
        private const string PalesasId = "8001015009087";
        private const string DineosId = "7506155800005";
        private const string KhotsosId = "6203015800000";

        private static readonly Guid CouncilId = Guid.Parse("33333333-3333-3333-3333-3333333333d1");
        private static readonly Guid OtherCouncilId = Guid.Parse("33333333-3333-3333-3333-3333333333d2");
        private static readonly Guid ChiefId = Guid.Parse("44444444-4444-4444-4444-4444444444d1");
        private static readonly Guid OtherChiefId = Guid.Parse("44444444-4444-4444-4444-4444444444d2");
        private static readonly Guid HeadmanId = Guid.Parse("44444444-4444-4444-4444-4444444444d3");
        private static readonly Guid OutsideHeadmanId = Guid.Parse("44444444-4444-4444-4444-4444444444d4");
        private static readonly Guid VillageId = Guid.Parse("55555555-5555-5555-5555-5555555555d1");
        private static readonly Guid OtherVillageId = Guid.Parse("55555555-5555-5555-5555-5555555555d2");
        private static readonly Guid SectionId = Guid.Parse("66666666-6666-6666-6666-6666666666d1");
        private static readonly Guid OtherSectionId = Guid.Parse("66666666-6666-6666-6666-6666666666d2");
        private static readonly Guid WardId = Guid.Parse("77777777-7777-7777-7777-7777777777d1");
        private static readonly Guid UndeclaredWardId = Guid.Parse("77777777-7777-7777-7777-7777777777d2");
        private static readonly Guid OfficeId = Guid.Parse("88888888-8888-8888-8888-8888888888d1");
        private static readonly Guid OtherOfficeId = Guid.Parse("88888888-8888-8888-8888-8888888888d2");

        #region The area a member answers for

        /// <summary>
        /// Requirement 7. The village, section and ward a member is associated with on the
        /// council, which the record could not hold at all.
        /// </summary>
        [Fact]
        public async Task A_member_is_associated_with_a_village_section_and_ward()
        {
            using var harness = await AHarnessAsync();
            harness.GivenTheCouncilPositions();

            var model = AMembership();
            model.VillageId = VillageId;
            model.VillageSectionId = SectionId;
            model.WardId = WardId;

            var response = await harness.CouncilMembers.CreateTraditionalCouncilMemberAsync(model);

            Assert.False(response.IsError, response.Message);

            var stored = harness.ReloadMember(model.Id);

            Assert.Equal(VillageId, stored.VillageId);
            Assert.Equal(SectionId, stored.VillageSectionId);
            Assert.Equal(WardId, stored.WardId);
        }

        /// <summary>
        /// Requirement 7. None of it is required: a council that has not decided which
        /// village a member answers for can still record the member.
        /// </summary>
        [Fact]
        public async Task A_member_needs_no_village_at_all()
        {
            using var harness = await AHarnessAsync();
            harness.GivenTheCouncilPositions();

            var model = AMembership();

            Assert.False((await harness.CouncilMembers.CreateTraditionalCouncilMemberAsync(model)).IsError);

            var stored = harness.ReloadMember(model.Id);

            Assert.Null(stored.VillageId);
            Assert.Null(stored.VillageSectionId);
            Assert.Null(stored.WardId);
        }

        /// <summary>
        /// Requirement 7. A village under another council is not this council's to hand out,
        /// and the database cannot refuse it - the foreign key only says the village exists.
        /// </summary>
        [Fact]
        public async Task A_village_of_another_council_is_refused()
        {
            using var harness = await AHarnessAsync();
            harness.GivenTheCouncilPositions();

            var model = AMembership();
            model.VillageId = OtherVillageId;

            var response = await harness.CouncilMembers.CreateTraditionalCouncilMemberAsync(model);

            Assert.True(response.IsError);
            Assert.Contains("belongs to another traditional council", response.Message);
        }

        /// <summary>Requirement 7. A village that does not exist is refused by name.</summary>
        [Fact]
        public async Task A_village_that_does_not_exist_is_refused()
        {
            using var harness = await AHarnessAsync();
            harness.GivenTheCouncilPositions();

            var model = AMembership();
            model.VillageId = Guid.NewGuid();

            var response = await harness.CouncilMembers.CreateTraditionalCouncilMemberAsync(model);

            Assert.True(response.IsError);
            Assert.Contains("village was not found", response.Message);
        }

        /// <summary>
        /// Requirement 7. A section sits inside a village, so a section with no village names
        /// a place nobody can locate.
        /// </summary>
        [Fact]
        public async Task A_section_without_its_village_is_refused()
        {
            using var harness = await AHarnessAsync();
            harness.GivenTheCouncilPositions();

            var model = AMembership();
            model.VillageSectionId = SectionId;

            var response = await harness.CouncilMembers.CreateTraditionalCouncilMemberAsync(model);

            Assert.True(response.IsError);
            Assert.Contains("name the village as well", response.Message);
        }

        /// <summary>
        /// Requirement 7. The section knows its own village, so the pair posted is checked
        /// against the section's record rather than taken on trust.
        /// </summary>
        [Fact]
        public async Task A_section_of_a_different_village_is_refused()
        {
            using var harness = await AHarnessAsync();
            harness.GivenTheCouncilPositions();

            var model = AMembership();
            model.VillageId = VillageId;
            model.VillageSectionId = OtherSectionId;

            var response = await harness.CouncilMembers.CreateTraditionalCouncilMemberAsync(model);

            Assert.True(response.IsError);
            Assert.Contains("not a section of the village named", response.Message);
        }

        /// <summary>
        /// Requirement 7. The municipal wards a council covers are recorded against the
        /// council; one that was never declared is not the council's to assign.
        /// </summary>
        [Fact]
        public async Task A_ward_the_council_does_not_cover_is_refused()
        {
            using var harness = await AHarnessAsync();
            harness.GivenTheCouncilPositions();

            var model = AMembership();
            model.WardId = UndeclaredWardId;

            var response = await harness.CouncilMembers.CreateTraditionalCouncilMemberAsync(model);

            Assert.True(response.IsError);
            Assert.Contains("not one this traditional council covers", response.Message);
        }

        /// <summary>
        /// Requirement 7. The association is corrected on the membership, unlike who holds
        /// the seat: a village renamed or a member reassigned to another area is a correction.
        /// </summary>
        [Fact]
        public async Task The_area_a_member_answers_for_is_corrected()
        {
            using var harness = await AHarnessAsync();
            harness.GivenTheCouncilPositions();

            var model = AMembership();
            model.VillageId = VillageId;
            model.VillageSectionId = SectionId;

            Assert.False((await harness.CouncilMembers.CreateTraditionalCouncilMemberAsync(model)).IsError);

            var correction = AMembership();
            correction.Id = model.Id;
            correction.VillageId = VillageId;
            correction.VillageSectionId = null;
            correction.WardId = WardId;

            var response = await harness.CouncilMembers.UpdateTraditionalCouncilMemberAsync(correction);

            Assert.False(response.IsError, response.Message);

            var stored = harness.ReloadMember(model.Id);

            Assert.Equal(VillageId, stored.VillageId);
            Assert.Null(stored.VillageSectionId);
            Assert.Equal(WardId, stored.WardId);
        }

        /// <summary>
        /// Requirement 7. A correction is validated as a registration is - the update path
        /// cannot be the way a village of another council gets onto a membership.
        /// </summary>
        [Fact]
        public async Task A_correction_cannot_smuggle_in_another_councils_village()
        {
            using var harness = await AHarnessAsync();
            harness.GivenTheCouncilPositions();

            var member = await AMemberAsync(harness);

            var correction = AMembership();
            correction.Id = member;
            correction.VillageId = OtherVillageId;

            var response = await harness.CouncilMembers.UpdateTraditionalCouncilMemberAsync(correction);

            Assert.True(response.IsError);
            Assert.Contains("belongs to another traditional council", response.Message);
        }

        #endregion

        #region The office the member works from

        /// <summary>Requirement 25. The office a member is based at.</summary>
        [Fact]
        public async Task A_member_is_based_at_a_council_office()
        {
            using var harness = await AHarnessAsync();
            harness.GivenTheCouncilPositions();

            var model = AMembership();
            model.TraditionalCouncilOfficeId = OfficeId;

            var response = await harness.CouncilMembers.CreateTraditionalCouncilMemberAsync(model);

            Assert.False(response.IsError, response.Message);
            Assert.Equal(OfficeId, harness.ReloadMember(model.Id).TraditionalCouncilOfficeId);
        }

        /// <summary>Requirement 25. An office of another council is refused.</summary>
        [Fact]
        public async Task An_office_of_another_council_is_refused()
        {
            using var harness = await AHarnessAsync();
            harness.GivenTheCouncilPositions();

            var model = AMembership();
            model.TraditionalCouncilOfficeId = OtherOfficeId;

            var response = await harness.CouncilMembers.CreateTraditionalCouncilMemberAsync(model);

            Assert.True(response.IsError);
            Assert.Contains("belongs to another traditional council", response.Message);
        }

        /// <summary>Requirement 25. An office that does not exist is refused by name.</summary>
        [Fact]
        public async Task An_office_that_does_not_exist_is_refused()
        {
            using var harness = await AHarnessAsync();
            harness.GivenTheCouncilPositions();

            var model = AMembership();
            model.TraditionalCouncilOfficeId = Guid.NewGuid();

            var response = await harness.CouncilMembers.CreateTraditionalCouncilMemberAsync(model);

            Assert.True(response.IsError);
            Assert.Contains("office was not found", response.Message);
        }

        #endregion

        #region A traditional leader who also serves

        /// <summary>
        /// Requirement 28. The council's senior traditional leader holds a membership, and
        /// his particulars stay on his own record rather than being copied onto it.
        /// </summary>
        [Fact]
        public async Task The_councils_chief_holds_a_membership()
        {
            using var harness = await AHarnessAsync();
            harness.GivenTheCouncilPositions();

            var model = ALeaderMembership();
            model.ChiefId = ChiefId;

            var response = await harness.CouncilMembers.CreateTraditionalCouncilMemberAsync(model);

            Assert.False(response.IsError, response.Message);

            var stored = harness.ReloadMember(model.Id);

            Assert.Equal(ChiefId, stored.ChiefId);
            Assert.Null(stored.HeadsmanId);
            Assert.Null(stored.CommunityMemberId);

            // Requirement 3. The leader's name and identification number live on the chief's
            // record. A copy here is a second version of the same person that can go stale.
            Assert.Null(stored.IDNumber);
            Assert.Null(stored.FullName);
            Assert.Contains("Morena", stored.Name);
        }

        /// <summary>
        /// Requirement 28. A headman under the council's own leader holds a membership.
        /// </summary>
        [Fact]
        public async Task A_headman_under_the_councils_chief_holds_a_membership()
        {
            using var harness = await AHarnessAsync();
            harness.GivenTheCouncilPositions();

            var model = ALeaderMembership();
            model.HeadsmanId = HeadmanId;

            var response = await harness.CouncilMembers.CreateTraditionalCouncilMemberAsync(model);

            Assert.False(response.IsError, response.Message);

            var stored = harness.ReloadMember(model.Id);

            Assert.Equal(HeadmanId, stored.HeadsmanId);
            Assert.Null(stored.ChiefId);
            Assert.Null(stored.IDNumber);
        }

        /// <summary>
        /// Requirement 28. A chief who leads a different council does not sit on this one as
        /// its senior traditional leader.
        /// </summary>
        [Fact]
        public async Task A_chief_of_another_council_is_refused()
        {
            using var harness = await AHarnessAsync();
            harness.GivenTheCouncilPositions();

            var model = ALeaderMembership();
            model.ChiefId = OtherChiefId;

            var response = await harness.CouncilMembers.CreateTraditionalCouncilMemberAsync(model);

            Assert.True(response.IsError);
            Assert.Contains("is not the senior traditional leader of", response.Message);
        }

        /// <summary>
        /// Requirement 28. A headman serving under another chief is not a headman of this
        /// council's area.
        /// </summary>
        [Fact]
        public async Task A_headman_under_another_chief_is_refused()
        {
            using var harness = await AHarnessAsync();
            harness.GivenTheCouncilPositions();

            var model = ALeaderMembership();
            model.HeadsmanId = OutsideHeadmanId;

            var response = await harness.CouncilMembers.CreateTraditionalCouncilMemberAsync(model);

            Assert.True(response.IsError);
            Assert.Contains("does not serve under the senior traditional leader", response.Message);
        }

        /// <summary>
        /// Requirement 28. A headman who has left office is not appointed as one, and the
        /// picker leaves him out for the same reason.
        /// </summary>
        [Fact]
        public async Task A_headman_who_has_left_office_is_refused()
        {
            using var harness = await AHarnessAsync();
            harness.GivenTheCouncilPositions();

            var formerId = Guid.Parse("44444444-4444-4444-4444-4444444444d9");
            harness.GivenAHeadman(formerId, "Tsietsi", ChiefId, eAppointmentStatus.Resigned);

            var model = ALeaderMembership();
            model.HeadsmanId = formerId;

            var response = await harness.CouncilMembers.CreateTraditionalCouncilMemberAsync(model);

            Assert.True(response.IsError);
            Assert.Contains("no longer serves as a headman", response.Message);

            var choices = await harness.CouncilMembers.GetPlaceChoicesAsync(CouncilId);

            Assert.DoesNotContain(choices.Leaders, l => l.Id == formerId);
        }

        /// <summary>
        /// Requirement 28, and the identity rule the whole module rests on. A membership is
        /// held by one person, so naming two of a resident, a chief and a headman is refused.
        /// </summary>
        [Fact]
        public async Task A_membership_names_one_person_only()
        {
            using var harness = await AHarnessAsync();
            harness.GivenTheCouncilPositions();

            var model = ALeaderMembership();
            model.ChiefId = ChiefId;
            model.HeadsmanId = HeadmanId;

            var response = await harness.CouncilMembers.CreateTraditionalCouncilMemberAsync(model);

            Assert.True(response.IsError);
            Assert.Contains("not more than one of them", response.Message);
        }

        /// <summary>
        /// Requirement 28. A leader's particulars come from their own record, so filling in a
        /// name and identification number beside the leader is refused rather than silently
        /// dropped - the user needs to know which of the two the system kept.
        /// </summary>
        [Fact]
        public async Task A_leader_alongside_typed_particulars_is_refused()
        {
            using var harness = await AHarnessAsync();
            harness.GivenTheCouncilPositions();

            var model = AMembership();
            model.ChiefId = ChiefId;

            var response = await harness.CouncilMembers.CreateTraditionalCouncilMemberAsync(model);

            Assert.True(response.IsError);
            Assert.Contains("come from their own record", response.Message);
        }

        /// <summary>
        /// Requirement 28 with requirement 21. One leader, one current membership of a
        /// council - the same guarantee a resident and an identification number already had.
        /// </summary>
        [Fact]
        public async Task A_leader_holds_one_current_membership_of_a_council()
        {
            using var harness = await AHarnessAsync();
            harness.GivenTheCouncilPositions();

            var first = ALeaderMembership();
            first.ChiefId = ChiefId;

            Assert.False((await harness.CouncilMembers.CreateTraditionalCouncilMemberAsync(first)).IsError);

            var second = ALeaderMembership(eTraditionalCouncilMemberPosition.Elder);
            second.ChiefId = ChiefId;

            var response = await harness.CouncilMembers.CreateTraditionalCouncilMemberAsync(second);

            Assert.True(response.IsError);
            Assert.Contains("already holds a current membership", response.Message);
        }

        /// <summary>
        /// Requirement 28. The same guarantee for a headman, which is a separate column and
        /// so a separate index.
        /// </summary>
        [Fact]
        public async Task A_headman_holds_one_current_membership_of_a_council()
        {
            using var harness = await AHarnessAsync();
            harness.GivenTheCouncilPositions();

            var first = ALeaderMembership();
            first.HeadsmanId = HeadmanId;

            Assert.False((await harness.CouncilMembers.CreateTraditionalCouncilMemberAsync(first)).IsError);

            var second = ALeaderMembership(eTraditionalCouncilMemberPosition.Elder);
            second.HeadsmanId = HeadmanId;

            var response = await harness.CouncilMembers.CreateTraditionalCouncilMemberAsync(second);

            Assert.True(response.IsError);
            Assert.Contains("already holds a current membership", response.Message);
        }

        /// <summary>
        /// Requirement 28. Who holds a membership is not a correction: swapping the chief for
        /// a headman on a standing membership would be a different person serving, with the
        /// appointment history of the first still attached.
        /// </summary>
        [Fact]
        public async Task A_correction_cannot_change_who_holds_the_seat()
        {
            using var harness = await AHarnessAsync();
            harness.GivenTheCouncilPositions();

            var model = ALeaderMembership();
            model.ChiefId = ChiefId;

            Assert.False((await harness.CouncilMembers.CreateTraditionalCouncilMemberAsync(model)).IsError);

            var correction = ALeaderMembership();
            correction.Id = model.Id;
            correction.ChiefId = null;
            correction.HeadsmanId = HeadmanId;

            var response = await harness.CouncilMembers.UpdateTraditionalCouncilMemberAsync(correction);

            Assert.False(response.IsError, response.Message);

            var stored = harness.ReloadMember(model.Id);

            Assert.Equal(ChiefId, stored.ChiefId);
            Assert.Null(stored.HeadsmanId);

            // The displayed name has to be pinned with the leader link, not just alongside
            // it. The leader columns are not written on a correction at all, so a correction
            // naming a different leader would leave the chief holding the seat while the
            // membership showed the headman's name - the record would contradict itself.
            Assert.Contains("Morena", stored.Name);
            Assert.DoesNotContain("Lerato", stored.Name);
        }

        /// <summary>
        /// Requirement 28. The profile says how a leader holds their seat, because that is
        /// why the membership carries no particulars of its own.
        /// </summary>
        [Fact]
        public async Task The_profile_says_how_a_leader_holds_their_seat()
        {
            using var harness = await AHarnessAsync();
            harness.GivenTheCouncilPositions();

            var chiefs = ALeaderMembership();
            chiefs.ChiefId = ChiefId;
            Assert.False((await harness.CouncilMembers.CreateTraditionalCouncilMemberAsync(chiefs)).IsError);

            var headmans = ALeaderMembership(eTraditionalCouncilMemberPosition.Elder);
            headmans.HeadsmanId = HeadmanId;
            Assert.False((await harness.CouncilMembers.CreateTraditionalCouncilMemberAsync(headmans)).IsError);

            var leader = await harness.CouncilMembers.GetTraditionalCouncilMemberAsync(chiefs.Id);
            var headman = await harness.CouncilMembers.GetTraditionalCouncilMemberAsync(headmans.Id);

            Assert.Equal("Senior Traditional Leader", leader.LeaderRole);
            Assert.Equal("Headman", headman.LeaderRole);

            // The identification number on display comes from the leader's own record.
            Assert.Equal("6203015800084", leader.DisplayIdNumber);
        }

        /// <summary>A membership held by nobody this system knows is still refused.</summary>
        [Fact]
        public async Task A_membership_held_by_nobody_is_refused()
        {
            using var harness = await AHarnessAsync();
            harness.GivenTheCouncilPositions();

            var model = ALeaderMembership();

            var response = await harness.CouncilMembers.CreateTraditionalCouncilMemberAsync(model);

            Assert.True(response.IsError);
            Assert.Contains("Select the registered community member or traditional leader", response.Message);
        }

        #endregion

        #region What the pickers offer

        /// <summary>
        /// Requirements 7, 25 and 28. The pickers are built from the same query the refusals
        /// are, so a choice that is offered is a choice the save accepts.
        /// </summary>
        [Fact]
        public async Task The_pickers_offer_only_what_this_council_may_use()
        {
            using var harness = await AHarnessAsync();

            var choices = await harness.CouncilMembers.GetPlaceChoicesAsync(CouncilId);

            Assert.Equal(CouncilId, choices.TraditionalCouncilId);

            Assert.Contains(choices.Villages, v => v.Id == VillageId);
            Assert.DoesNotContain(choices.Villages, v => v.Id == OtherVillageId);

            Assert.Contains(choices.Sections, s => s.Id == SectionId && s.VillageId == VillageId);
            Assert.DoesNotContain(choices.Sections, s => s.Id == OtherSectionId);

            Assert.Contains(choices.Wards, w => w.Id == WardId);
            Assert.DoesNotContain(choices.Wards, w => w.Id == UndeclaredWardId);

            Assert.Contains(choices.Offices, o => o.Id == OfficeId);
            Assert.DoesNotContain(choices.Offices, o => o.Id == OtherOfficeId);

            Assert.Contains(choices.Leaders, l => l.Id == ChiefId && l.IsSeniorTraditionalLeader);
            Assert.Contains(choices.Leaders, l => l.Id == HeadmanId && !l.IsSeniorTraditionalLeader);
            Assert.DoesNotContain(choices.Leaders, l => l.Id == OtherChiefId);
            Assert.DoesNotContain(choices.Leaders, l => l.Id == OutsideHeadmanId);
        }

        /// <summary>
        /// Requirement 28. A leader already serving is left out, because the indexes would
        /// refuse a second membership and offering them would be offering a refusal.
        /// </summary>
        [Fact]
        public async Task A_leader_already_serving_is_not_offered_again()
        {
            using var harness = await AHarnessAsync();
            harness.GivenTheCouncilPositions();

            var model = ALeaderMembership();
            model.ChiefId = ChiefId;

            Assert.False((await harness.CouncilMembers.CreateTraditionalCouncilMemberAsync(model)).IsError);

            var choices = await harness.CouncilMembers.GetPlaceChoicesAsync(CouncilId);

            Assert.DoesNotContain(choices.Leaders, l => l.Id == ChiefId);
            Assert.Contains(choices.Leaders, l => l.Id == HeadmanId);

            // Editing that membership has to keep its own leader in the list, or the form
            // would appear to have lost him and a save would clear the association.
            var editing = await harness.CouncilMembers.GetPlaceChoicesAsync(CouncilId, model.Id);

            Assert.Contains(editing.Leaders, l => l.Id == ChiefId);
        }

        /// <summary>
        /// Requirement 28. A leader whose membership has ended is offered again: the council
        /// may reappoint him, and the filtered indexes only guard current memberships.
        /// </summary>
        [Fact]
        public async Task A_leader_whose_membership_ended_is_offered_again()
        {
            using var harness = await AHarnessAsync();
            harness.GivenTheCouncilPositions();

            var model = ALeaderMembership();
            model.ChiefId = ChiefId;

            Assert.False((await harness.CouncilMembers.CreateTraditionalCouncilMemberAsync(model)).IsError);

            Assert.False((await harness.CouncilMembers.SetMembershipStatusAsync(
                model.Id,
                eAppointmentStatus.Resigned,
                "Stepped down from the council.",
                new DateTime(2026, 6, 30))).IsError);

            var choices = await harness.CouncilMembers.GetPlaceChoicesAsync(CouncilId);

            Assert.Contains(choices.Leaders, l => l.Id == ChiefId);
        }

        /// <summary>
        /// A council with no senior traditional leader offers no leaders at all - there is
        /// nobody whose leadership the council's own record vouches for.
        /// </summary>
        [Fact]
        public async Task A_council_with_no_leader_offers_no_leaders()
        {
            using var harness = await AHarnessAsync();

            var choices = await harness.CouncilMembers.GetPlaceChoicesAsync(OtherCouncilId);

            Assert.Empty(choices.Leaders);
        }

        /// <summary>A council that does not exist yields empty lists, not an exception.</summary>
        [Fact]
        public async Task An_unknown_council_offers_nothing()
        {
            using var harness = await AHarnessAsync();

            var unknown = await harness.CouncilMembers.GetPlaceChoicesAsync(Guid.NewGuid());
            var empty = await harness.CouncilMembers.GetPlaceChoicesAsync(Guid.Empty);

            Assert.Empty(unknown.Villages);
            Assert.Empty(unknown.Leaders);
            Assert.Empty(empty.Villages);
        }

        /// <summary>
        /// Requirement 7. A municipal ward has no name of its own - it is a number inside a
        /// municipality - so the picker names the municipality with it.
        /// </summary>
        [Fact]
        public async Task A_ward_is_offered_with_its_municipality()
        {
            using var harness = await AHarnessAsync();

            var choices = await harness.CouncilMembers.GetPlaceChoicesAsync(CouncilId);
            var ward = choices.Wards.Single(w => w.Id == WardId);

            Assert.Contains("Ward 7", ward.DisplayText);
            Assert.Contains(",", ward.DisplayText);
        }

        #endregion

        #region Which residents may be appointed

        /// <summary>
        /// The residents offered for appointment are the council's own, first, and an outsider
        /// is never offered as though they were one of them.
        /// </summary>
        /// <remarks>
        /// This list was every resident in the tenant, unlabelled, until driving the register
        /// as a confined clerk showed another council's resident sitting in it by name.
        /// </remarks>
        [Fact]
        public async Task The_residents_offered_are_the_councils_own_first()
        {
            using var harness = await AHarnessAsync();

            // Two of our own, so the ordering is observable rather than incidental.
            var zacharia = GivenAResident(harness, "Zacharia", ThabosId, VillageId);
            var ours = GivenAResident(harness, "Palesa", PalesasId, VillageId);
            var theirs = GivenAResident(harness, "Dineo", DineosId, OtherVillageId);
            var farOff = GivenAResident(harness, "Khotso", KhotsosId, OtherVillageId);

            var choices = await harness.CouncilMembers.GetPlaceChoicesAsync(CouncilId);

            Assert.Equal(ours, choices.Residents.First().Id);
            Assert.Equal(zacharia, choices.Residents[1].Id);
            Assert.DoesNotContain("Batlokoa", choices.Residents.First().DisplayText);

            // The outsider is still offered to an unconfined administrator - Phase D - but
            // named with the council they live under rather than passed off as ours, separator
            // and all: a label that runs the two together is not a label.
            var outsider = choices.Residents.Single(r => r.Id == theirs);

            Assert.Equal("Mr Dineo Mokoena — Batlokoa Traditional Council", outsider.DisplayText);

            // The outsiders are sorted among themselves too, and all of them come after ours.
            Assert.Equal(
                new[] { ours, zacharia, theirs, farOff },
                choices.Residents.Select(r => r.Id).ToArray());
        }

        /// <summary>
        /// A clerk confined to one council is offered their own council's residents and
        /// nobody else's - not even labelled.
        /// </summary>
        [Fact]
        public async Task A_confined_clerk_is_offered_no_other_councils_residents()
        {
            using var harness = await AHarnessAsync();

            var ours = GivenAResident(harness, "Palesa", PalesasId, VillageId);
            GivenAResident(harness, "Dineo", DineosId, OtherVillageId);

            harness.ConfineTo(CouncilId);

            var choices = await harness.CouncilMembers.GetPlaceChoicesAsync(CouncilId);

            Assert.Equal(ours, Assert.Single(choices.Residents).Id);
        }

        /// <summary>
        /// A resident of a village the council has marked inactive is still the council's own
        /// resident, not an outsider.
        /// </summary>
        /// <remarks>
        /// Whether a village may still be chosen as the area a member answers for is a
        /// different question from whose resident somebody is. The first cut of this list drew
        /// its "own" residents from the picker's village list, which is filtered on IsActive,
        /// so two of a council's own residents came back offered to that council labelled as
        /// belonging to it — found by driving the register, not by a test.
        /// </remarks>
        [Fact]
        public async Task A_resident_of_an_inactive_village_is_still_the_councils_own()
        {
            using var harness = await AHarnessAsync();

            var resident = GivenAResident(harness, "Palesa", PalesasId, VillageId);

            harness.GivenTheVillageIsInactive(VillageId);

            var choices = await harness.CouncilMembers.GetPlaceChoicesAsync(CouncilId);

            // Not offered as a village to answer for any more...
            Assert.DoesNotContain(choices.Villages, v => v.Id == VillageId);

            // ...but the person living in it is still ours, and unlabelled.
            var offered = choices.Residents.Single(r => r.Id == resident);

            Assert.DoesNotContain("—", offered.DisplayText);
        }

        /// <summary>
        /// And the picker is a convenience, not the rule: a confined clerk who posts another
        /// council's resident directly is still refused.
        /// </summary>
        /// <remarks>
        /// The refusal used to name the person and the council they live under. Phase H's
        /// second pass put the council query filter on <c>CommunityMember</c>, so the row is
        /// not visible to this clerk at all and the answer is that there is no such resident.
        /// That is the better answer: naming them would confirm that somebody with that
        /// identifier exists and say where they live, which is the disclosure being prevented.
        /// </remarks>
        [Fact]
        public async Task A_confined_clerk_cannot_appoint_another_councils_resident()
        {
            using var harness = await AHarnessAsync();
            harness.GivenTheCouncilPositions();

            var theirs = GivenAResident(harness, "Dineo", DineosId, OtherVillageId);

            harness.ConfineTo(CouncilId);

            var model = ALeaderMembership();
            model.CommunityMemberId = theirs;
            model.VillageId = VillageId;

            var response = await harness.CouncilMembers.CreateTraditionalCouncilMemberAsync(model);

            Assert.True(response.IsError);
            Assert.Contains("not found", response.Message);

            // Nothing was written: the membership does not exist, under either council.
            Assert.Empty(harness.Context.CouncilMembers.IgnoreQueryFilters()
                .Where(m => m.CommunityMemberId == theirs));
        }

        /// <summary>
        /// The reason the refusal above is a refusal: a confined clerk cannot read another
        /// council's resident by any route, not merely fail to appoint them.
        /// </summary>
        /// <remarks>
        /// Phase H's second pass. Nothing in <c>CommunityMembersService</c> mentioned a council
        /// at all, so the residents' register showed every resident the installation held -
        /// requirements 73 and 75. This asserts the register itself, not the appointment path
        /// that was patched for its own reasons.
        /// </remarks>
        [Fact]
        public async Task A_confined_clerk_sees_only_their_own_councils_residents()
        {
            using var harness = await AHarnessAsync();

            var ours = GivenAResident(harness, "Palesa", PalesasId, VillageId);
            var theirs = GivenAResident(harness, "Dineo", DineosId, OtherVillageId);

            harness.ConfineTo(CouncilId);

            var visible = harness.Context.Members.Select(c => c.Id).ToList();

            Assert.Contains(ours, visible);
            Assert.DoesNotContain(theirs, visible);

            // And the one they cannot see is there to be seen, so this is scoping rather than
            // an empty fixture.
            Assert.Equal(
                2,
                harness.Context.Members.IgnoreQueryFilters()
                    .Count(c => c.Id == ours || c.Id == theirs));
        }

        /// <summary>
        /// The derived council is the village's, and it follows the resident when they move.
        /// </summary>
        /// <remarks>
        /// The column is a denormalisation stamped by <c>StampCouncilFromVillage</c>, never set
        /// by a caller. A resident who moves to a village under another council stops being
        /// this council's resident, and if the stamp did not follow the move they would stay
        /// visible here for ever - which is the failure mode a denormalised column invites and
        /// the reason it is stamped centrally rather than on registration.
        /// </remarks>
        [Fact]
        public async Task A_resident_who_moves_takes_their_council_with_them()
        {
            using var harness = await AHarnessAsync();

            var resident = GivenAResident(harness, "Palesa", PalesasId, VillageId);

            Assert.Equal(
                CouncilId,
                harness.Context.Members.IgnoreQueryFilters().AsNoTracking()
                    .Single(c => c.Id == resident).TraditionalCouncilId);

            var moved = harness.Context.Members.IgnoreQueryFilters()
                .Single(c => c.Id == resident);

            moved.VillageId = OtherVillageId;

            await harness.Context.SaveChangesAsync();
            harness.Context.ChangeTracker.Clear();

            Assert.Equal(
                OtherCouncilId,
                harness.Context.Members.IgnoreQueryFilters().AsNoTracking()
                    .Single(c => c.Id == resident).TraditionalCouncilId);
        }

        #endregion

        #region The residence contrast

        /// <summary>
        /// Requirement 7. The village a member answers for on the council is not a copy of
        /// where they live, and the profile shows both so the difference is visible.
        /// </summary>
        [Fact]
        public async Task The_village_a_member_answers_for_is_not_where_they_live()
        {
            using var harness = await AHarnessAsync();
            harness.GivenTheCouncilPositions();

            // The resident lives in the other council's village; the council has appointed
            // them for a village of its own. Both facts are true at once.
            var resident = harness.GivenACommunityMember(
                Guid.Parse("99999999-9999-9999-9999-9999999999d1"),
                "Palesa",
                "Mokoena",
                PalesasId,
                OtherVillageId);

            var model = ALeaderMembership();
            model.CommunityMemberId = resident;
            model.VillageId = VillageId;

            Assert.False((await harness.CouncilMembers.CreateTraditionalCouncilMemberAsync(model)).IsError);

            var view = await harness.CouncilMembers.GetTraditionalCouncilMemberAsync(model.Id);

            Assert.Equal("Tholang", view.VillageName);
            Assert.Equal("Ntsoana", view.ResidentialVillageName);
            Assert.NotEqual(view.VillageName, view.ResidentialVillageName);
        }

        #endregion

        #region Builders

        private static async Task<ServiceHarness> AHarnessAsync(string signedInUser = "clerk@council.test")
        {
            var harness = new ServiceHarness(signedInUser);

            harness.GivenAMunicipality();
            harness.GivenAChief(ChiefId, "Morena");
            harness.GivenAChief(OtherChiefId, "Mohlomi");
            harness.GivenACouncil(CouncilId, "Bakoena Traditional Council", ChiefId);
            harness.GivenACouncil(OtherCouncilId, "Batlokoa Traditional Council");

            harness.GivenAHeadman(HeadmanId, "Lerato", ChiefId);
            harness.GivenAHeadman(OutsideHeadmanId, "Mpho", OtherChiefId);

            harness.GivenAVillage(VillageId, "Tholang", CouncilId);
            harness.GivenAVillage(OtherVillageId, "Ntsoana", OtherCouncilId);
            harness.GivenASection(SectionId, VillageId, "Lenting");
            harness.GivenASection(OtherSectionId, OtherVillageId, "Mafika");

            harness.GivenAWard(WardId, 7, ServiceHarness.MunicipalityId);
            harness.GivenAWard(UndeclaredWardId, 12, ServiceHarness.MunicipalityId);

            harness.GivenAnOffice(OfficeId, CouncilId, "Main Office");
            harness.GivenAnOffice(OtherOfficeId, OtherCouncilId, "Satellite Office");

            // Requirement 7's ward comes from the wards the council has declared, not from
            // every ward in the municipality, so one of the two is declared and one is not.
            Assert.False((await harness.CouncilWards.DeclareAsync(CouncilId, WardId)).IsError);

            // The chief needs an identification number for the profile to have one to show
            // without the membership carrying a copy.
            var chief = harness.Context.Chief.First(c => c.Id == ChiefId);
            chief.IDNumber = "6203015800084";
            harness.Context.SaveChanges();
            harness.Context.ChangeTracker.Clear();

            return harness;
        }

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

        /// <summary>
        /// A membership with no particulars of its own, for a member this system already
        /// knows - a traditional leader or a registered resident.
        /// </summary>
        /// <summary>Adds a registered resident living in one village.</summary>
        /// <param name="harness">The harness under test.</param>
        /// <param name="firstName">The resident's given name.</param>
        /// <param name="idNumber">Their identification number.</param>
        /// <param name="villageId">The village they live in, which is what fixes their council.</param>
        /// <returns>The resident's identifier.</returns>
        private static Guid GivenAResident(
            ServiceHarness harness, string firstName, string idNumber, Guid villageId)
            => harness.GivenACommunityMember(
                Guid.NewGuid(), firstName, "Mokoena", idNumber, villageId);

        private static TraditionalCouncilMemberViewModel ALeaderMembership(
            eTraditionalCouncilMemberPosition position = eTraditionalCouncilMemberPosition.Chairperson)
            => new()
            {
                TraditionalCouncilId = CouncilId,
                Position = position,
                AppointmentDate = new DateTime(2024, 1, 15),
                TermStart = new DateTime(2024, 2, 1),
                TermEnd = new DateTime(2029, 1, 31),
            };

        private static async Task<Guid> AMemberAsync(ServiceHarness harness)
        {
            var model = AMembership();

            var response = await harness.CouncilMembers.CreateTraditionalCouncilMemberAsync(model);

            Assert.False(response.IsError, response.Message);

            return model.Id;
        }

        #endregion
    }
}
