// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Purpose:         The young men a council sends to initiation, and what came of it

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

namespace ForekBase.Tests.CulturalLife
{
    /// <summary>
    /// Covers the circumcision initiate register: who may be admitted, where he is placed, and
    /// what came of it.
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>Where this entity was before.</b> <c>CircumcisionInitiate</c> had no council, so a
    /// death at an initiation school was readable - and editable - by every council in the
    /// tenant. The age rule refused everybody under 18 outright, which turned away the 16- and
    /// 17-year-olds the Customary Initiation Act admits with written parental consent and made
    /// <c>IsParentalConsentGranted</c> a column nothing could ever read. The age itself was
    /// taken from the identity number with <c>isSouthAfrican: true</c> hard-coded, so a number
    /// of the wrong length threw <see cref="ArgumentException"/> into the catch and was
    /// reported as an unexpected error, and a recorded date of birth was ignored. Nothing
    /// checked the school at all: an initiate could be placed at a school that does not exist,
    /// one that had been withdrawn, or one that had been rejected or suspended. The duplicate
    /// check looked at the resident without regard for <c>IsActive</c>, so a withdrawn record
    /// barred a man for ever. <c>Status</c> and <c>FatalityDetail</c> came off the registration
    /// form, so a fatality could be recorded against a man on the day he was registered, and
    /// with nothing said about it. The update's guard named the loaded entity but tested the
    /// view model, so a missing initiate walked past it and dereferenced on the next line. The
    /// delete called the repository soft-delete path whose assignment is commented out.
    /// </para>
    /// <para>
    /// <b>The rule these tests hold to.</b> An initiate's council follows the resident, not the
    /// school: a man may be initiated across a boundary, and if he does not come home it is his
    /// own council that has to answer for it.
    /// </para>
    /// </remarks>
    public class CircumcisionInitiateTests
    {
        private static readonly Guid CouncilId = Guid.Parse("33333333-3333-3333-3333-333333333333");
        private static readonly Guid OtherCouncilId = Guid.Parse("44444444-4444-4444-4444-444444444444");
        private static readonly Guid VillageId = Guid.Parse("55555555-5555-5555-5555-5555555555f1");
        private static readonly Guid OtherVillageId = Guid.Parse("55555555-5555-5555-5555-5555555555f2");

        #region The council an initiate belongs to

        /// <summary>
        /// An initiate takes the council of the resident he is, not of the school he is placed
        /// at.
        /// </summary>
        /// <remarks>
        /// This is the one entity in the slice whose council is derived from a resident rather
        /// than a village, and it is deliberate. A young man may be initiated at a school
        /// across a council boundary; a fatality has to reach the council he comes from.
        /// </remarks>
        [Fact]
        public async Task An_initiates_council_follows_the_resident_and_not_the_school()
        {
            using var harness = AHarness();

            var school = await InitiationSchoolTests.AnApprovedSchoolAsync(harness);
            var resident = AResident(harness, OtherVillageId);

            var initiate = AnInitiate(resident, school.Id);

            Assert.False((await harness.Initiates.AddCircumcisionInitiateAsync(initiate)).IsError);

            var stored = Stored(harness, initiate.Id);

            Assert.Equal(OtherCouncilId, stored.TraditionalCouncilId);
            Assert.Equal(school.Id, stored.InitiationSchoolId);
        }

        /// <summary>
        /// A clerk confined to one council cannot register another council's resident.
        /// </summary>
        [Fact]
        public async Task A_confined_clerk_cannot_register_another_councils_resident()
        {
            using var harness = AHarness();

            var resident = AResident(harness, OtherVillageId);

            harness.ConfineTo(CouncilId);

            var response = await harness.Initiates.AddCircumcisionInitiateAsync(
                AnInitiate(resident, schoolId: null));

            Assert.True(response.IsError);
            Assert.Contains("could not be found on your council's register", response.Message);

            using (harness.SuppressCouncilFiltering())
            {
                Assert.Empty(harness.Context.CircumcisionInitiates.IgnoreQueryFilters()
                    .Where(i => i.CommunityMemberId == resident));
            }
        }

