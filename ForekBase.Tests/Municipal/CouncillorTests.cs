// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Purpose:         Tests for the councillor record - Module 04 Phase A.

#region Usings
using ForekBase.Domain.Entities.Enums;
using ForekBase.Domain.Entities.ViewModels;
using ForekBase.Tests.Infrastructure;
using Microsoft.EntityFrameworkCore;
using System;
using System.Linq;
using System.Threading.Tasks;
#endregion

namespace ForekBase.Tests.Municipal
{
    /// <summary>
    /// Registering, listing, searching and correcting a councillor.
    /// </summary>
    /// <remarks>
    /// Covers requirements 1, 3, 4, 20, 22, 49, 50, 51, 56 and 57.
    /// </remarks>
    public class CouncillorTests
    {
        // Two structurally valid South African ID numbers, used throughout.
        private const string ValidId = "8001015009087";
        private const string OtherValidId = "9202204720083";

        private static readonly Guid TheChief = Guid.Parse("33333333-3333-3333-3333-333333333333");
        private static readonly Guid TheCouncil = Guid.Parse("55555555-5555-5555-5555-555555555555");
        private static readonly Guid WardOne = Guid.Parse("77777777-7777-7777-7777-777777777771");
        private static readonly Guid WardTwo = Guid.Parse("77777777-7777-7777-7777-777777777772");

        /// <summary>
        /// A municipality with two wards, a council, and both wards declared for it.
        /// </summary>
        /// <remarks>
        /// The declaration is part of the fixture because councillors are shared across
        /// councils now: what a council sees is decided by the municipal wards it has
        /// declared, so without one nothing is visible. That is the behaviour, not a quirk of
        /// the harness - there is a test below for exactly the undeclared case.
        /// </remarks>
        private static ServiceHarness AHarness(string signedInUser = "clerk@council.test", bool declareWards = true)
        {
            var harness = new ServiceHarness(signedInUser);

            harness.GivenAMunicipality();
            harness.GivenAChief(TheChief, "Mofokeng");
            harness.GivenACouncil(TheCouncil, "Bakoena", TheChief);
            harness.GivenAWard(WardOne, 1, ServiceHarness.MunicipalityId);
            harness.GivenAWard(WardTwo, 2, ServiceHarness.MunicipalityId);

            if (declareWards)
            {
                harness.CouncilWards.DeclareAsync(TheCouncil, WardOne).GetAwaiter().GetResult();
                harness.CouncilWards.DeclareAsync(TheCouncil, WardTwo).GetAwaiter().GetResult();
            }

            return harness;
        }

        private static CouncillorViewModel ACouncillor(
            string fullName = "Nomsa",
            string lastName = "Dlamini",
            string idNumber = ValidId,
            eCouncillorType type = eCouncillorType.WardCouncillor,
            Guid? wardId = null) => new()
            {
                Title = eTitle.Ms,
                FullName = fullName,
                LastName = lastName,
                IdNumber = idNumber,
                Gender = eGender.Female,
                Race = eSouthAfricanRace.BlackAfrican,
                CouncillorType = type,

                // A ward councillor must hold a ward and a PR councillor must not, so the
                // default follows the type rather than being set blindly.
                WardId = type == eCouncillorType.WardCouncillor ? wardId ?? WardOne : null,
                PartyAffiliation = "Independent Party",
                ContactNumber = "0821234567",
                Email = "nomsa@example.co.za",
                MunicipalityId = ServiceHarness.MunicipalityId,
                TermStartDate = new DateTime(2021, 11, 1),
                AppointmentStatus = eAppointmentStatus.Active,
            };

        private static Domain.Entities.Councillor Reload(ServiceHarness harness, string idNumber)
            => harness.Context.Councillor.AsNoTracking().Single(c => c.IdNumber == idNumber);

        #region Registering

        [Fact]
        public async Task A_valid_councillor_is_registered()
        {
            using var harness = AHarness();

            var result = await harness.Councillors.AddCouncillorAsync(ACouncillor());

            Assert.False(result.IsError, result.Message);

            var stored = Reload(harness, ValidId);

            Assert.Equal("Dlamini", stored.LastName);
            Assert.Equal(ServiceHarness.MunicipalityId, stored.MunicipalityId);
            Assert.True(stored.IsActive);
        }

