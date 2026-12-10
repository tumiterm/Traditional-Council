// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Purpose:         The schools a council registers, and what approving one means

#region Usings
using ForekBase.Domain;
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
    /// Covers the initiation school register: who may run a school, and what an approval is
    /// given against.
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>Where this entity was before.</b> <c>InitiationSchool</c> had no council, so every
    /// council in a tenant read and edited every other council's schools. The register's own
    /// form posted <c>Status</c>, <c>DateApproved</c>, <c>DateRegistered</c> and
    /// <c>ContactId</c> straight through a two-way AutoMapper profile onto the stored row, so
    /// an applicant could register a school as already approved and date the approval before
    /// the registration - and there was no approval action anywhere, because the form was the
    /// approval. A permit document row was created whether or not a file had been uploaded, so
    /// a school with nothing behind the link counted as holding a permit. Nothing checked the
    /// practice number, so two schools could claim the same one. Nothing checked the operating
    /// period, so a school could be recorded as closing before it opened. The duplicate-name
    /// check ignored <c>IsActive</c>, so a withdrawn school held its name for ever. The update
    /// mapped the whole view model onto the row - identity and audit columns included - and
    /// then handed it to <c>_context.Cemetery.UpdateEntityAsync</c>, a different repository
    /// altogether. The delete called the repository soft-delete path whose assignment is
    /// commented out, so it reported success and changed nothing; the initiates navigation was
    /// Cascade, so a hard delete would have taken the initiates' records with it.
    /// </para>
    /// <para>
    /// <b>The rule these tests hold to.</b> A school is registered in a village, that village's
    /// council owns it, and a school is Pending until somebody with the authority to approve it
    /// says otherwise - against a permit that is actually on file.
    /// </para>
    /// <para>
    /// Visibility is asserted on the context rather than through the register's read path: the
    /// read path maps, and the AutoMapper profiles live in <c>ForekBase.Web</c>, which this
    /// project does not reference. The screens themselves are driven over HTTP.
    /// </para>
    /// </remarks>
    public class InitiationSchoolTests
    {
        private static readonly Guid CouncilId = Guid.Parse("33333333-3333-3333-3333-333333333333");
        private static readonly Guid OtherCouncilId = Guid.Parse("44444444-4444-4444-4444-444444444444");
        private static readonly Guid VillageId = Guid.Parse("55555555-5555-5555-5555-5555555555f1");
        private static readonly Guid OtherVillageId = Guid.Parse("55555555-5555-5555-5555-5555555555f2");

        #region The council a school belongs to

        /// <summary>A school takes its village's council, and no form names it.</summary>
        [Fact]
        public async Task A_schools_council_is_stamped_from_its_village()
        {
            using var harness = AHarness();

            var school = ASchool(VillageId);

            Assert.False((await harness.Schools.AddInitiationSchoolAsync(school)).IsError);

            Assert.Equal(CouncilId, Stored(harness, school.Id).TraditionalCouncilId);
        }

        /// <summary>
        /// A clerk confined to one council cannot register a school in another council's
        /// village.
        /// </summary>
        [Fact]
        public async Task A_confined_clerk_cannot_register_a_school_in_another_councils_village()
        {
            using var harness = AHarness();
            harness.ConfineTo(CouncilId);

            var response = await harness.Schools.AddInitiationSchoolAsync(ASchool(OtherVillageId));

            Assert.True(response.IsError);
            Assert.Contains("could not be found", response.Message);

            using (harness.SuppressCouncilFiltering())
            {
                Assert.Empty(harness.Context.InitiationSchools.IgnoreQueryFilters()
                    .Where(s => s.VillageId == OtherVillageId));
            }
        }

        /// <summary>The write guard holds without any service in the way.</summary>
        [Fact]
        public void The_context_refuses_a_school_written_outside_the_signed_in_council()
        {
            using var harness = AHarness();
            harness.ConfineTo(CouncilId);

            harness.Context.Add(new InitiationSchool
            {
                Id = Guid.NewGuid(),
                Name = "Someone else's school",
                VillageId = OtherVillageId,
                Status = eInitiationStatus.Approved,
                DateRegistered = DateTime.UtcNow,
            });

            var error = Assert.Throws<InvalidOperationException>(() => harness.Context.SaveChanges());

            Assert.Contains("Cannot write an InitiationSchool", error.Message);
        }

        /// <summary>A confined clerk reads their own council's schools and no others.</summary>
        [Fact]
        public async Task A_confined_clerk_sees_only_their_own_councils_schools()
        {
            using var harness = AHarness();

            var ours = ASchool(VillageId, "Tholang Initiation School");
            var theirs = ASchool(OtherVillageId, "Elsewhere Initiation School");

            Assert.False((await harness.Schools.AddInitiationSchoolAsync(ours)).IsError);
            Assert.False((await harness.Schools.AddInitiationSchoolAsync(theirs)).IsError);

            harness.ConfineTo(CouncilId);

            var visible = harness.Context.InitiationSchools.AsNoTracking().Select(s => s.Id).ToList();

            Assert.Contains(ours.Id, visible);
            Assert.DoesNotContain(theirs.Id, visible);
        }

        #endregion

        #region Registering one

        /// <summary>A school needs a name.</summary>
        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("   ")]
        public async Task A_school_with_no_name_is_refused(string name)
        {
            using var harness = AHarness();

            var school = ASchool(VillageId);
            school.Name = name;

            var response = await harness.Schools.AddInitiationSchoolAsync(school);

            Assert.True(response.IsError);
            Assert.Contains("needs a name", response.Message);
        }

        /// <summary>
        /// A school needs a village, because the council it belongs to comes from it.
        /// </summary>
        [Fact]
        public async Task A_school_with_no_village_is_refused()
        {
            using var harness = AHarness();

            var response = await harness.Schools.AddInitiationSchoolAsync(ASchool(Guid.Empty));

            Assert.True(response.IsError);
            Assert.Contains("village", response.Message);
        }

        /// <summary>
        /// Two schools open at once cannot share a name, because a permit is confirmed by it.
        /// </summary>
        [Fact]
        public async Task A_second_school_of_the_same_name_is_refused()
        {
            using var harness = AHarness();

            Assert.False((await harness.Schools.AddInitiationSchoolAsync(ASchool(VillageId))).IsError);

            var response = await harness.Schools.AddInitiationSchoolAsync(ASchool(VillageId));

            Assert.True(response.IsError);
            Assert.Contains("already exists", response.Message);
        }

        /// <summary>
        /// A withdrawn school releases its name, so a village can re-register the school people
        /// know by that name.
        /// </summary>
        [Fact]
        public async Task A_withdrawn_school_releases_its_name()
        {
            using var harness = AHarness();

            var first = ASchool(VillageId);
            Assert.False((await harness.Schools.AddInitiationSchoolAsync(first)).IsError);
            Assert.False((await harness.Schools.DeleteInitiationSchoolAsync(first)).IsError);

            Assert.False((await harness.Schools.AddInitiationSchoolAsync(ASchool(VillageId))).IsError);
        }

        /// <summary>
        /// A practice number is issued to one school, so a second school cannot claim it.
        /// </summary>
        [Fact]
        public async Task A_practice_number_another_school_holds_is_refused()
        {
            using var harness = AHarness();

            var first = ASchool(VillageId, "Tholang Initiation School");
            first.PracticeNumber = "FS-INIT-0041";

            var second = ASchool(VillageId, "Tshiame Initiation School");
            second.PracticeNumber = "FS-INIT-0041";

            Assert.False((await harness.Schools.AddInitiationSchoolAsync(first)).IsError);

            var response = await harness.Schools.AddInitiationSchoolAsync(second);

            Assert.True(response.IsError);
            Assert.Contains("already holds that practice number", response.Message);
        }

        /// <summary>
        /// A school is registered before its practice number comes through, so two schools
        /// without one are not duplicates of each other.
        /// </summary>
        [Fact]
        public async Task Two_schools_without_a_practice_number_are_allowed()
        {
            using var harness = AHarness();

            var first = ASchool(VillageId, "Tholang Initiation School");
            first.PracticeNumber = null;

            var second = ASchool(VillageId, "Tshiame Initiation School");
            second.PracticeNumber = "   ";

            Assert.False((await harness.Schools.AddInitiationSchoolAsync(first)).IsError);
            Assert.False((await harness.Schools.AddInitiationSchoolAsync(second)).IsError);
        }

        /// <summary>An operating period cannot end before it begins.</summary>
        [Fact]
        public async Task An_operating_period_that_ends_before_it_begins_is_refused()
        {
            using var harness = AHarness();

            var school = ASchool(VillageId);
            school.OperatingFrom = new DateTime(2026, 6, 1);
            school.OperatingTo = new DateTime(2026, 5, 1);

            var response = await harness.Schools.AddInitiationSchoolAsync(school);

            Assert.True(response.IsError);
            Assert.Contains("cannot end before it begins", response.Message);
        }

        /// <summary>An operating period cannot end if it never started.</summary>
        [Fact]
        public async Task An_operating_period_with_an_end_and_no_start_is_refused()
        {
            using var harness = AHarness();

            var school = ASchool(VillageId);
            school.OperatingFrom = null;
            school.OperatingTo = new DateTime(2026, 7, 1);

            var response = await harness.Schools.AddInitiationSchoolAsync(school);

            Assert.True(response.IsError);
            Assert.Contains("without a start", response.Message);
        }

        /// <summary>A registration fee cannot be negative.</summary>
        [Fact]
        public async Task A_negative_registration_fee_is_refused()
        {
            using var harness = AHarness();

            var school = ASchool(VillageId);
            school.RegistrationFee = -1m;

            var response = await harness.Schools.AddInitiationSchoolAsync(school);

            Assert.True(response.IsError);
            Assert.Contains("cannot be negative", response.Message);
        }

        /// <summary>
        /// A school registers itself as Pending, whatever the form posted.
        /// </summary>
        /// <remarks>
        /// This is the self-approval hole. The form posted <c>Status</c> and
        /// <c>DateApproved</c>, both mapped straight onto the row, so an applicant filling in
        /// the registration screen could arrive on the register already approved.
        /// </remarks>
        [Fact]
        public async Task A_school_cannot_register_itself_as_approved()
        {
            using var harness = AHarness();

            var school = ASchool(VillageId);
            school.Status = eInitiationStatus.Approved;
            school.DateApproved = new DateTime(2020, 1, 1);

            Assert.False((await harness.Schools.AddInitiationSchoolAsync(school)).IsError);

            var stored = Stored(harness, school.Id);

            Assert.Equal(eInitiationStatus.Pending, stored.Status);
            Assert.Null(stored.DateApproved);
        }

        /// <summary>
        /// The registration date is the service's, not the form's.
        /// </summary>
        [Fact]
        public async Task The_registration_date_does_not_come_from_the_form()
        {
            using var harness = AHarness();

            var school = ASchool(VillageId);
            school.DateRegistered = new DateTime(1999, 1, 1);

            Assert.False((await harness.Schools.AddInitiationSchoolAsync(school)).IsError);

            Assert.True(Stored(harness, school.Id).DateRegistered > new DateTime(2020, 1, 1));
        }

        /// <summary>
        /// The contact row is the service's too, so a posted identifier cannot point a school
        /// at somebody else's contact details.
        /// </summary>
        [Fact]
        public async Task The_contact_does_not_come_from_the_form()
        {
            using var harness = AHarness();

            var someoneElses = Guid.NewGuid();

            var school = ASchool(VillageId);
            school.ContactId = someoneElses;
            school.Email = "school@initiation.test";

            Assert.False((await harness.Schools.AddInitiationSchoolAsync(school)).IsError);

            var stored = Stored(harness, school.Id);

            Assert.NotEqual(someoneElses, stored.ContactId);

            var contact = harness.Context.Set<ForekBase.Domain.Entities.Contact>()
                .AsNoTracking()
                .Single(c => c.Id == stored.ContactId);

            Assert.Equal("school@initiation.test", contact.Email);
        }

        /// <summary>
        /// A school registered without a permit holds no permit document.
        /// </summary>
        /// <remarks>
        /// The row was created unconditionally with a null <c>FilePath</c>, so the register's
        /// permit count included schools with nothing behind the link.
        /// </remarks>
        [Fact]
        public async Task A_school_registered_without_a_permit_holds_no_permit_row()
        {
            using var harness = AHarness();

            var school = ASchool(VillageId);
            school.FilePath = null;

            Assert.False((await harness.Schools.AddInitiationSchoolAsync(school)).IsError);

            Assert.Empty(Permits(harness, school.Id));
        }

        /// <summary>A school registered with a permit holds exactly one.</summary>
        [Fact]
        public async Task A_school_registered_with_a_permit_holds_it()
        {
            using var harness = AHarness();

            var school = ASchool(VillageId);
            school.FilePath = "a1b2c3d4e5f6.pdf";

            Assert.False((await harness.Schools.AddInitiationSchoolAsync(school)).IsError);

            var permit = Assert.Single(Permits(harness, school.Id));

            Assert.Equal("a1b2c3d4e5f6.pdf", permit.FilePath);
        }

        /// <summary>Registration records who did it.</summary>
        [Fact]
        public async Task Registering_a_school_records_who_did_it()
        {
            using var harness = AHarness("lerato@council.test");

            var school = ASchool(VillageId);
            Assert.False((await harness.Schools.AddInitiationSchoolAsync(school)).IsError);

            var stored = Stored(harness, school.Id);

            Assert.Equal("lerato@council.test", stored.CreatedBy);
            Assert.Equal("lerato@council.test", stored.ModifiedBy);
        }

        #endregion

        #region Editing one

        /// <summary>
        /// The edit writes the fields it is given, and does not touch the four that decide the
        /// school's standing.
        /// </summary>
        [Fact]
        public async Task The_edit_writes_its_fields_and_leaves_the_standing_alone()
        {
            using var harness = AHarness();

            var school = ASchool(VillageId);
            school.FilePath = "permit.pdf";
            Assert.False((await harness.Schools.AddInitiationSchoolAsync(school)).IsError);

            Assert.False((await harness.Schools.SetSchoolStatusAsync(
                school.Id,
                eInitiationStatus.Approved,
                null)).IsError);

            var approvedOn = Stored(harness, school.Id).DateApproved;

            school.Name = "Tholang Initiation School (corrected)";
            school.LeadInstructorName = "Ntate Mokoena";
            school.PracticeNumber = "FS-INIT-0099";
            school.RegistrationFee = 450m;
            school.OperatingFrom = new DateTime(2026, 6, 1);
            school.OperatingTo = new DateTime(2026, 7, 15);
            school.Status = eInitiationStatus.Rejected;
            school.DateApproved = null;

            Assert.False((await harness.Schools.UpdateInitiationSchoolAsync(school)).IsError);

            var stored = Stored(harness, school.Id);

            Assert.Equal("Tholang Initiation School (corrected)", stored.Name);
            Assert.Equal("Ntate Mokoena", stored.LeadInstructorName);
            Assert.Equal("FS-INIT-0099", stored.PracticeNumber);
            Assert.Equal(450m, stored.RegistrationFee);
            Assert.Equal(new DateTime(2026, 6, 1), stored.OperatingFrom);
            Assert.Equal(new DateTime(2026, 7, 15), stored.OperatingTo);

            Assert.Equal(eInitiationStatus.Approved, stored.Status);
            Assert.Equal(approvedOn, stored.DateApproved);
        }

        /// <summary>An edit keeps the school's own practice number.</summary>
        [Fact]
        public async Task An_edit_may_keep_the_schools_own_practice_number()
        {
            using var harness = AHarness();

            var school = ASchool(VillageId);
            school.PracticeNumber = "FS-INIT-0041";

            Assert.False((await harness.Schools.AddInitiationSchoolAsync(school)).IsError);

            school.LeadInstructorName = "Ntate Letsie";

            Assert.False((await harness.Schools.UpdateInitiationSchoolAsync(school)).IsError);
        }

        /// <summary>An edit cannot take another active school's name.</summary>
        [Fact]
        public async Task An_edit_cannot_take_another_schools_name()
        {
            using var harness = AHarness();

            var first = ASchool(VillageId, "Tholang Initiation School");
            var second = ASchool(VillageId, "Tshiame Initiation School");

            Assert.False((await harness.Schools.AddInitiationSchoolAsync(first)).IsError);
            Assert.False((await harness.Schools.AddInitiationSchoolAsync(second)).IsError);

            second.Name = "Tholang Initiation School";

            var response = await harness.Schools.UpdateInitiationSchoolAsync(second);

            Assert.True(response.IsError);
            Assert.Contains("already exists", response.Message);
        }

        /// <summary>An edit cannot blank a school's name.</summary>
        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("   ")]
        public async Task An_edit_cannot_blank_a_schools_name(string name)
        {
            using var harness = AHarness();

            var school = ASchool(VillageId);
            Assert.False((await harness.Schools.AddInitiationSchoolAsync(school)).IsError);

            school.Name = name;

            var response = await harness.Schools.UpdateInitiationSchoolAsync(school);

            Assert.True(response.IsError);
            Assert.Contains("needs a name", response.Message);
            Assert.Equal("Tholang Initiation School", Stored(harness, school.Id).Name);
        }

        /// <summary>
        /// An edit naming a village this user cannot see is refused by the edit, and says which
        /// field is wrong.
        /// </summary>
        /// <remarks>
        /// The message is asserted rather than only the failure: without the check the council
        /// would be re-derived from the new village and refused at the save instead, which
        /// writes nothing either but tells the clerk "an error occurred".
        /// </remarks>
        [Fact]
        public async Task An_edit_cannot_move_a_school_to_another_councils_village()
        {
            using var harness = AHarness();

            var school = ASchool(VillageId);
            Assert.False((await harness.Schools.AddInitiationSchoolAsync(school)).IsError);

            harness.ConfineTo(CouncilId);

            school.VillageId = OtherVillageId;

            var response = await harness.Schools.UpdateInitiationSchoolAsync(school);

            Assert.True(response.IsError);
            Assert.Contains("That village could not be found", response.Message);
            Assert.Equal(VillageId, Stored(harness, school.Id).VillageId);
        }

        /// <summary>
        /// An edit naming a village that does not exist at all is refused by the edit, which is
        /// the only thing that can refuse it.
        /// </summary>
        [Fact]
        public async Task An_edit_naming_a_village_that_does_not_exist_is_refused()
        {
            using var harness = AHarness();

            var school = ASchool(VillageId);
            Assert.False((await harness.Schools.AddInitiationSchoolAsync(school)).IsError);

            school.VillageId = Guid.NewGuid();

            var response = await harness.Schools.UpdateInitiationSchoolAsync(school);

            Assert.True(response.IsError);
            Assert.Contains("That village could not be found", response.Message);
            Assert.Equal(VillageId, Stored(harness, school.Id).VillageId);
        }

        /// <summary>An edit cannot set a negative registration fee.</summary>
        [Fact]
        public async Task An_edit_cannot_set_a_negative_registration_fee()
        {
            using var harness = AHarness();

            var school = ASchool(VillageId);
            Assert.False((await harness.Schools.AddInitiationSchoolAsync(school)).IsError);

            school.RegistrationFee = -5m;

            var response = await harness.Schools.UpdateInitiationSchoolAsync(school);

            Assert.True(response.IsError);
            Assert.Contains("cannot be negative", response.Message);
            Assert.Equal(350m, Stored(harness, school.Id).RegistrationFee);
        }

        /// <summary>An edit cannot end the operating period before it begins.</summary>
        [Fact]
        public async Task An_edit_cannot_end_the_operating_period_before_it_begins()
        {
            using var harness = AHarness();

            var school = ASchool(VillageId);
            Assert.False((await harness.Schools.AddInitiationSchoolAsync(school)).IsError);

            school.OperatingFrom = new DateTime(2027, 8, 1);
            school.OperatingTo = new DateTime(2027, 7, 1);

            var response = await harness.Schools.UpdateInitiationSchoolAsync(school);

            Assert.True(response.IsError);
            Assert.Contains("cannot end before it begins", response.Message);
            Assert.Equal(new DateTime(2026, 6, 1), Stored(harness, school.Id).OperatingFrom);
        }

        /// <summary>An edit of a school that is not there is refused, not thrown.</summary>
        [Fact]
        public async Task An_edit_of_an_unknown_school_is_refused()
        {
            using var harness = AHarness();

            var school = ASchool(VillageId);
            school.Id = Guid.NewGuid();

            var response = await harness.Schools.UpdateInitiationSchoolAsync(school);

            Assert.True(response.IsError);
            Assert.Contains("could not be found", response.Message);
        }

        #endregion

        #region Approving one

        /// <summary>An approval status the enum does not define is refused.</summary>
        [Fact]
        public async Task An_approval_status_the_enum_does_not_define_is_refused()
        {
            using var harness = AHarness();

            var school = ASchool(VillageId);
            Assert.False((await harness.Schools.AddInitiationSchoolAsync(school)).IsError);

            var response = await harness.Schools.SetSchoolStatusAsync(
                school.Id,
                (eInitiationStatus)9999,
                "Because.");

            Assert.True(response.IsError);
            Assert.Contains("not an approval status", response.Message);
            Assert.Equal(eInitiationStatus.Pending, Stored(harness, school.Id).Status);
        }

        /// <summary>
        /// A school is not turned down or suspended without a reason, because the school is
        /// told what the remarks say and has to be able to act on them.
        /// </summary>
        [Theory]
        [InlineData(eInitiationStatus.Rejected)]
        [InlineData(eInitiationStatus.Suspended)]
        public async Task A_refusal_without_a_reason_is_refused(eInitiationStatus status)
        {
            using var harness = AHarness();

            var school = ASchool(VillageId);
            Assert.False((await harness.Schools.AddInitiationSchoolAsync(school)).IsError);

            var response = await harness.Schools.SetSchoolStatusAsync(school.Id, status, "   ");

            Assert.True(response.IsError);
            Assert.Contains("Give a reason", response.Message);
            Assert.Equal(eInitiationStatus.Pending, Stored(harness, school.Id).Status);
        }

        /// <summary>A refusal with a reason records both.</summary>
        [Fact]
        public async Task A_refusal_with_a_reason_is_recorded()
        {
            using var harness = AHarness();

            var school = ASchool(VillageId);
            Assert.False((await harness.Schools.AddInitiationSchoolAsync(school)).IsError);

            Assert.False((await harness.Schools.SetSchoolStatusAsync(
                school.Id,
                eInitiationStatus.Rejected,
                "  The lead instructor is not accredited.  ")).IsError);

            var stored = Stored(harness, school.Id);

            Assert.Equal(eInitiationStatus.Rejected, stored.Status);
            Assert.Equal("The lead instructor is not accredited.", stored.AdminRemarks);
            Assert.Null(stored.DateApproved);
        }

        /// <summary>
        /// A school with no permit on file cannot be approved, because the permit is the thing
        /// being approved.
        /// </summary>
        [Fact]
        public async Task A_school_with_no_permit_cannot_be_approved()
        {
            using var harness = AHarness();

            var school = ASchool(VillageId);
            school.FilePath = null;

            Assert.False((await harness.Schools.AddInitiationSchoolAsync(school)).IsError);

            var response = await harness.Schools.SetSchoolStatusAsync(
                school.Id,
                eInitiationStatus.Approved,
                null);

            Assert.True(response.IsError);
            Assert.Contains("holds no permit", response.Message);
            Assert.Equal(eInitiationStatus.Pending, Stored(harness, school.Id).Status);
        }

        /// <summary>
        /// An approval against a permit on file is recorded, and dated here and nowhere else.
        /// </summary>
        [Fact]
        public async Task An_approval_against_a_permit_is_dated_on_approval()
        {
            using var harness = AHarness();

            var school = ASchool(VillageId);
            school.FilePath = "permit.pdf";

            Assert.False((await harness.Schools.AddInitiationSchoolAsync(school)).IsError);

            Assert.False((await harness.Schools.SetSchoolStatusAsync(
                school.Id,
                eInitiationStatus.Approved,
                null)).IsError);

            var stored = Stored(harness, school.Id);

            Assert.Equal(eInitiationStatus.Approved, stored.Status);
            Assert.NotNull(stored.DateApproved);
            Assert.True(stored.DateApproved >= stored.DateRegistered);
        }

        /// <summary>
        /// A school already approved keeps the date it was approved on.
        /// </summary>
        /// <remarks>
        /// Pressing approve a second time is not a second approval. Re-dating it would move the
        /// day from which the school may operate - the date a municipality asked to confirm a
        /// permit reads - without anybody deciding anything. Found by approving a school twice
        /// over HTTP against a school the seed had already approved.
        /// </remarks>
        [Fact]
        public async Task Approving_a_school_twice_keeps_the_first_approval_date()
        {
            using var harness = AHarness();

            var school = await AnApprovedSchoolAsync(harness);
            var firstTime = Stored(harness, school.Id).DateApproved;

            Assert.NotNull(firstTime);

            Assert.False((await harness.Schools.SetSchoolStatusAsync(
                school.Id,
                eInitiationStatus.Approved,
                "Checked again at the municipality's request.")).IsError);

            var stored = Stored(harness, school.Id);

            Assert.Equal(firstTime, stored.DateApproved);
            Assert.Equal("Checked again at the municipality's request.", stored.AdminRemarks);
        }

        /// <summary>
        /// A school approved again after a suspension is dated afresh, because the date it may
        /// operate from really has moved.
        /// </summary>
        [Fact]
        public async Task Approving_a_school_again_after_a_suspension_dates_it_afresh()
        {
            using var harness = AHarness();

            var school = await AnApprovedSchoolAsync(harness);

            Assert.False((await harness.Schools.SetSchoolStatusAsync(
                school.Id,
                eInitiationStatus.Suspended,
                "Suspended pending an inquiry.")).IsError);

            Assert.Null(Stored(harness, school.Id).DateApproved);

            Assert.False((await harness.Schools.SetSchoolStatusAsync(
                school.Id,
                eInitiationStatus.Approved,
                "The inquiry found nothing.")).IsError);

            Assert.NotNull(Stored(harness, school.Id).DateApproved);
        }

        /// <summary>
        /// Moving a school off Approved clears the approval date, so a suspended school does
        /// not read as one that may operate.
        /// </summary>
        [Fact]
        public async Task Suspending_an_approved_school_clears_the_approval_date()
        {
            using var harness = AHarness();

            var school = ASchool(VillageId);
            school.FilePath = "permit.pdf";

            Assert.False((await harness.Schools.AddInitiationSchoolAsync(school)).IsError);
            Assert.False((await harness.Schools.SetSchoolStatusAsync(
                school.Id,
                eInitiationStatus.Approved,
                null)).IsError);

            Assert.False((await harness.Schools.SetSchoolStatusAsync(
                school.Id,
                eInitiationStatus.Suspended,
                "A death was reported at the school.")).IsError);

            var stored = Stored(harness, school.Id);

            Assert.Equal(eInitiationStatus.Suspended, stored.Status);
            Assert.Null(stored.DateApproved);
        }

        /// <summary>A withdrawn school's approval cannot be changed.</summary>
        [Fact]
        public async Task A_withdrawn_schools_approval_cannot_be_changed()
        {
            using var harness = AHarness();

            var school = ASchool(VillageId);
            school.FilePath = "permit.pdf";

            Assert.False((await harness.Schools.AddInitiationSchoolAsync(school)).IsError);
            Assert.False((await harness.Schools.DeleteInitiationSchoolAsync(school)).IsError);

            var response = await harness.Schools.SetSchoolStatusAsync(
                school.Id,
                eInitiationStatus.Approved,
                null);

            Assert.True(response.IsError);
            Assert.Contains("has been withdrawn", response.Message);
        }

        /// <summary>An approval of a school that is not there is refused.</summary>
        [Fact]
        public async Task An_approval_of_an_unknown_school_is_refused()
        {
            using var harness = AHarness();

            var response = await harness.Schools.SetSchoolStatusAsync(
                Guid.NewGuid(),
                eInitiationStatus.Approved,
                null);

            Assert.True(response.IsError);
            Assert.Contains("could not be found", response.Message);
        }

        /// <summary>An approval records who gave it.</summary>
        [Fact]
        public async Task An_approval_records_who_gave_it()
        {
            using var harness = AHarness("naledi@council.test");

            var school = ASchool(VillageId);
            school.FilePath = "permit.pdf";

            Assert.False((await harness.Schools.AddInitiationSchoolAsync(school)).IsError);
            Assert.False((await harness.Schools.SetSchoolStatusAsync(
                school.Id,
                eInitiationStatus.Approved,
                null)).IsError);

            Assert.Equal("naledi@council.test", Stored(harness, school.Id).ModifiedBy);
        }

        #endregion

        #region Withdrawing one

        /// <summary>
        /// Withdrawing a school actually withdraws it.
        /// </summary>
        /// <remarks>
        /// <c>Repository.DeleteEntityAsync</c> takes the soft-delete branch here and its
        /// assignment reads <c>//entity.IsActive = false;</c>, so the old call reported success
        /// and the school was back on the next page load.
        /// </remarks>
        [Fact]
        public async Task Withdrawing_a_school_closes_the_record_and_suspends_it()
        {
            using var harness = AHarness();

            var school = ASchool(VillageId);
            Assert.False((await harness.Schools.AddInitiationSchoolAsync(school)).IsError);

            Assert.False((await harness.Schools.DeleteInitiationSchoolAsync(school)).IsError);

            var stored = Stored(harness, school.Id);

            Assert.False(stored.IsActive);
            Assert.Equal(eInitiationStatus.Suspended, stored.Status);
        }

        /// <summary>A school already withdrawn is not withdrawn twice.</summary>
        [Fact]
        public async Task Withdrawing_a_school_twice_is_refused()
        {
            using var harness = AHarness();

            var school = ASchool(VillageId);
            Assert.False((await harness.Schools.AddInitiationSchoolAsync(school)).IsError);
            Assert.False((await harness.Schools.DeleteInitiationSchoolAsync(school)).IsError);

            var response = await harness.Schools.DeleteInitiationSchoolAsync(school);

            Assert.True(response.IsError);
            Assert.Contains("already been withdrawn", response.Message);
        }

        /// <summary>
        /// A school holding initiates whose initiation is not closed off is not withdrawn out
        /// from under them.
        /// </summary>
        [Fact]
        public async Task A_school_holding_open_initiates_cannot_be_withdrawn()
        {
            using var harness = AHarness();

            var school = await AnApprovedSchoolAsync(harness);
            await AnInitiateAtAsync(harness, school.Id);

            var response = await harness.Schools.DeleteInitiationSchoolAsync(school);

            Assert.True(response.IsError);
            Assert.Contains("initiates whose initiation is not closed off", response.Message);
            Assert.True(Stored(harness, school.Id).IsActive);
        }

        /// <summary>
        /// Once the initiates' outcomes are recorded, the school can be withdrawn.
        /// </summary>
        [Fact]
        public async Task A_school_whose_initiates_are_closed_off_can_be_withdrawn()
        {
            using var harness = AHarness();

            var school = await AnApprovedSchoolAsync(harness);
            var initiate = await AnInitiateAtAsync(harness, school.Id);

            Assert.False((await harness.Initiates.SetInitiateOutcomeAsync(
                initiate.Id,
                eInitiationOutcomes.Successful,
                null)).IsError);

            Assert.False((await harness.Schools.DeleteInitiationSchoolAsync(school)).IsError);
            Assert.False(Stored(harness, school.Id).IsActive);
        }

        #endregion

        #region What a picker offers, and what a permit link answers

        /// <summary>
        /// Only an approved school is offered for placement, because only an approved school
        /// may take initiates.
        /// </summary>
        [Fact]
        public async Task Only_an_approved_school_is_offered_for_placement()
        {
            using var harness = AHarness();

            var approved = await AnApprovedSchoolAsync(harness, "Tholang Initiation School");

            var pending = ASchool(VillageId, "Pending Initiation School");
            Assert.False((await harness.Schools.AddInitiationSchoolAsync(pending)).IsError);

            var withdrawn = ASchool(VillageId, "Withdrawn Initiation School");
            withdrawn.FilePath = "permit.pdf";
            Assert.False((await harness.Schools.AddInitiationSchoolAsync(withdrawn)).IsError);
            Assert.False((await harness.Schools.SetSchoolStatusAsync(
                withdrawn.Id,
                eInitiationStatus.Approved,
                null)).IsError);
            Assert.False((await harness.Schools.DeleteInitiationSchoolAsync(withdrawn)).IsError);

            var offered = (await harness.Schools.GetInitiationSchoolsForSelectAsync())
                .Select(s => s.Id)
                .ToList();

            Assert.Contains(approved.Id, offered);
            Assert.DoesNotContain(pending.Id, offered);
            Assert.DoesNotContain(withdrawn.Id, offered);
        }

        /// <summary>
        /// A permit is asked for by identifier and answered through the school, so a clerk of
        /// another council is answered nothing.
        /// </summary>
        /// <remarks>
        /// The controller used to take the stored path from the query string and hand it to
        /// <c>File()</c>, so any authenticated user could ask for any file the process could
        /// read. The path is gone from the view model and the query string both.
        /// </remarks>
        [Fact]
        public async Task A_permit_is_answered_for_its_own_council_and_no_other()
        {
            using var harness = AHarness();

            var school = ASchool(OtherVillageId, "Elsewhere Initiation School");
            school.FilePath = "elsewhere-permit.pdf";

            Assert.False((await harness.Schools.AddInitiationSchoolAsync(school)).IsError);

            var permitId = Permits(harness, school.Id).Single().Id;

            harness.ConfineTo(OtherCouncilId);
            Assert.Equal(
                "elsewhere-permit.pdf",
                await harness.Schools.GetPermitStoredNameAsync(permitId));

            harness.ConfineTo(CouncilId);
            Assert.Null(await harness.Schools.GetPermitStoredNameAsync(permitId));
        }

        /// <summary>An empty identifier is answered nothing, not queried for.</summary>
        [Fact]
        public async Task An_empty_permit_identifier_is_answered_nothing()
        {
            using var harness = AHarness();

            Assert.Null(await harness.Schools.GetPermitStoredNameAsync(Guid.Empty));
        }

        #endregion

        #region Helpers

        /// <summary>Two councils, a village in each, and the school register empty.</summary>
        /// <param name="signedInUser">The user the audit columns should record.</param>
        internal static ServiceHarness AHarness(string signedInUser = "clerk@council.test")
        {
            var harness = new ServiceHarness(signedInUser);

            harness.GivenAMunicipality();
            harness.GivenACouncil(CouncilId, "Bakoena Traditional Council");
            harness.GivenACouncil(OtherCouncilId, "Batlokoa Traditional Council");
            harness.GivenAVillage(VillageId, "Tholang", CouncilId);
            harness.GivenAVillage(OtherVillageId, "Elsewhere", OtherCouncilId);

            return harness;
        }

        /// <summary>
        /// A school with the fields registration requires, and a permit uploaded.
        /// </summary>
        /// <param name="villageId">The village it operates in.</param>
        /// <param name="name">The school's name.</param>
        internal static InitiationSchoolViewModel ASchool(
            Guid villageId,
            string name = "Tholang Initiation School")
            => new()
            {
                Id = Guid.NewGuid(),
                Name = name,
                VillageId = villageId,
                LeadInstructorName = "Ntate Letsie",
                OperatingFrom = new DateTime(2026, 6, 1),
                OperatingTo = new DateTime(2026, 7, 10),
                PracticeNumber = null,
                RegistrationFee = 350m,
                Email = $"{name.Split(' ')[0].ToLowerInvariant()}@schools.test",
                PhoneNumber = "0820000000",
                FilePath = "permit.pdf",
            };

        /// <summary>Registers a school and approves it against its permit.</summary>
        /// <param name="harness">The harness.</param>
        /// <param name="name">The school's name.</param>
        internal static async Task<InitiationSchoolViewModel> AnApprovedSchoolAsync(
            ServiceHarness harness,
            string name = "Tholang Initiation School")
        {
            var school = ASchool(VillageId, name);
            school.FilePath = "permit.pdf";

            Assert.False((await harness.Schools.AddInitiationSchoolAsync(school)).IsError);
            Assert.False((await harness.Schools.SetSchoolStatusAsync(
                school.Id,
                eInitiationStatus.Approved,
                null)).IsError);

            return school;
        }

        /// <summary>
        /// Registers a resident of the council as an initiate placed at this school.
        /// </summary>
        /// <param name="harness">The harness.</param>
        /// <param name="schoolId">The school he is placed at.</param>
        private static async Task<CircumcisionInitiateViewModel> AnInitiateAtAsync(
            ServiceHarness harness,
            Guid schoolId)
        {
            var memberId = Guid.NewGuid();

            harness.GivenACommunityMember(
                memberId,
                "Teboho",
                "Mofokeng",
                "0001015800085",
                VillageId,
                dateOfBirth: DateTime.UtcNow.Date.AddYears(-20));

            var initiate = new CircumcisionInitiateViewModel
            {
                CommunityMemberId = memberId,
                InitiationSchoolId = schoolId,
                InitiationStartDate = new DateTime(2026, 6, 10),
                InitiationEndDate = new DateTime(2026, 7, 5),
            };

            Assert.False((await harness.Initiates.AddCircumcisionInitiateAsync(initiate)).IsError);

            return initiate;
        }

        /// <summary>Reads a school back past both filters.</summary>
        /// <param name="harness">The harness.</param>
        /// <param name="id">The school.</param>
        private static InitiationSchool Stored(ServiceHarness harness, Guid id)
            => harness.Context.InitiationSchools.IgnoreQueryFilters().AsNoTracking()
                .Single(s => s.Id == id);

        /// <summary>Reads a school's permit documents past both filters.</summary>
        /// <param name="harness">The harness.</param>
        /// <param name="schoolId">The school.</param>
        private static System.Collections.Generic.List<Domain.Entities.InitiationSchoolPermitDocument>
            Permits(ServiceHarness harness, Guid schoolId)
            => harness.Context.Set<Domain.Entities.InitiationSchoolPermitDocument>()
                .IgnoreQueryFilters()
                .AsNoTracking()
                .Where(d => d.InitiationSchoolId == schoolId)
                .ToList();

        #endregion
    }
}