        /// <summary>The write guard holds without any service in the way.</summary>
        [Fact]
        public void The_context_refuses_an_initiate_written_outside_the_signed_in_council()
        {
            using var harness = AHarness();

            var resident = AResident(harness, OtherVillageId);

            harness.ConfineTo(CouncilId);

            harness.Context.Add(new CircumcisionInitiate
            {
                Id = Guid.NewGuid(),
                CommunityMemberId = resident,
                DateRegistered = DateTime.UtcNow,
                Status = eInitiationOutcomes.Pending,
            });

            var error = Assert.Throws<InvalidOperationException>(() => harness.Context.SaveChanges());

            Assert.Contains("Cannot write a CircumcisionInitiate", error.Message);
        }

        /// <summary>A confined clerk reads their own council's initiates and no others.</summary>
        [Fact]
        public async Task A_confined_clerk_sees_only_their_own_councils_initiates()
        {
            using var harness = AHarness();

            var ours = AnInitiate(AResident(harness, VillageId), schoolId: null);
            var theirs = AnInitiate(AResident(harness, OtherVillageId), schoolId: null);

            Assert.False((await harness.Initiates.AddCircumcisionInitiateAsync(ours)).IsError);
            Assert.False((await harness.Initiates.AddCircumcisionInitiateAsync(theirs)).IsError);

            harness.ConfineTo(CouncilId);

            var visible = harness.Context.CircumcisionInitiates.AsNoTracking()
                .Select(i => i.Id)
                .ToList();

            Assert.Contains(ours.Id, visible);
            Assert.DoesNotContain(theirs.Id, visible);
        }

        #endregion

        #region Who may be admitted

        /// <summary>
        /// Nobody under 16 is admitted, consent or no consent.
        /// </summary>
        /// <remarks>
        /// Section 25 of the Customary Initiation Act 2 of 2021 sets 16 as the floor. Parental
        /// consent does not reach below it.
        /// </remarks>
        [Theory]
        [InlineData(12, false)]
        [InlineData(15, false)]
        [InlineData(15, true)]
        public async Task A_resident_under_sixteen_is_refused(int age, bool consentGranted)
        {
            using var harness = AHarness();

            var initiate = AnInitiate(AResidentAged(harness, age), schoolId: null);
            initiate.IsParentalConsentGranted = consentGranted;

            var response = await harness.Initiates.AddCircumcisionInitiateAsync(initiate);

            Assert.True(response.IsError);
            Assert.Contains("under 16", response.Message);
        }

        /// <summary>
        /// A resident of 16 or 17 needs the written consent of a parent or legal guardian.
        /// </summary>
        [Theory]
        [InlineData(16)]
        [InlineData(17)]
        public async Task A_resident_of_sixteen_or_seventeen_without_consent_is_refused(int age)
        {
            using var harness = AHarness();

            var initiate = AnInitiate(AResidentAged(harness, age), schoolId: null);
            initiate.IsParentalConsentGranted = false;

            var response = await harness.Initiates.AddCircumcisionInitiateAsync(initiate);

            Assert.True(response.IsError);
            Assert.Contains("consent of a parent or legal guardian", response.Message);
        }

        /// <summary>
        /// With the consent recorded, a resident of 16 or 17 is admitted - which is the half of
        /// the rule the old "under 18" refusal got wrong.
        /// </summary>
        [Theory]
        [InlineData(16)]
        [InlineData(17)]
        public async Task A_resident_of_sixteen_or_seventeen_with_consent_is_registered(int age)
        {
            using var harness = AHarness();

            var initiate = AnInitiate(AResidentAged(harness, age), schoolId: null);
            initiate.IsParentalConsentGranted = true;

            Assert.False((await harness.Initiates.AddCircumcisionInitiateAsync(initiate)).IsError);
            Assert.True(Stored(harness, initiate.Id).IsParentalConsentGranted);
        }

        /// <summary>A resident of 18 or over consents for himself.</summary>
        [Theory]
        [InlineData(18)]
        [InlineData(24)]
        public async Task A_resident_of_eighteen_or_over_needs_no_consent(int age)
        {
            using var harness = AHarness();

            var initiate = AnInitiate(AResidentAged(harness, age), schoolId: null);
            initiate.IsParentalConsentGranted = false;

            Assert.False((await harness.Initiates.AddCircumcisionInitiateAsync(initiate)).IsError);
        }