        /// <summary>
        /// A councillor escaped the South African ID check entirely, while chiefs and headmen
        /// did not - the same PersonValidation helper serves all three now.
        /// </summary>
        [Fact]
        public async Task An_id_number_that_is_not_a_valid_south_african_id_is_refused()
        {
            using var harness = AHarness();

            var result = await harness.Councillors.AddCouncillorAsync(ACouncillor(idNumber: "1234567890123"));

            Assert.True(result.IsError);
            Assert.Contains("South African ID", result.Message);
        }

        [Fact]
        public async Task A_passport_number_is_accepted_for_a_foreign_national()
        {
            using var harness = AHarness();

            var model = ACouncillor(idNumber: "A01234567");
            model.IsForeignNational = true;

            var result = await harness.Councillors.AddCouncillorAsync(model);

            Assert.False(result.IsError, result.Message);
        }

        [Fact]
        public async Task A_councillor_without_a_municipality_is_refused()
        {
            using var harness = AHarness();

            var model = ACouncillor();
            model.MunicipalityId = Guid.Empty;

            var result = await harness.Councillors.AddCouncillorAsync(model);

            Assert.True(result.IsError);
            Assert.Contains("municipality must be selected", result.Message);
        }

        [Fact]
        public async Task A_councillor_naming_a_municipality_that_does_not_exist_is_refused()
        {
            using var harness = AHarness();

            var model = ACouncillor();
            model.MunicipalityId = Guid.NewGuid();

            var result = await harness.Councillors.AddCouncillorAsync(model);

            Assert.True(result.IsError);
            Assert.Contains("could not be found", result.Message);
        }

        /// <summary>Nothing checked the term dates against each other.</summary>
        [Fact]
        public async Task A_term_cannot_end_before_it_starts()
        {
            using var harness = AHarness();

            var model = ACouncillor();
            model.TermStartDate = new DateTime(2021, 11, 1);
            model.TermEndDate = new DateTime(2020, 11, 1);

            var result = await harness.Councillors.AddCouncillorAsync(model);

            Assert.True(result.IsError);
            Assert.Contains("cannot end before it starts", result.Message);
        }

        [Fact]
        public async Task A_councillor_without_a_term_start_is_refused()
        {
            using var harness = AHarness();

            var model = ACouncillor();
            model.TermStartDate = default;

            var result = await harness.Councillors.AddCouncillorAsync(model);

            Assert.True(result.IsError);
            Assert.Contains("term start date is required", result.Message);
        }

        [Fact]
        public async Task The_signed_in_user_is_recorded_on_the_audit_columns()
        {
            using var harness = AHarness("thabo@council.test");

            await harness.Councillors.AddCouncillorAsync(ACouncillor());

            var stored = Reload(harness, ValidId);

            Assert.Equal("thabo@council.test", stored.CreatedBy);
            Assert.Equal("thabo@council.test", stored.ModifiedBy);
        }

        /// <summary>
        /// The service assigned Municipality straight from the posted view model, and
        /// municipalities are shared by every council in the system.
        /// </summary>
        [Fact]
        public async Task A_posted_municipality_entity_cannot_create_one_through_a_councillor()
        {
            using var harness = AHarness();

            var model = ACouncillor();
            model.Municipality = new Domain.Entities.Municipality
            {
                Id = Guid.NewGuid(),
                Name = "Injected",
                Code = "XX999",
            };

            await harness.Councillors.AddCouncillorAsync(model);

            Assert.False(harness.Context.Municipalities.Any(m => m.Name == "Injected"));
        }

        /// <summary>
        /// Registration took <c>AppointmentStatus</c> from the form and hardcoded
        /// <c>IsActive = true</c>, so a councillor could be registered with a standing that
        /// had already ended and still count as serving. The same defect was in
        /// <c>ChiefService</c>.
        /// </summary>
        /// <param name="status">A standing that ends the term of office.</param>
        [Theory]
        [InlineData(eAppointmentStatus.Retired)]
        [InlineData(eAppointmentStatus.Resigned)]
        [InlineData(eAppointmentStatus.Deceased)]
        [InlineData(eAppointmentStatus.Dismissed)]
        [InlineData(eAppointmentStatus.TermExpired)]
        public async Task A_councillor_registered_with_a_standing_that_has_ended_is_not_serving(
            eAppointmentStatus status)
        {
            using var harness = AHarness();

            var result = await harness.Councillors.AddCouncillorAsync(
                ACouncillor() with { AppointmentStatus = status });

            Assert.False(result.IsError, result.Message);

            var stored = Reload(harness, ValidId);

            Assert.Equal(status, stored.AppointmentStatus);
            Assert.False(stored.IsActive);
        }

