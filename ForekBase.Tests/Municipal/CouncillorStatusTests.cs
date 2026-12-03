// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Purpose:         Tests for councillor status changes and history - Module 04 Phase C.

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
    /// Changes of standing, what they do to the ward, and the history they leave behind.
    /// </summary>
    /// <remarks>
    /// Covers requirements 12, 24, 25, 26, 27, 28, 29, 30, 31 and 55.
    /// </remarks>
    public class CouncillorStatusTests
    {
        private const string ValidId = "8001015009087";
        private const string OtherValidId = "9202204720083";

        private static readonly Guid TheChief = Guid.Parse("33333333-3333-3333-3333-333333333333");
        private static readonly Guid TheCouncil = Guid.Parse("55555555-5555-5555-5555-555555555555");
        private static readonly Guid WardOne = Guid.Parse("77777777-7777-7777-7777-777777777771");

        private static ServiceHarness AHarness()
        {
            var harness = new ServiceHarness();

            harness.GivenAMunicipality();
            harness.GivenAChief(TheChief, "Mofokeng");
            harness.GivenACouncil(TheCouncil, "Bakoena", TheChief);
            harness.GivenAWard(WardOne, 1, ServiceHarness.MunicipalityId);
            harness.CouncilWards.DeclareAsync(TheCouncil, WardOne).GetAwaiter().GetResult();

            return harness;
        }

        private static CouncillorViewModel ACouncillor(
            string idNumber = ValidId,
            eCouncillorType type = eCouncillorType.WardCouncillor,
            DateTime? termEnd = null) => new()
            {
                Title = eTitle.Ms,
                FullName = "Nomsa",
                LastName = "Dlamini",
                IdNumber = idNumber,
                CouncillorType = type,
                WardId = type == eCouncillorType.WardCouncillor ? WardOne : null,
                PartyAffiliation = "First Party",
                MunicipalityId = ServiceHarness.MunicipalityId,
                TermStartDate = new DateTime(2021, 11, 1),
                TermEndDate = termEnd,
                AppointmentStatus = eAppointmentStatus.Active,
            };

        private static async Task<(ServiceHarness Harness, Guid Id)> ARegisteredCouncillorAsync(
            DateTime? termEnd = null)
        {
            var harness = AHarness();

            var result = await harness.Councillors.AddCouncillorAsync(ACouncillor(termEnd: termEnd));
            Assert.False(result.IsError, result.Message);

            return (harness, harness.Context.Councillor.AsNoTracking().Single().Id);
        }

        #region Changing standing

        [Theory]
        [InlineData(eAppointmentStatus.Resigned)]
        [InlineData(eAppointmentStatus.Dismissed)]
        [InlineData(eAppointmentStatus.Deceased)]
        [InlineData(eAppointmentStatus.Retired)]
        public async Task Leaving_office_without_a_reason_is_refused(eAppointmentStatus status)
        {
            var (harness, id) = await ARegisteredCouncillorAsync();
            using var _ = harness;

            var result = await harness.Councillors.SetStatusAsync(id, status, reason: "  ");

            Assert.True(result.IsError);
            Assert.Contains("reason is required", result.Message);
            Assert.Equal(eAppointmentStatus.Active, harness.Context.Councillor.AsNoTracking().Single().AppointmentStatus);
        }

        /// <summary>
        /// A suspended councillor still holds the office, so no reason-gate applies to the
        /// transition itself and the ward stays with them.
        /// </summary>
        [Fact]
        public async Task Suspension_does_not_require_a_reason_and_keeps_the_ward()
        {
            var (harness, id) = await ARegisteredCouncillorAsync();
            using var _ = harness;

            var result = await harness.Councillors.SetStatusAsync(id, eAppointmentStatus.Suspended, reason: null);

            Assert.False(result.IsError, result.Message);
            Assert.Null(harness.Context.CouncillorWards.AsNoTracking().Single().EndedOn);
            Assert.True(harness.Context.Councillor.AsNoTracking().Single().IsActive);
        }

        [Fact]
        public async Task A_resignation_is_recorded_with_its_reason_date_and_actor()
        {
            var (harness, id) = await ARegisteredCouncillorAsync();
            using var _ = harness;

            var result = await harness.Councillors.SetStatusAsync(
                id, eAppointmentStatus.Resigned, "Took up a post elsewhere", new DateTime(2024, 3, 1));

            Assert.False(result.IsError, result.Message);

            var change = harness.Context.CouncillorChanges.AsNoTracking()
                .Single(c => c.ChangeType == eCouncillorChangeType.Status);

            Assert.Equal("Active", change.PreviousValue);
            Assert.Equal("Resigned", change.NewValue);
            Assert.Equal("Took up a post elsewhere", change.Reason);
            Assert.Equal(new DateTime(2024, 3, 1), change.EffectiveOn);
            Assert.Equal("clerk@council.test", change.CreatedBy);
        }

        [Fact]
        public async Task Moving_to_the_standing_already_held_is_refused()
        {
            var (harness, id) = await ARegisteredCouncillorAsync();
            using var _ = harness;

            var result = await harness.Councillors.SetStatusAsync(id, eAppointmentStatus.Active, "No change");

            Assert.True(result.IsError);
            Assert.Contains("already recorded as active", result.Message);
        }

        [Fact]
        public async Task A_councillor_that_does_not_exist_is_reported_as_not_found()
        {
            var (harness, _) = await ARegisteredCouncillorAsync();
            using var __ = harness;

            var result = await harness.Councillors.SetStatusAsync(
                Guid.NewGuid(), eAppointmentStatus.Resigned, "Reason");

            Assert.True(result.IsError);
            Assert.Contains("not found", result.Message);
        }

        #endregion

        #region Vacancies - requirement 27

        /// <summary>
        /// The gap recorded at the end of Phase B: a departed councillor kept holding their
        /// ward, so nobody could be appointed to it.
        /// </summary>
        [Fact]
        public async Task Leaving_office_ends_the_ward_assignment()
        {
            var (harness, id) = await ARegisteredCouncillorAsync();
            using var _ = harness;

            await harness.Councillors.SetStatusAsync(
                id, eAppointmentStatus.Resigned, "Resigned", new DateTime(2024, 3, 1));

            var assignment = harness.Context.CouncillorWards.AsNoTracking().Single();

            Assert.Equal(new DateTime(2024, 3, 1), assignment.EndedOn);
            Assert.Equal("Resigned", assignment.EndReason);
        }

        [Fact]
        public async Task The_ward_can_then_be_filled_by_someone_else()
        {
            var (harness, id) = await ARegisteredCouncillorAsync();
            using var _ = harness;

            // Blocked while the first councillor still holds the ward.
            var blocked = await harness.Councillors.AddCouncillorAsync(ACouncillor(idNumber: OtherValidId));
            Assert.True(blocked.IsError);

            await harness.Councillors.SetStatusAsync(id, eAppointmentStatus.Resigned, "Resigned");

            var result = await harness.Councillors.AddCouncillorAsync(ACouncillor(idNumber: OtherValidId));

            Assert.False(result.IsError, result.Message);
        }

        /// <summary>
        /// A vacancy is the absence of a current substantive councillor, which is what the
        /// declared-ward listing reports.
        /// </summary>
        [Fact]
        public async Task A_vacant_ward_reports_no_current_councillors()
        {
            var (harness, id) = await ARegisteredCouncillorAsync();
            using var _ = harness;

            Assert.Equal(1, (await harness.CouncilWards.GetDeclaredWardsAsync()).Single().CurrentCouncillors);

            await harness.Councillors.SetStatusAsync(id, eAppointmentStatus.Resigned, "Resigned");

            Assert.Equal(0, (await harness.CouncilWards.GetDeclaredWardsAsync()).Single().CurrentCouncillors);
        }

        [Fact]
        public async Task A_departed_councillor_drops_out_of_the_listings_but_is_still_reachable()
        {
            var (harness, id) = await ARegisteredCouncillorAsync();
            using var _ = harness;

            await harness.Councillors.SetStatusAsync(id, eAppointmentStatus.Deceased, "Passed away");

            Assert.Empty(await harness.Councillors.GetAllCouncillorsAsync());
            Assert.Single(await harness.Councillors.GetAllCouncillorsAsync(includeFormer: true));
            Assert.NotNull(await harness.Councillors.GetCouncillorByIdAsync(id));
        }

        #endregion

        #region Term expiry - requirement 29

        /// <summary>
        /// The one status that follows from a date rather than a decision, so it is derived
        /// rather than waiting to be set.
        /// </summary>
        [Fact]
        public async Task A_term_that_has_run_out_reads_as_term_expired()
        {
            var (harness, _) = await ARegisteredCouncillorAsync(termEnd: DateTime.UtcNow.Date.AddDays(-1));
            using var __ = harness;

            var listed = (await harness.Councillors.GetAllCouncillorsAsync()).Single();

            Assert.Equal(eAppointmentStatus.TermExpired, listed.AppointmentStatus);
        }

        [Fact]
        public async Task A_term_still_running_reads_as_active()
        {
            var (harness, _) = await ARegisteredCouncillorAsync(termEnd: DateTime.UtcNow.Date.AddYears(1));
            using var __ = harness;

            Assert.Equal(eAppointmentStatus.Active, (await harness.Councillors.GetAllCouncillorsAsync()).Single().AppointmentStatus);
        }

        /// <summary>
        /// A councillor already recorded as resigned or deceased keeps that standing: it is
        /// the more specific fact, and expiry must not overwrite it.
        /// </summary>
        [Fact]
        public async Task An_expired_term_does_not_overwrite_a_recorded_departure()
        {
            var (harness, id) = await ARegisteredCouncillorAsync(termEnd: DateTime.UtcNow.Date.AddDays(-1));
            using var _ = harness;

            await harness.Councillors.SetStatusAsync(id, eAppointmentStatus.Deceased, "Passed away");

            var listed = (await harness.Councillors.GetAllCouncillorsAsync(includeFormer: true)).Single();

            Assert.Equal(eAppointmentStatus.Deceased, listed.AppointmentStatus);
        }

        #endregion

        #region Election date - requirement 12

        [Fact]
        public async Task The_election_date_is_stored_separately_from_the_term_start()
        {
            var harness = AHarness();
            using var _ = harness;

            var model = ACouncillor();
            model.ElectionDate = new DateTime(2021, 11, 1);
            model.TermStartDate = new DateTime(2021, 12, 1);

            var result = await harness.Councillors.AddCouncillorAsync(model);

            Assert.False(result.IsError, result.Message);

            var stored = harness.Context.Councillor.AsNoTracking().Single();

            Assert.Equal(new DateTime(2021, 11, 1), stored.ElectionDate);
            Assert.Equal(new DateTime(2021, 12, 1), stored.TermStartDate);
        }

        #endregion

        #region Party changes and history

        /// <summary>Requirement 24: floor-crossing is ordinary and must not lose the past.</summary>
        [Fact]
        public async Task A_change_of_party_is_recorded()
        {
            var (harness, id) = await ARegisteredCouncillorAsync();
            using var _ = harness;

            var edit = ACouncillor();
            edit.Id = id;
            edit.PartyAffiliation = "Second Party";

            await harness.Councillors.UpdateCouncillorAsync(edit);

            var change = harness.Context.CouncillorChanges.AsNoTracking()
                .Single(c => c.ChangeType == eCouncillorChangeType.PoliticalAffiliation);

            Assert.Equal("First Party", change.PreviousValue);
            Assert.Equal("Second Party", change.NewValue);
        }

        [Fact]
        public async Task Becoming_an_independent_is_recorded_as_such()
        {
            var (harness, id) = await ARegisteredCouncillorAsync();
            using var _ = harness;

            var edit = ACouncillor();
            edit.Id = id;
            edit.PartyAffiliation = null;

            await harness.Councillors.UpdateCouncillorAsync(edit);

            var change = harness.Context.CouncillorChanges.AsNoTracking()
                .Single(c => c.ChangeType == eCouncillorChangeType.PoliticalAffiliation);

            Assert.Equal("Independent", change.NewValue);
        }

        [Fact]
        public async Task An_edit_that_leaves_the_party_alone_records_nothing()
        {
            var (harness, id) = await ARegisteredCouncillorAsync();
            using var _ = harness;

            var edit = ACouncillor();
            edit.Id = id;
            edit.ContactNumber = "0840000000";

            await harness.Councillors.UpdateCouncillorAsync(edit);

            Assert.Empty(harness.Context.CouncillorChanges
                .Where(c => c.ChangeType == eCouncillorChangeType.PoliticalAffiliation));
        }

        /// <summary>
        /// Requirement 31: changes of standing and party alongside the wards held, as one
        /// chronology.
        /// </summary>
        [Fact]
        public async Task The_history_brings_status_party_and_ward_together()
        {
            var (harness, id) = await ARegisteredCouncillorAsync();
            using var _ = harness;

            var edit = ACouncillor();
            edit.Id = id;
            edit.PartyAffiliation = "Second Party";
            await harness.Councillors.UpdateCouncillorAsync(edit);

            await harness.Councillors.SetStatusAsync(id, eAppointmentStatus.Resigned, "Took up a post elsewhere");

            var history = (await harness.Councillors.GetHistoryAsync(id)).ToList();

            Assert.Equal(3, history.Count);
            Assert.Contains(history, h => h.What == "Status" && h.Reason == "Took up a post elsewhere");
            Assert.Contains(history, h => h.What == "Political Affiliation");
            Assert.Contains(history, h => h.What == "Ward assignment");
        }

        [Fact]
        public async Task The_history_of_a_councillor_that_does_not_exist_is_empty()
        {
            var (harness, _) = await ARegisteredCouncillorAsync();
            using var __ = harness;

            Assert.Empty(await harness.Councillors.GetHistoryAsync(Guid.NewGuid()));
            Assert.Empty(await harness.Councillors.GetHistoryAsync(Guid.Empty));
        }

        /// <summary>
        /// Requirement 55: historical councillor records are never removed. The service only
        /// appends, and a departure leaves both the councillor and their history in place.
        /// </summary>
        [Fact]
        public async Task A_departure_removes_nothing()
        {
            var (harness, id) = await ARegisteredCouncillorAsync();
            using var _ = harness;

            await harness.Councillors.SetStatusAsync(id, eAppointmentStatus.Dismissed, "Misconduct");

            Assert.Single(harness.Context.Councillor);
            Assert.Single(harness.Context.CouncillorWards);
            Assert.NotEmpty(harness.Context.CouncillorChanges);
        }

        #endregion
    }
}