        /// <summary>
        /// With no date of birth recorded, the age is read off the identity number.
        /// </summary>
        [Fact]
        public async Task An_age_with_no_date_of_birth_is_read_from_the_identity_number()
        {
            using var harness = AHarness();

            // Born in 2000, so of age, and the only fact about him that says so.
            var resident = AResident(harness, VillageId, idNumber: "0001015800085");
            GivenNoDateOfBirth(harness, resident);

            var initiate = AnInitiate(resident, schoolId: null);

            Assert.False((await harness.Initiates.AddCircumcisionInitiateAsync(initiate)).IsError);
        }

        /// <summary>
        /// The identity number is read for the age rule too, not only for existence.
        /// </summary>
        [Fact]
        public async Task An_identity_number_showing_a_minor_is_refused_like_any_other()
        {
            using var harness = AHarness();

            // Born in 2015, so 11 years old on the day this runs.
            var resident = AResident(harness, VillageId, idNumber: "1505205800081");
            GivenNoDateOfBirth(harness, resident);

            var response = await harness.Initiates.AddCircumcisionInitiateAsync(
                AnInitiate(resident, schoolId: null));

            Assert.True(response.IsError);
            Assert.Contains("under 16", response.Message);
        }

        /// <summary>
        /// A resident whose age cannot be established at all is refused, and told why.
        /// </summary>
        /// <remarks>
        /// An identity number of the wrong length used to throw out of the age helper into the
        /// catch, where it was reported as "an unexpected error occurred" - which tells the
        /// clerk nothing about the record that needs correcting.
        /// </remarks>
        [Fact]
        public async Task A_resident_whose_age_cannot_be_established_is_refused()
        {
            using var harness = AHarness();

            var resident = AResident(harness, VillageId, idNumber: "123");
            GivenNoDateOfBirth(harness, resident);

            var response = await harness.Initiates.AddCircumcisionInitiateAsync(
                AnInitiate(resident, schoolId: null));

            Assert.True(response.IsError);
            Assert.Contains("age cannot be established", response.Message);
        }

        /// <summary>A resident who is not on this register is refused.</summary>
        [Fact]
        public async Task An_unknown_resident_is_refused()
        {
            using var harness = AHarness();

            var response = await harness.Initiates.AddCircumcisionInitiateAsync(
                AnInitiate(Guid.NewGuid(), schoolId: null));

            Assert.True(response.IsError);
            Assert.Contains("could not be found on your council's register", response.Message);
        }

        /// <summary>An initiate is registered against a resident, so the field is required.</summary>
        [Fact]
        public async Task An_initiate_with_no_resident_is_refused()
        {
            using var harness = AHarness();

            var response = await harness.Initiates.AddCircumcisionInitiateAsync(
                AnInitiate(Guid.Empty, schoolId: null));

            Assert.True(response.IsError);
            Assert.Contains("could not be found on your council's register", response.Message);
        }

        /// <summary>A man already at a school is not registered a second time.</summary>
        [Fact]
        public async Task A_resident_already_registered_is_refused()
        {
            using var harness = AHarness();

            var resident = AResident(harness, VillageId);

            Assert.False((await harness.Initiates.AddCircumcisionInitiateAsync(
                AnInitiate(resident, schoolId: null))).IsError);

            var response = await harness.Initiates.AddCircumcisionInitiateAsync(
                AnInitiate(resident, schoolId: null));

            Assert.True(response.IsError);
            Assert.Contains("already registered", response.Message);
        }

        /// <summary>
        /// A withdrawn registration does not bar a man for ever: he may go again after an
        /// unsuccessful season.
        /// </summary>
        [Fact]
        public async Task A_resident_whose_registration_was_withdrawn_may_be_registered_again()
        {
            using var harness = AHarness();

            var resident = AResident(harness, VillageId);
            var first = AnInitiate(resident, schoolId: null);

            Assert.False((await harness.Initiates.AddCircumcisionInitiateAsync(first)).IsError);
            Assert.False((await harness.Initiates.DeleteCircumcisionInitiateAsync(first)).IsError);

            Assert.False((await harness.Initiates.AddCircumcisionInitiateAsync(
                AnInitiate(resident, schoolId: null))).IsError);
        }

        #endregion

        #region Where he is placed