        /// <summary>
        /// The other half of the rule, so the fix cannot be "always false" and still pass.
        /// </summary>
        /// <param name="status">A standing that leaves the term in place.</param>
        [Theory]
        [InlineData(eAppointmentStatus.Active)]
        [InlineData(eAppointmentStatus.Acting)]
        [InlineData(eAppointmentStatus.Suspended)]
        public async Task A_councillor_whose_term_stands_is_serving(eAppointmentStatus status)
        {
            using var harness = AHarness();

            var result = await harness.Councillors.AddCouncillorAsync(
                ACouncillor() with { AppointmentStatus = status });

            Assert.False(result.IsError, result.Message);
            Assert.True(Reload(harness, ValidId).IsActive);
        }

        /// <summary>
        /// The consequence that made this worth fixing rather than noting. The ward assignment
        /// written at registration is substantive and open-ended, and the ward's occupancy
        /// index is filtered on exactly that - so a councillor captured as resigned for the
        /// historical record held the ward against the person actually serving it, and the
        /// refusal arrived when the real councillor was registered rather than at the bad row.
        /// </summary>
        [Fact]
        public async Task A_departed_councillor_does_not_hold_the_ward_against_the_serving_one()
        {
            using var harness = AHarness();

            var departed = await harness.Councillors.AddCouncillorAsync(
                ACouncillor(wardId: WardOne) with { AppointmentStatus = eAppointmentStatus.Resigned });

            Assert.False(departed.IsError, departed.Message);

            // No ward was taken, so there is nothing to collide with.
            Assert.Empty(harness.Context.CouncillorWards.AsNoTracking()
                .Where(a => a.WardId == WardOne && a.EndedOn == null && a.IsSubstantive));

            var serving = await harness.Councillors.AddCouncillorAsync(
                ACouncillor("Lebo", "Khumalo", OtherValidId, wardId: WardOne));

            Assert.False(serving.IsError, serving.Message);

            var held = harness.Context.CouncillorWards.AsNoTracking()
                .Single(a => a.WardId == WardOne && a.EndedOn == null && a.IsSubstantive);

            Assert.Equal(Reload(harness, OtherValidId).Id, held.CouncillorId);
        }

        #endregion

        #region Duplicates

        [Fact]
        public async Task A_second_active_councillor_with_the_same_id_number_is_refused()
        {
            using var harness = AHarness();

            await harness.Councillors.AddCouncillorAsync(ACouncillor());

            // On the other ward, so the ID number is what refuses this rather than the
            // one-substantive-councillor-per-ward rule.
            var result = await harness.Councillors.AddCouncillorAsync(
                ACouncillor(fullName: "Sipho", lastName: "Radebe", wardId: WardTwo));

            Assert.True(result.IsError);
            Assert.Contains("already registered", result.Message);
        }

        /// <summary>
        /// The requirement is to prevent duplicate <i>active</i> records, not to forbid a
        /// second term - so the index is filtered, and a retired councillor's ID number is
        /// free again.
        /// </summary>
        [Fact]
        public async Task The_same_person_may_be_registered_again_once_the_earlier_record_is_closed()
        {
            using var harness = AHarness();

            await harness.Councillors.AddCouncillorAsync(ACouncillor());

            harness.GivenTheRecordIsClosed<Domain.Entities.Councillor>(Reload(harness, ValidId).Id);

            // On the other ward: closing a councillor record does not yet end their ward
            // assignment, so ward one is still held. Freeing the ward when a councillor
            // leaves office is Phase C, with the status changes - recorded in the audit.
            var result = await harness.Councillors.AddCouncillorAsync(
                ACouncillor(fullName: "Nomsa", lastName: "Dlamini", wardId: WardTwo));

            Assert.False(result.IsError, result.Message);
            Assert.Equal(2, harness.Context.Councillor.Count(c => c.IdNumber == ValidId));
        }

