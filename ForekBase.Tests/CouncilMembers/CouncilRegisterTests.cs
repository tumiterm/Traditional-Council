// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Purpose:         Finding a member, narrowing the register, and describing the council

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
    /// Covers Module 03 Phase E: requirements 62, 63, 66 and 70.
    /// </summary>
    /// <remarks>
    /// What the module could not do before this. 62 was closed early as a by-product of the
    /// register, but it could not find a member by a traditional leader's identification
    /// number, because that link did not exist until Phase D. 63 asked for five filters and
    /// had three: appointment type and village could not be filtered on because the columns
    /// were only added in Phases C and D. 66 gave composition counts but nothing on
    /// representation - there was no village on a membership to represent - and nothing on
    /// demographics. 70's profile showed the appointment and the history but not the
    /// positions and duties Phase C built, and told a reader that a registered resident's
    /// address was "held on the community member's record" instead of showing it.
    /// </remarks>
    public class CouncilRegisterTests
    {
        private const string ThabosId = "7505065800089";
        private const string PalesasId = "8001015009087";
        private const string NtsikisId = "8502105800087";
        private const string ChiefsId = "6203015800084";

        private static readonly Guid CouncilId = Guid.Parse("33333333-3333-3333-3333-3333333333e1");
        private static readonly Guid OtherCouncilId = Guid.Parse("33333333-3333-3333-3333-3333333333e2");
        private static readonly Guid ChiefId = Guid.Parse("44444444-4444-4444-4444-4444444444e1");
        private static readonly Guid VillageId = Guid.Parse("55555555-5555-5555-5555-5555555555e1");
        private static readonly Guid SecondVillageId = Guid.Parse("55555555-5555-5555-5555-5555555555e2");
        private static readonly Guid ThirdVillageId = Guid.Parse("55555555-5555-5555-5555-5555555555e3");

        #region Finding a member

        /// <summary>
        /// Requirement 62. A traditional leader's identification number is held on their
        /// leadership record and deliberately not copied onto the membership, so a search
        /// that only looked at the membership's own columns could not find them at all.
        /// </summary>
        [Fact]
        public async Task A_member_is_found_by_their_leaders_identification_number()
        {
            using var harness = AHarness();
            harness.GivenTheCouncilPositions();

            var model = ALeaderMembership();
            model.ChiefId = ChiefId;

            Assert.False((await harness.CouncilMembers.CreateTraditionalCouncilMemberAsync(model)).IsError);

            var found = (await harness.CouncilMembers.GetMembersAsync(search: ChiefsId)).ToList();

            Assert.Single(found);
            Assert.Equal(model.Id, found[0].Id);
        }

        /// <summary>
        /// Requirement 62. The three other keys still work: the name, the membership's own
        /// identification number and the reference.
        /// </summary>
        [Fact]
        public async Task A_member_is_found_by_name_reference_and_own_id_number()
        {
            using var harness = AHarness();
            harness.GivenTheCouncilPositions();

            var member = await AMemberAsync(harness);
            var stored = harness.ReloadMember(member);

            Assert.Single(await harness.CouncilMembers.GetMembersAsync(search: "Letsie"));
            Assert.Single(await harness.CouncilMembers.GetMembersAsync(search: ThabosId));
            Assert.Single(await harness.CouncilMembers.GetMembersAsync(
                search: stored.MembershipReference));
        }

        #endregion

        #region Narrowing the register

        /// <summary>
        /// Requirement 63. The appointment route, which Phase C recorded and nothing could
        /// then filter on.
        /// </summary>
        [Fact]
        public async Task The_register_is_filtered_by_appointment_type()
        {
            using var harness = AHarness();
            harness.GivenTheCouncilPositions();

            await AMemberAsync(harness, appointmentType: eCouncilAppointmentType.Elected);
            await AMemberAsync(
                harness,
                idNumber: PalesasId,
                firstName: "Palesa",
                position: eTraditionalCouncilMemberPosition.Treasurer,
                appointmentType: eCouncilAppointmentType.ExOfficio);

            var elected = await harness.CouncilMembers.GetMembersAsync(
                CouncilId, appointmentType: eCouncilAppointmentType.Elected);
            var exOfficio = await harness.CouncilMembers.GetMembersAsync(
                CouncilId, appointmentType: eCouncilAppointmentType.ExOfficio);
            var designated = await harness.CouncilMembers.GetMembersAsync(
                CouncilId, appointmentType: eCouncilAppointmentType.Designated);

            Assert.Single(elected);
            Assert.Single(exOfficio);
            Assert.Empty(designated);
            Assert.Equal(2, (await harness.CouncilMembers.GetMembersAsync(CouncilId)).Count());
        }

        /// <summary>
        /// Requirement 63. The village, which Phase D recorded. This is the filter the
        /// representation panel's badges link to.
        /// </summary>
        [Fact]
        public async Task The_register_is_filtered_by_village()
        {
            using var harness = AHarness();
            harness.GivenTheCouncilPositions();

            await AMemberAsync(harness, villageId: VillageId);
            await AMemberAsync(
                harness,
                idNumber: PalesasId,
                firstName: "Palesa",
                position: eTraditionalCouncilMemberPosition.Treasurer,
                villageId: SecondVillageId);
            await AMemberAsync(
                harness,
                idNumber: NtsikisId,
                firstName: "Ntsiki",
                position: eTraditionalCouncilMemberPosition.Secretary);

            Assert.Single(await harness.CouncilMembers.GetMembersAsync(CouncilId, villageId: VillageId));
            Assert.Single(await harness.CouncilMembers.GetMembersAsync(CouncilId, villageId: SecondVillageId));
            Assert.Empty(await harness.CouncilMembers.GetMembersAsync(CouncilId, villageId: ThirdVillageId));

            // An empty identifier is an unselected dropdown, not a village, so it must not
            // narrow the register to the members with no village.
            Assert.Equal(3, (await harness.CouncilMembers.GetMembersAsync(
                CouncilId, villageId: Guid.Empty)).Count());
        }

        /// <summary>
        /// Requirement 63. The term, asked of the dates rather than of a column, because a
        /// term is not a state the record holds.
        /// </summary>
        [Fact]
        public async Task The_register_is_filtered_by_the_state_of_the_term()
        {
            using var harness = AHarness();
            harness.GivenTheCouncilPositions();

            // Running: ends in the future. Expired: ended in the past, and the member is
            // still Active, which is requirement 51's whole point. Open-ended: a start and
            // no end. Not recorded: neither.
            await AMemberAsync(harness, termStart: new DateTime(2024, 2, 1), termEnd: new DateTime(2029, 1, 31));
            await AMemberAsync(
                harness,
                idNumber: PalesasId,
                firstName: "Palesa",
                position: eTraditionalCouncilMemberPosition.Treasurer,
                termStart: new DateTime(2019, 2, 1),
                termEnd: new DateTime(2024, 1, 31));
            await AMemberAsync(
                harness,
                idNumber: NtsikisId,
                firstName: "Ntsiki",
                position: eTraditionalCouncilMemberPosition.Secretary,
                termStart: new DateTime(2024, 2, 1),
                termEnd: null);
            await AMemberAsync(
                harness,
                idNumber: "9001015800088",
                firstName: "Sipho",
                position: eTraditionalCouncilMemberPosition.DeputySecretary,
                termStart: null,
                termEnd: null);

            var running = await harness.CouncilMembers.GetMembersAsync(
                CouncilId, termFilter: eCouncilTermFilter.Running);
            var expired = await harness.CouncilMembers.GetMembersAsync(
                CouncilId, termFilter: eCouncilTermFilter.Expired);
            var openEnded = await harness.CouncilMembers.GetMembersAsync(
                CouncilId, termFilter: eCouncilTermFilter.OpenEnded);
            var notRecorded = await harness.CouncilMembers.GetMembersAsync(
                CouncilId, termFilter: eCouncilTermFilter.NotRecorded);

            // Counting is not enough: with four members and one in each state, a filter that
            // returns the wrong single member counts the same as one that returns the right
            // one. Each is identified by the dates that put it in its bucket.
            Assert.Equal(new DateTime(2029, 1, 31), Assert.Single(running).TermEnd);

            var theExpired = Assert.Single(expired);

            Assert.Equal(new DateTime(2024, 1, 31), theExpired.TermEnd);
            Assert.True(theExpired.HasExpiredTerm);
            Assert.Equal(eAppointmentStatus.Active, theExpired.MembershipStatus);

            var theOpenEnded = Assert.Single(openEnded);

            Assert.Null(theOpenEnded.TermEnd);
            Assert.NotNull(theOpenEnded.TermStart);

            var theUnrecorded = Assert.Single(notRecorded);

            Assert.Null(theUnrecorded.TermStart);
            Assert.Null(theUnrecorded.TermEnd);

            // Any is the default and must not narrow anything.
            Assert.Equal(4, (await harness.CouncilMembers.GetMembersAsync(CouncilId)).Count());
            Assert.Equal(4, (await harness.CouncilMembers.GetMembersAsync(
                CouncilId, termFilter: eCouncilTermFilter.Any)).Count());
        }

        /// <summary>
        /// Requirement 63. The filters narrow together rather than one winning, which is the
        /// thing a filter bar is actually used for.
        /// </summary>
        [Fact]
        public async Task The_filters_narrow_together()
        {
            using var harness = AHarness();
            harness.GivenTheCouncilPositions();

            await AMemberAsync(
                harness,
                villageId: VillageId,
                appointmentType: eCouncilAppointmentType.Elected);
            await AMemberAsync(
                harness,
                idNumber: PalesasId,
                firstName: "Palesa",
                position: eTraditionalCouncilMemberPosition.Treasurer,
                villageId: VillageId,
                appointmentType: eCouncilAppointmentType.Appointed);

            var both = await harness.CouncilMembers.GetMembersAsync(
                CouncilId,
                villageId: VillageId,
                appointmentType: eCouncilAppointmentType.Elected);

            Assert.Single(both);

            var contradictory = await harness.CouncilMembers.GetMembersAsync(
                CouncilId,
                villageId: SecondVillageId,
                appointmentType: eCouncilAppointmentType.Elected);

            Assert.Empty(contradictory);
        }

        #endregion

        #region Describing the council

        /// <summary>
        /// Requirement 66. Representation by village, which had nothing to stand on until a
        /// membership could name one.
        /// </summary>
        [Fact]
        public async Task The_composition_says_which_villages_have_nobody_answering_for_them()
        {
            using var harness = AHarness();
            harness.GivenTheCouncilPositions();

            await AMemberAsync(harness, villageId: VillageId);
            await AMemberAsync(
                harness,
                idNumber: PalesasId,
                firstName: "Palesa",
                position: eTraditionalCouncilMemberPosition.Treasurer,
                villageId: VillageId);
            await AMemberAsync(
                harness,
                idNumber: NtsikisId,
                firstName: "Ntsiki",
                position: eTraditionalCouncilMemberPosition.Secretary,
                villageId: SecondVillageId);
            await AMemberAsync(
                harness,
                idNumber: "9001015800088",
                firstName: "Sipho",
                position: eTraditionalCouncilMemberPosition.DeputySecretary);

            var composition = await harness.CouncilMembers.GetCompositionAsync(CouncilId);

            // All three villages of the council appear, not only the represented two.
            Assert.Equal(3, composition.ByVillage.Count);

            Assert.Equal(2, composition.ByVillage.Single(v => v.VillageId == VillageId).Members);
            Assert.Equal(1, composition.ByVillage.Single(v => v.VillageId == SecondVillageId).Members);

            var third = composition.ByVillage.Single(v => v.VillageId == ThirdVillageId);

            Assert.Equal(0, third.Members);
            Assert.True(third.IsUnrepresented);

            // The unrepresented village sorts first, because that is the finding.
            Assert.Equal(ThirdVillageId, composition.ByVillage[0].VillageId);

            // A member with no village is counted apart rather than silently attributed.
            Assert.Equal(1, composition.WithoutVillage);
        }

        /// <summary>
        /// Requirement 66. A village of another council is not this council's to represent.
        /// </summary>
        [Fact]
        public async Task Representation_covers_only_the_councils_own_villages()
        {
            using var harness = AHarness();

            var composition = await harness.CouncilMembers.GetCompositionAsync(CouncilId);

            Assert.All(
                composition.ByVillage,
                v => Assert.Contains(
                    v.VillageId,
                    new[] { VillageId, SecondVillageId, ThirdVillageId }));
        }

        /// <summary>
        /// Requirements 10 and 66. Every appointment route is counted, including the ones
        /// nobody holds: "no member sits here ex officio" describes the council too.
        /// </summary>
        [Fact]
        public async Task The_composition_counts_how_members_hold_their_seats()
        {
            using var harness = AHarness();
            harness.GivenTheCouncilPositions();

            await AMemberAsync(harness, appointmentType: eCouncilAppointmentType.Elected);
            await AMemberAsync(
                harness,
                idNumber: PalesasId,
                firstName: "Palesa",
                position: eTraditionalCouncilMemberPosition.Treasurer,
                appointmentType: eCouncilAppointmentType.Elected);

            var composition = await harness.CouncilMembers.GetCompositionAsync(CouncilId);

            Assert.Equal(
                Enum.GetValues<eCouncilAppointmentType>().Length,
                composition.ByAppointmentType.Count);

            Assert.Equal(
                2,
                composition.ByAppointmentType
                    .Single(t => t.AppointmentType == eCouncilAppointmentType.Elected).Count);
            Assert.Equal(
                0,
                composition.ByAppointmentType
                    .Single(t => t.AppointmentType == eCouncilAppointmentType.ExOfficio).Count);
        }

        /// <summary>Requirement 28 counted, which requirement 67 will want.</summary>
        [Fact]
        public async Task The_composition_counts_traditional_leaders_serving()
        {
            using var harness = AHarness();
            harness.GivenTheCouncilPositions();

            Assert.Equal(0, (await harness.CouncilMembers.GetCompositionAsync(CouncilId)).TraditionalLeaders);

            var model = ALeaderMembership();
            model.ChiefId = ChiefId;

            Assert.False((await harness.CouncilMembers.CreateTraditionalCouncilMemberAsync(model)).IsError);

            Assert.Equal(1, (await harness.CouncilMembers.GetCompositionAsync(CouncilId)).TraditionalLeaders);
        }

        #endregion

        #region Demographics

        /// <summary>
        /// Requirement 66. Demographics come from the records that hold them - a resident's,
        /// and a chief's for gender - and the counts say what they are counted out of.
        /// </summary>
        [Fact]
        public async Task The_demographics_come_from_the_records_that_hold_them()
        {
            using var harness = AHarness();
            harness.GivenTheCouncilPositions();

            var woman = harness.GivenACommunityMember(
                Guid.Parse("99999999-9999-9999-9999-9999999999e1"),
                "Palesa",
                "Mokoena",
                PalesasId,
                VillageId,
                gender: eGender.Female,
                isDisabled: true,
                dateOfBirth: new DateTime(1995, 6, 1),
                yearOfDwellership: 2016);

            var man = harness.GivenACommunityMember(
                Guid.Parse("99999999-9999-9999-9999-9999999999e2"),
                "Ntsiki",
                "Dube",
                NtsikisId,
                SecondVillageId,
                gender: eGender.Male,
                dateOfBirth: new DateTime(1970, 3, 1),
                yearOfDwellership: 2006);

            await AResidentMemberAsync(harness, woman);
            await AResidentMemberAsync(harness, man, eTraditionalCouncilMemberPosition.Treasurer);

            // A member this system knows nowhere else contributes nothing but a count of
            // what is missing.
            await AMemberAsync(
                harness,
                idNumber: ThabosId,
                position: eTraditionalCouncilMemberPosition.Secretary);

            var d = (await harness.CouncilMembers.GetCompositionAsync(CouncilId)).Demographics;

            Assert.Equal(2, d.Known);
            Assert.Equal(1, d.NotRecorded);
            Assert.Equal(1, d.Women);
            Assert.Equal(1, d.Men);

            Assert.Equal(2, d.OnResidentsRegister);
            Assert.Equal(1, d.LivingWithDisability);

            Assert.Equal(2, d.AgeKnown);
            Assert.Equal(2, d.ByAgeBand.Sum(b => b.Count));

            // Years in the area, not the year they arrived: the column holds a calendar year
            // and describing it as a length of time means subtracting it from this one. With
            // two members the median is the average of the two, so a figure of 2016 or 2006
            // here would mean the year was being reported as a duration.
            var longer = DateTime.UtcNow.Year - 2006;
            var shorter = DateTime.UtcNow.Year - 2016;

            Assert.Equal((longer + shorter) / 2, d.MedianYearsOfDwellership);
            Assert.True(d.MedianYearsOfDwellership < 100);
        }

        /// <summary>
        /// Requirement 66. A chief's record holds a gender, so a council whose only member is
        /// its traditional leader is not simply blank.
        /// </summary>
        [Fact]
        public async Task A_chiefs_gender_is_counted()
        {
            using var harness = AHarness();
            harness.GivenTheCouncilPositions();

            var model = ALeaderMembership();
            model.ChiefId = ChiefId;

            Assert.False((await harness.CouncilMembers.CreateTraditionalCouncilMemberAsync(model)).IsError);

            var d = (await harness.CouncilMembers.GetCompositionAsync(CouncilId)).Demographics;

            Assert.Equal(1, d.Known);
            Assert.Equal(0, d.NotRecorded);
            Assert.Equal(1, d.Women);

            // The rest is a resident's record only, so it stays empty rather than guessing.
            Assert.Equal(0, d.OnResidentsRegister);
            Assert.Equal(0, d.AgeKnown);
            Assert.Null(d.MedianYearsOfDwellership);
        }

        /// <summary>
        /// Requirement 66. A council whose members are all unknown to the rest of the system
        /// reports that, rather than reporting zeros that read as findings.
        /// </summary>
        [Fact]
        public async Task Demographics_nobody_has_recorded_are_reported_as_unknown()
        {
            using var harness = AHarness();
            harness.GivenTheCouncilPositions();

            await AMemberAsync(harness);

            var d = (await harness.CouncilMembers.GetCompositionAsync(CouncilId)).Demographics;

            Assert.Equal(0, d.Known);
            Assert.Equal(1, d.NotRecorded);
            Assert.Empty(d.ByAgeBand);
            Assert.Empty(d.ByRace);
            Assert.Null(d.MedianYearsOfDwellership);
        }

        /// <summary>
        /// Requirement 66. A member who has left is not part of the council's composition,
        /// and so is not part of its demographics either.
        /// </summary>
        [Fact]
        public async Task A_departed_member_is_not_counted_in_the_demographics()
        {
            using var harness = AHarness();
            harness.GivenTheCouncilPositions();

            var resident = harness.GivenACommunityMember(
                Guid.Parse("99999999-9999-9999-9999-9999999999e3"),
                "Palesa",
                "Mokoena",
                PalesasId,
                VillageId,
                gender: eGender.Female);

            var member = await AResidentMemberAsync(harness, resident);

            Assert.Equal(1, (await harness.CouncilMembers.GetCompositionAsync(CouncilId)).Demographics.Women);

            Assert.False((await harness.CouncilMembers.SetMembershipStatusAsync(
                member,
                eAppointmentStatus.Resigned,
                "Stepped down.",
                new DateTime(2026, 6, 30))).IsError);

            var composition = await harness.CouncilMembers.GetCompositionAsync(CouncilId);

            Assert.Equal(0, composition.Demographics.Women);
            Assert.Equal(0, composition.Demographics.Known);
            Assert.Equal(0, composition.WithoutVillage);
            Assert.Equal(0, composition.ByVillage.Single(v => v.VillageId == VillageId).Members);
        }

        #endregion

        #region The consolidated profile

        /// <summary>
        /// Requirement 70. A registered resident's contact details and address were never
        /// loaded, so the profile showed blanks where the resident record had the answer.
        /// </summary>
        [Fact]
        public async Task A_residents_contact_details_and_address_reach_the_profile()
        {
            using var harness = AHarness();
            harness.GivenTheCouncilPositions();

            var resident = harness.GivenACommunityMember(
                Guid.Parse("99999999-9999-9999-9999-9999999999e4"),
                "Palesa",
                "Mokoena",
                PalesasId,
                VillageId);

            var member = await AResidentMemberAsync(harness, resident);

            var view = await harness.CouncilMembers.GetTraditionalCouncilMemberAsync(member);

            Assert.Equal("0820000000", view.ContactNumber);
            Assert.Equal("palesa@residents.test", view.Email);
            Assert.Equal("1 Main Road", view.StreetLine);
            Assert.Equal("Phuthaditjhaba", view.City);
            Assert.Equal(eProvince.FreeState, view.Province);
            Assert.Equal(9866, view.PostalCode);
            Assert.True(view.IsRegisteredResident);
        }

        /// <summary>
        /// Requirement 70. A member with their own particulars still shows their own, so the
        /// resident fallback has not displaced them.
        /// </summary>
        [Fact]
        public async Task A_members_own_contact_details_are_still_shown()
        {
            using var harness = AHarness();
            harness.GivenTheCouncilPositions();

            var model = AMembership();
            model.ContactNumber = "0831112222";
            model.Email = "thabo@council.test";
            model.StreetLine = "7 Church Street";
            model.City = "Bethlehem";
            model.Province = eProvince.FreeState;
            model.PostalCode = 9700;

            Assert.False((await harness.CouncilMembers.CreateTraditionalCouncilMemberAsync(model)).IsError);

            var view = await harness.CouncilMembers.GetTraditionalCouncilMemberAsync(model.Id);

            Assert.Equal("0831112222", view.ContactNumber);
            Assert.Equal("7 Church Street", view.StreetLine);
            Assert.False(view.IsRegisteredResident);
        }

        #endregion

        #region Builders

        private static ServiceHarness AHarness(string signedInUser = "clerk@council.test")
        {
            var harness = new ServiceHarness(signedInUser);

            harness.GivenAMunicipality();
            harness.GivenAChief(ChiefId, "Morena");
            harness.GivenACouncil(CouncilId, "Bakoena Traditional Council", ChiefId);
            harness.GivenACouncil(OtherCouncilId, "Batlokoa Traditional Council");

            harness.GivenAVillage(VillageId, "Tholang", CouncilId);
            harness.GivenAVillage(SecondVillageId, "Mabolela", CouncilId);
            harness.GivenAVillage(ThirdVillageId, "Qholaqhoe", CouncilId);
            harness.GivenAVillage(Guid.Parse("55555555-5555-5555-5555-5555555555e9"), "Elsewhere", OtherCouncilId);

            // The chief needs an identification number and a gender for requirements 62 and
            // 66 to have anything of his to find or count.
            var chief = harness.Context.Chief.First(c => c.Id == ChiefId);
            chief.IDNumber = ChiefsId;
            chief.Gender = eGender.Female;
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

        private static async Task<Guid> AMemberAsync(
            ServiceHarness harness,
            string idNumber = ThabosId,
            string firstName = "Thabo",
            eTraditionalCouncilMemberPosition position = eTraditionalCouncilMemberPosition.Chairperson,
            Guid? villageId = null,
            eCouncilAppointmentType appointmentType = eCouncilAppointmentType.Appointed,
            DateTime? termStart = null,
            DateTime? termEnd = null)
        {
            var model = AMembership(position);
            model.IDNumber = idNumber;
            model.FullName = firstName;
            model.VillageId = villageId;
            model.AppointmentType = appointmentType;

            // Taken as given, with no fallback: a test that asks for no term start has to
            // get no term start, or the "no term recorded" filter has nothing to find.
            model.TermStart = termStart;
            model.TermEnd = termEnd;

            var response = await harness.CouncilMembers.CreateTraditionalCouncilMemberAsync(model);

            Assert.False(response.IsError, response.Message);

            return model.Id;
        }

        private static async Task<Guid> AResidentMemberAsync(
            ServiceHarness harness,
            Guid communityMemberId,
            eTraditionalCouncilMemberPosition position = eTraditionalCouncilMemberPosition.Chairperson)
        {
            var model = ALeaderMembership(position);
            model.CommunityMemberId = communityMemberId;
            model.VillageId = VillageId;

            var response = await harness.CouncilMembers.CreateTraditionalCouncilMemberAsync(model);

            Assert.False(response.IsError, response.Message);

            return model.Id;
        }

        #endregion
    }
}