        /// <summary>A school that is not on this register is refused.</summary>
        [Fact]
        public async Task Placement_at_an_unknown_school_is_refused()
        {
            using var harness = AHarness();

            var response = await harness.Initiates.AddCircumcisionInitiateAsync(
                AnInitiate(AResident(harness, VillageId), Guid.NewGuid()));

            Assert.True(response.IsError);
            Assert.Contains("could not be found on your council's register", response.Message);
        }

        /// <summary>
        /// A school that has not been approved may not take initiates, which is the register's
        /// whole purpose.
        /// </summary>
        [Fact]
        public async Task Placement_at_a_school_that_is_not_approved_is_refused()
        {
            using var harness = AHarness();

            var pending = InitiationSchoolTests.ASchool(VillageId, "Pending Initiation School");
            Assert.False((await harness.Schools.AddInitiationSchoolAsync(pending)).IsError);

            var response = await harness.Initiates.AddCircumcisionInitiateAsync(
                AnInitiate(AResident(harness, VillageId), pending.Id));

            Assert.True(response.IsError);
            Assert.Contains("Pending and may not take initiates", response.Message);
        }

        /// <summary>A withdrawn school may not take initiates either.</summary>
        [Fact]
        public async Task Placement_at_a_withdrawn_school_is_refused()
        {
            using var harness = AHarness();

            var school = await InitiationSchoolTests.AnApprovedSchoolAsync(harness);
            Assert.False((await harness.Schools.DeleteInitiationSchoolAsync(school)).IsError);

            var response = await harness.Initiates.AddCircumcisionInitiateAsync(
                AnInitiate(AResident(harness, VillageId), school.Id));

            Assert.True(response.IsError);
            Assert.Contains("has been withdrawn", response.Message);
        }

        /// <summary>
        /// A man may be registered before he is placed, so no school named is not a refusal.
        /// </summary>
        [Fact]
        public async Task An_initiate_not_yet_placed_is_registered()
        {
            using var harness = AHarness();

            var initiate = AnInitiate(AResident(harness, VillageId), schoolId: null);

            Assert.False((await harness.Initiates.AddCircumcisionInitiateAsync(initiate)).IsError);
            Assert.Null(Stored(harness, initiate.Id).InitiationSchoolId);
        }

        /// <summary>An initiation cannot end before it starts.</summary>
        [Fact]
        public async Task An_initiation_that_ends_before_it_starts_is_refused()
        {
            using var harness = AHarness();

            var initiate = AnInitiate(AResident(harness, VillageId), schoolId: null);
            initiate.InitiationStartDate = new DateTime(2026, 7, 10);
            initiate.InitiationEndDate = new DateTime(2026, 6, 10);

            var response = await harness.Initiates.AddCircumcisionInitiateAsync(initiate);

            Assert.True(response.IsError);
            Assert.Contains("cannot end before it starts", response.Message);
        }

        /// <summary>An initiation cannot end if it never started.</summary>
        [Fact]
        public async Task An_initiation_with_an_end_and_no_start_is_refused()
        {
            using var harness = AHarness();

            var initiate = AnInitiate(AResident(harness, VillageId), schoolId: null);
            initiate.InitiationStartDate = null;
            initiate.InitiationEndDate = new DateTime(2026, 7, 10);

            var response = await harness.Initiates.AddCircumcisionInitiateAsync(initiate);

            Assert.True(response.IsError);
            Assert.Contains("without a start date", response.Message);
        }

        #endregion

        #region What came of it

        /// <summary>
        /// A newly registered initiate has not been through anything yet, whatever the form
        /// posted.
        /// </summary>
        /// <remarks>
        /// <c>Status</c> and <c>FatalityDetail</c> were mapped off the registration form, so a
        /// fatality could be recorded against a man on the day he was registered.
        /// </remarks>
        [Fact]
        public async Task A_new_initiate_cannot_be_registered_as_a_fatality()
        {
            using var harness = AHarness();

            var initiate = AnInitiate(AResident(harness, VillageId), schoolId: null);
            initiate.Status = eInitiationOutcomes.Fatality;
            initiate.FatalityDetail = "Posted off the registration form.";

            Assert.False((await harness.Initiates.AddCircumcisionInitiateAsync(initiate)).IsError);

            var stored = Stored(harness, initiate.Id);

            Assert.Equal(eInitiationOutcomes.Pending, stored.Status);
            Assert.Null(stored.FatalityDetail);
        }