        /// <summary>The index behind the service's read, which two requests can both pass.</summary>
        [Fact]
        public async Task The_database_itself_refuses_a_second_active_councillor_with_the_same_id()
        {
            using var harness = AHarness();

            await harness.Councillors.AddCouncillorAsync(ACouncillor());

            harness.Context.Add(new Domain.Entities.Councillor
            {
                FullName = "Sipho",
                LastName = "Radebe",
                IdNumber = ValidId,
                MunicipalityId = ServiceHarness.MunicipalityId,
                TermStartDate = new DateTime(2021, 11, 1),
                IsActive = true,
            });

            await Assert.ThrowsAnyAsync<DbUpdateException>(() => harness.Context.SaveChangesAsync());
        }

        #endregion

        #region Listing, searching and filtering

        /// <summary>
        /// This was `throw new NotImplementedException()`, so a councillor could not be seen
        /// once registered.
        /// </summary>
        [Fact]
        public async Task Councillors_can_be_listed_at_all()
        {
            using var harness = AHarness();

            await harness.Councillors.AddCouncillorAsync(ACouncillor());

            var listed = await harness.Councillors.GetAllCouncillorsAsync();

            Assert.Single(listed);
            Assert.Equal("Maluti-a-Phofung", listed.Single().MunicipalityName);
            Assert.Null(listed.Single().Municipality);
        }

        [Theory]
        [InlineData("Dlamini")]
        [InlineData("Nomsa")]
        [InlineData("8001015009087")]
        [InlineData("Independent")]
        public async Task Search_matches_name_surname_id_number_and_party(string term)
        {
            using var harness = AHarness();

            await harness.Councillors.AddCouncillorAsync(ACouncillor());

            Assert.Single(await harness.Councillors.GetAllCouncillorsAsync(search: term));
        }

        [Fact]
        public async Task Search_that_matches_nothing_returns_nothing()
        {
            using var harness = AHarness();

            await harness.Councillors.AddCouncillorAsync(ACouncillor());

            Assert.Empty(await harness.Councillors.GetAllCouncillorsAsync(search: "Mokoena"));
        }

        [Fact]
        public async Task Councillors_can_be_filtered_by_type()
        {
            using var harness = AHarness();

            await harness.Councillors.AddCouncillorAsync(ACouncillor());
            var second = await harness.Councillors.AddCouncillorAsync(ACouncillor(
                fullName: "Sipho", lastName: "Radebe", idNumber: OtherValidId, type: eCouncillorType.PRCouncillor));

            // Asserted, so that a test ID number that turns out not to be structurally
            // valid shows up as what it is rather than as a filter returning nothing.
            Assert.False(second.IsError, second.Message);

            Assert.Single(await harness.Councillors.GetAllCouncillorsAsync(councillorType: eCouncillorType.PRCouncillor));
            Assert.Single(await harness.Councillors.GetAllCouncillorsAsync(councillorType: eCouncillorType.WardCouncillor));
        }

        [Fact]
        public async Task Councillors_can_be_filtered_by_municipality()
        {
            using var harness = AHarness();

            await harness.Councillors.AddCouncillorAsync(ACouncillor());

            Assert.Single(await harness.Councillors.GetAllCouncillorsAsync(municipalityId: ServiceHarness.MunicipalityId));
            Assert.Empty(await harness.Councillors.GetAllCouncillorsAsync(municipalityId: Guid.NewGuid()));
        }

        [Fact]
        public async Task Councillors_can_be_filtered_by_appointment_status()
        {
            using var harness = AHarness();

            await harness.Councillors.AddCouncillorAsync(ACouncillor());

            Assert.Single(await harness.Councillors.GetAllCouncillorsAsync(appointmentStatus: eAppointmentStatus.Active));
            Assert.Empty(await harness.Councillors.GetAllCouncillorsAsync(appointmentStatus: eAppointmentStatus.Resigned));
        }

        [Fact]
        public async Task Former_councillors_are_left_out_unless_asked_for()
        {
            using var harness = AHarness();

            await harness.Councillors.AddCouncillorAsync(ACouncillor());

            harness.GivenTheRecordIsClosed<Domain.Entities.Councillor>(Reload(harness, ValidId).Id);

            Assert.Empty(await harness.Councillors.GetAllCouncillorsAsync());
            Assert.Single(await harness.Councillors.GetAllCouncillorsAsync(includeFormer: true));
        }

        [Fact]
        public async Task A_councillor_that_does_not_exist_comes_back_null()
        {
            using var harness = AHarness();

            Assert.Null(await harness.Councillors.GetCouncillorByIdAsync(Guid.NewGuid()));
            Assert.Null(await harness.Councillors.GetCouncillorByIdAsync(Guid.Empty));
        }

        #endregion

        #region Updating

        /// <summary>
        /// There was no update method, and the view model carried no identifier to address
        /// one to.
        /// </summary>
        [Fact]
        public async Task Every_editable_field_is_actually_saved()
        {
            using var harness = AHarness();

            await harness.Councillors.AddCouncillorAsync(ACouncillor());
            var stored = Reload(harness, ValidId);

            var edit = ACouncillor(fullName: "Nomsa Grace", lastName: "Dlamini-Khumalo");
            edit.Id = stored.Id;
            edit.PartyAffiliation = "New Party";
            edit.ContactNumber = "0837654321";
            edit.Email = "grace@example.co.za";
            edit.CouncillorType = eCouncillorType.PRCouncillor;
            edit.WardId = null;
            edit.TermEndDate = new DateTime(2026, 11, 1);

            var result = await harness.Councillors.UpdateCouncillorAsync(edit);

            Assert.False(result.IsError, result.Message);

            var updated = Reload(harness, ValidId);

            Assert.Equal("Nomsa Grace", updated.FullName);
            Assert.Equal("Dlamini-Khumalo", updated.LastName);
            Assert.Equal("New Party", updated.PartyAffiliation);
            Assert.Equal("0837654321", updated.ContactNumber);
            Assert.Equal(eCouncillorType.PRCouncillor, updated.CouncillorType);
            Assert.Equal(new DateTime(2026, 11, 1), updated.TermEndDate);
            Assert.Equal("clerk@council.test", updated.ModifiedBy);
        }

        [Fact]
        public async Task An_update_cannot_take_another_active_councillors_id_number()
        {
            using var harness = AHarness();

            await harness.Councillors.AddCouncillorAsync(ACouncillor());
            var added = await harness.Councillors.AddCouncillorAsync(ACouncillor(
                fullName: "Sipho", lastName: "Radebe", idNumber: OtherValidId, wardId: WardTwo));
            Assert.False(added.IsError, added.Message);

            var second = Reload(harness, OtherValidId);

            // Keeps Sipho on his own ward, so the ID number is what refuses this rather
            // than the one-councillor-per-ward rule.
            var edit = ACouncillor(fullName: "Sipho", lastName: "Radebe", wardId: WardTwo);
            edit.Id = second.Id;

            var result = await harness.Councillors.UpdateCouncillorAsync(edit);

            Assert.True(result.IsError);
            Assert.Contains("already registered", result.Message);
        }

        [Fact]
        public async Task A_councillor_can_keep_their_own_id_number_on_an_edit()
        {
            using var harness = AHarness();

            await harness.Councillors.AddCouncillorAsync(ACouncillor());
            var stored = Reload(harness, ValidId);

            var edit = ACouncillor();
            edit.Id = stored.Id;
            edit.ContactNumber = "0840000000";

            var result = await harness.Councillors.UpdateCouncillorAsync(edit);

            Assert.False(result.IsError, result.Message);
        }

        [Fact]
        public async Task Updating_a_councillor_that_does_not_exist_is_reported_as_not_found()
        {
            using var harness = AHarness();

            var edit = ACouncillor();
            edit.Id = Guid.NewGuid();

            var result = await harness.Councillors.UpdateCouncillorAsync(edit);

            Assert.True(result.IsError);
            Assert.Contains("not found", result.Message);
        }

        [Fact]
        public async Task An_update_without_an_identifier_is_refused()
        {
            using var harness = AHarness();

            var result = await harness.Councillors.UpdateCouncillorAsync(ACouncillor());

            Assert.True(result.IsError);
            Assert.Contains("No councillor was identified", result.Message);
        }

        /// <summary>
        /// Taking a councillor out of office is a recorded event with a reason and a date -
        /// Phase C - not a dropdown on an edit form, so an edit must not move it.
        /// </summary>
        [Fact]
        public async Task An_edit_does_not_change_the_appointment_status()
        {
            using var harness = AHarness();

            await harness.Councillors.AddCouncillorAsync(ACouncillor());
            var stored = Reload(harness, ValidId);

            var edit = ACouncillor();
            edit.Id = stored.Id;
            edit.AppointmentStatus = eAppointmentStatus.Dismissed;

            await harness.Councillors.UpdateCouncillorAsync(edit);

            Assert.Equal(eAppointmentStatus.Active, Reload(harness, ValidId).AppointmentStatus);
        }

        #endregion
    }
}