        /// <summary>An outcome the enum does not define is refused.</summary>
        [Fact]
        public async Task An_outcome_the_enum_does_not_define_is_refused()
        {
            using var harness = AHarness();

            var initiate = await ARegisteredInitiateAsync(harness);

            var response = await harness.Initiates.SetInitiateOutcomeAsync(
                initiate.Id,
                (eInitiationOutcomes)9999,
                null);

            Assert.True(response.IsError);
            Assert.Contains("not an initiation outcome", response.Message);
            Assert.Equal(eInitiationOutcomes.Pending, Stored(harness, initiate.Id).Status);
        }

        /// <summary>
        /// A fatality with nothing said about it is not a record of anything.
        /// </summary>
        /// <remarks>
        /// This is the one field in the module a family, a municipality and a provincial house
        /// all have an interest in, and it is the reason the register exists.
        /// </remarks>
        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("   ")]
        public async Task A_fatality_with_nothing_said_about_it_is_refused(string detail)
        {
            using var harness = AHarness();

            var initiate = await ARegisteredInitiateAsync(harness);

            var response = await harness.Initiates.SetInitiateOutcomeAsync(
                initiate.Id,
                eInitiationOutcomes.Fatality,
                detail);

            Assert.True(response.IsError);
            Assert.Contains("has to be described", response.Message);
            Assert.Equal(eInitiationOutcomes.Pending, Stored(harness, initiate.Id).Status);
        }

        /// <summary>A fatality described is recorded, with the description.</summary>
        [Fact]
        public async Task A_fatality_described_is_recorded()
        {
            using var harness = AHarness();

            var initiate = await ARegisteredInitiateAsync(harness);

            Assert.False((await harness.Initiates.SetInitiateOutcomeAsync(
                initiate.Id,
                eInitiationOutcomes.Fatality,
                "  Taken to hospital on the fourth day; died of dehydration.  ")).IsError);

            var stored = Stored(harness, initiate.Id);

            Assert.Equal(eInitiationOutcomes.Fatality, stored.Status);
            Assert.Equal(
                "Taken to hospital on the fourth day; died of dehydration.",
                stored.FatalityDetail);
        }

        /// <summary>
        /// A fatality recorded in error is corrected, and the description goes with it, so no
        /// account of a death is left standing against a man who came home.
        /// </summary>
        [Fact]
        public async Task Correcting_a_fatality_clears_the_description()
        {
            using var harness = AHarness();

            var initiate = await ARegisteredInitiateAsync(harness);

            Assert.False((await harness.Initiates.SetInitiateOutcomeAsync(
                initiate.Id,
                eInitiationOutcomes.Fatality,
                "Recorded against the wrong initiate.")).IsError);

            Assert.False((await harness.Initiates.SetInitiateOutcomeAsync(
                initiate.Id,
                eInitiationOutcomes.Successful,
                null)).IsError);

            var stored = Stored(harness, initiate.Id);

            Assert.Equal(eInitiationOutcomes.Successful, stored.Status);
            Assert.Null(stored.FatalityDetail);
        }

        /// <summary>An outcome for an initiate who is not there is refused.</summary>
        [Fact]
        public async Task An_outcome_for_an_unknown_initiate_is_refused()
        {
            using var harness = AHarness();

            var response = await harness.Initiates.SetInitiateOutcomeAsync(
                Guid.NewGuid(),
                eInitiationOutcomes.Successful,
                null);

            Assert.True(response.IsError);
            Assert.Contains("could not be found", response.Message);
        }

        /// <summary>An outcome records who recorded it.</summary>
        [Fact]
        public async Task An_outcome_records_who_recorded_it()
        {
            using var harness = AHarness("naledi@council.test");

            var initiate = await ARegisteredInitiateAsync(harness);

            Assert.False((await harness.Initiates.SetInitiateOutcomeAsync(
                initiate.Id,
                eInitiationOutcomes.Successful,
                null)).IsError);

            Assert.Equal("naledi@council.test", Stored(harness, initiate.Id).ModifiedBy);
        }

        #endregion

        #region Editing and withdrawing

        /// <summary>
        /// The edit writes the fields it is given, and leaves the outcome where it is.
        /// </summary>
        [Fact]
        public async Task The_edit_writes_its_fields_and_leaves_the_outcome_alone()
        {
            using var harness = AHarness();

            var school = await InitiationSchoolTests.AnApprovedSchoolAsync(harness);
            var initiate = await ARegisteredInitiateAsync(harness);

            Assert.False((await harness.Initiates.SetInitiateOutcomeAsync(
                initiate.Id,
                eInitiationOutcomes.Fatality,
                "Recorded before the edit.")).IsError);

            initiate.InitiationSchoolId = school.Id;
            initiate.InitiationStartDate = new DateTime(2026, 6, 12);
            initiate.InitiationEndDate = new DateTime(2026, 7, 8);
            initiate.IsParentalConsentGranted = true;
            initiate.HasPaidInitiationFee = true;
            initiate.Status = eInitiationOutcomes.Successful;
            initiate.FatalityDetail = null;

            Assert.False((await harness.Initiates.UpdateCircumcisionInitiateAsync(initiate)).IsError);

            var stored = Stored(harness, initiate.Id);

            Assert.Equal(school.Id, stored.InitiationSchoolId);
            Assert.Equal(new DateTime(2026, 6, 12), stored.InitiationStartDate);
            Assert.Equal(new DateTime(2026, 7, 8), stored.InitiationEndDate);
            Assert.True(stored.IsParentalConsentGranted);
            Assert.True(stored.HasPaidInitiationFee);

            Assert.Equal(eInitiationOutcomes.Fatality, stored.Status);
            Assert.Equal("Recorded before the edit.", stored.FatalityDetail);
        }

        /// <summary>
        /// An edit that posts no certificate does not erase the one on record.
        /// </summary>
        [Fact]
        public async Task An_edit_without_a_new_certificate_keeps_the_one_on_record()
        {
            using var harness = AHarness();

            var initiate = AnInitiate(AResident(harness, VillageId), schoolId: null);
            initiate.MedicalExaminationFilePath = "certificate.pdf";

            Assert.False((await harness.Initiates.AddCircumcisionInitiateAsync(initiate)).IsError);

            initiate.MedicalExaminationFilePath = null;
            initiate.HasPaidInitiationFee = true;

            Assert.False((await harness.Initiates.UpdateCircumcisionInitiateAsync(initiate)).IsError);

            Assert.Equal("certificate.pdf", Stored(harness, initiate.Id).MedicalExaminationFilePath);
        }

        /// <summary>An edit cannot end an initiation before it starts.</summary>
        [Fact]
        public async Task An_edit_cannot_end_an_initiation_before_it_starts()
        {
            using var harness = AHarness();

            var initiate = await ARegisteredInitiateAsync(harness);

            initiate.InitiationStartDate = new DateTime(2027, 7, 10);
            initiate.InitiationEndDate = new DateTime(2027, 6, 10);

            var response = await harness.Initiates.UpdateCircumcisionInitiateAsync(initiate);

            Assert.True(response.IsError);
            Assert.Contains("cannot end before it starts", response.Message);
            Assert.Equal(new DateTime(2026, 6, 10), Stored(harness, initiate.Id).InitiationStartDate);
        }

        /// <summary>
        /// An edit cannot move an initiate to a school that may not take him.
        /// </summary>
        [Fact]
        public async Task An_edit_cannot_place_an_initiate_at_a_school_that_is_not_approved()
        {
            using var harness = AHarness();

            var initiate = await ARegisteredInitiateAsync(harness);

            var pending = InitiationSchoolTests.ASchool(VillageId, "Pending Initiation School");
            Assert.False((await harness.Schools.AddInitiationSchoolAsync(pending)).IsError);

            initiate.InitiationSchoolId = pending.Id;

            var response = await harness.Initiates.UpdateCircumcisionInitiateAsync(initiate);

            Assert.True(response.IsError);
            Assert.Contains("Pending and may not take initiates", response.Message);
            Assert.Null(Stored(harness, initiate.Id).InitiationSchoolId);
        }

        /// <summary>
        /// An edit of an initiate that is not there is refused, not dereferenced.
        /// </summary>
        /// <remarks>
        /// The guard read <c>Guard.AgainstNull(circumcisionInitiateViewModel,
        /// nameof(existingInitiationSchool))</c>: the name was the loaded entity's, the value
        /// tested was the view model's, which is never null by that point.
        /// </remarks>
        [Fact]
        public async Task An_edit_of_an_unknown_initiate_is_refused()
        {
            using var harness = AHarness();

            var initiate = AnInitiate(AResident(harness, VillageId), schoolId: null);
            initiate.Id = Guid.NewGuid();

            var response = await harness.Initiates.UpdateCircumcisionInitiateAsync(initiate);

            Assert.True(response.IsError);
            Assert.Contains("could not be found", response.Message);
        }

        /// <summary>
        /// Withdrawing a registration actually withdraws it.
        /// </summary>
        [Fact]
        public async Task Withdrawing_a_registration_closes_the_record()
        {
            using var harness = AHarness();

            var initiate = await ARegisteredInitiateAsync(harness);

            Assert.False((await harness.Initiates.DeleteCircumcisionInitiateAsync(initiate)).IsError);

            Assert.False(Stored(harness, initiate.Id).IsActive);
        }

        /// <summary>A registration already withdrawn is not withdrawn twice.</summary>
        [Fact]
        public async Task Withdrawing_a_registration_twice_is_refused()
        {
            using var harness = AHarness();

            var initiate = await ARegisteredInitiateAsync(harness);

            Assert.False((await harness.Initiates.DeleteCircumcisionInitiateAsync(initiate)).IsError);

            var response = await harness.Initiates.DeleteCircumcisionInitiateAsync(initiate);

            Assert.True(response.IsError);
            Assert.Contains("already been withdrawn", response.Message);
        }

        /// <summary>
        /// A registration recording a fatality is not withdrawn: the register exists so that a
        /// death at an initiation school is on record.
        /// </summary>
        [Fact]
        public async Task A_registration_recording_a_fatality_cannot_be_withdrawn()
        {
            using var harness = AHarness();

            var initiate = await ARegisteredInitiateAsync(harness);

            Assert.False((await harness.Initiates.SetInitiateOutcomeAsync(
                initiate.Id,
                eInitiationOutcomes.Fatality,
                "Died on the eighth day.")).IsError);

            var response = await harness.Initiates.DeleteCircumcisionInitiateAsync(initiate);

            Assert.True(response.IsError);
            Assert.Contains("cannot be withdrawn", response.Message);
            Assert.True(Stored(harness, initiate.Id).IsActive);
        }

        /// <summary>Registration records who did it.</summary>
        [Fact]
        public async Task Registering_an_initiate_records_who_did_it()
        {
            using var harness = AHarness("lerato@council.test");

            var initiate = await ARegisteredInitiateAsync(harness);

            var stored = Stored(harness, initiate.Id);

            Assert.Equal("lerato@council.test", stored.CreatedBy);
            Assert.Equal("lerato@council.test", stored.ModifiedBy);
        }

        #endregion

        #region The medical certificate

        /// <summary>
        /// A certificate is asked for by the initiate's identifier and answered through the
        /// council filter, so a clerk of another council is answered nothing rather than handed
        /// a named young man's health record.
        /// </summary>
        /// <remarks>
        /// The controller used to take the stored path from the query string, and the
        /// certificates were written under <c>wwwroot</c>, which is served by
        /// <c>UseStaticFiles</c> without authentication. They are now under the content root
        /// and reachable only through this.
        /// </remarks>
        [Fact]
        public async Task A_certificate_is_answered_for_its_own_council_and_no_other()
        {
            using var harness = AHarness();

            var initiate = AnInitiate(AResident(harness, OtherVillageId), schoolId: null);
            initiate.MedicalExaminationFilePath = "certificate.pdf";

            Assert.False((await harness.Initiates.AddCircumcisionInitiateAsync(initiate)).IsError);

            harness.ConfineTo(OtherCouncilId);
            Assert.Equal(
                "certificate.pdf",
                await harness.Initiates.GetMedicalExaminationStoredNameAsync(initiate.Id));

            harness.ConfineTo(CouncilId);
            Assert.Null(await harness.Initiates.GetMedicalExaminationStoredNameAsync(initiate.Id));
        }

        /// <summary>An empty identifier is answered nothing, not queried for.</summary>
        [Fact]
        public async Task An_empty_initiate_identifier_is_answered_nothing()
        {
            using var harness = AHarness();

            Assert.Null(await harness.Initiates.GetMedicalExaminationStoredNameAsync(Guid.Empty));
        }

        #endregion

        #region Helpers

        /// <summary>Two councils, a village in each, and both registers empty.</summary>
        /// <param name="signedInUser">The user the audit columns should record.</param>
        private static ServiceHarness AHarness(string signedInUser = "clerk@council.test")
            => InitiationSchoolTests.AHarness(signedInUser);

        /// <summary>A resident of the given village, of age.</summary>
        /// <param name="harness">The harness.</param>
        /// <param name="villageId">The village he lives in.</param>
        /// <param name="idNumber">His identity number, where the test turns on it.</param>
        private static Guid AResident(ServiceHarness harness, Guid villageId, string idNumber = null)
            => AResidentBornOn(harness, villageId, new DateTime(2000, 1, 1), idNumber);

        /// <summary>A resident of the signed-in council of the given age in whole years.</summary>
        /// <param name="harness">The harness.</param>
        /// <param name="age">His age today.</param>
        private static Guid AResidentAged(ServiceHarness harness, int age)
            => AResidentBornOn(harness, VillageId, DateTime.UtcNow.Date.AddYears(-age), null);

        /// <summary>A resident born on the given date.</summary>
        /// <param name="harness">The harness.</param>
        /// <param name="villageId">The village he lives in.</param>
        /// <param name="dateOfBirth">When he was born.</param>
        /// <param name="idNumber">His identity number, where the test turns on it.</param>
        /// <remarks>
        /// The name and the identity number are derived from his own key rather than a counter,
        /// so no state is carried between tests - the harness builds each resident a contact
        /// row off his first name.
        /// </remarks>
        private static Guid AResidentBornOn(
            ServiceHarness harness,
            Guid villageId,
            DateTime dateOfBirth,
            string idNumber)
        {
            var id = Guid.NewGuid();
            var suffix = id.ToString("N").Substring(0, 6);

            harness.GivenACommunityMember(
                id,
                $"Teboho{suffix}",
                "Mofokeng",
                idNumber ?? "0001015800085",
                villageId,
                dateOfBirth: dateOfBirth);

            return id;
        }

        /// <summary>An initiate against this resident, placed at this school.</summary>
        /// <param name="residentId">The resident being initiated.</param>
        /// <param name="schoolId">The school, where he has been placed.</param>
        private static CircumcisionInitiateViewModel AnInitiate(Guid residentId, Guid? schoolId)
            => new()
            {
                CommunityMemberId = residentId,
                InitiationSchoolId = schoolId,
                InitiationStartDate = new DateTime(2026, 6, 10),
                InitiationEndDate = new DateTime(2026, 7, 5),
            };

        /// <summary>A registered initiate of the signed-in council, not yet placed.</summary>
        /// <param name="harness">The harness.</param>
        private static async Task<CircumcisionInitiateViewModel> ARegisteredInitiateAsync(
            ServiceHarness harness)
        {
            var initiate = AnInitiate(AResident(harness, VillageId), schoolId: null);

            Assert.False((await harness.Initiates.AddCircumcisionInitiateAsync(initiate)).IsError);

            return initiate;
        }

        /// <summary>
        /// Reads an initiate back past both filters, which is where the council column
        /// actually is.
        /// </summary>
        /// <param name="harness">The harness.</param>
        /// <param name="id">The initiate.</param>
        private static CircumcisionInitiate Stored(ServiceHarness harness, Guid id)
            => harness.Context.CircumcisionInitiates.IgnoreQueryFilters().AsNoTracking()
                .Single(i => i.Id == id);

        /// <summary>
        /// Takes the date of birth off a resident, leaving the identity number as the only
        /// fact about his age.
        /// </summary>
        /// <param name="harness">The harness.</param>
        /// <param name="residentId">The resident.</param>
        /// <remarks>
        /// The harness gives every resident a date of birth, as the register's own form does.
        /// A row with none is what the identity-number fallback exists for, and it happens:
        /// residents imported from a paper roll have an identity number and nothing else.
        /// </remarks>
        private static void GivenNoDateOfBirth(ServiceHarness harness, Guid residentId)
        {
            using (harness.SuppressCouncilFiltering())
            {
                var resident = harness.Context.Members.Single(m => m.Id == residentId);

                resident.DateOfBirth = default;

                harness.Context.SaveChanges();
                harness.Context.ChangeTracker.Clear();
            }
        }

        #endregion
    }
}
