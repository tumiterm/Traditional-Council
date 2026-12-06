// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Purpose:         A headman's standing, the history behind it, and the jurisdictions it governs.

#region Usings
using ForekBase.Domain.Entities.Enums;
using ForekBase.Domain.Entities.ViewModels.TraditionalLeaders;
using ForekBase.Tests.Infrastructure;

using Microsoft.EntityFrameworkCore;

using System;
using System.Linq;
using System.Threading.Tasks;

using Xunit;
#endregion

namespace ForekBase.Tests.TraditionalLeaders
{
    /// <summary>
    /// Covers the headman module's standing: how a tenure ends, what that releases, and what
    /// the register remembers about it.
    /// </summary>
    /// <remarks>
    /// The module had none of this. <c>Headsman</c> carried <see cref="eAppointmentStatus"/>
    /// and <c>IsActive</c> with nothing linking them, the only way to move a standing was the
    /// edit form (which moved the column alone), and there was no history table. So a headman
    /// could be recorded as retired and go on serving, holding their villages and their
    /// identification number, with nothing saying when or why.
    /// </remarks>
    public class HeadmanStandingTests
    {
        private const string NkosisId = "8001015009087";
        private const string ThandisId = "8502105800087";

        private static readonly Guid TheChief = Guid.Parse("33333333-3333-3333-3333-333333333333");
        private static readonly Guid TheCouncil = Guid.Parse("55555555-5555-5555-5555-555555555555");
        private static readonly Guid TheHeadman = Guid.Parse("77777777-7777-7777-7777-777777777771");
        private static readonly Guid TheOtherHeadman = Guid.Parse("77777777-7777-7777-7777-777777777772");
        private static readonly Guid TheVillage = Guid.Parse("88888888-8888-8888-8888-888888888881");
        private static readonly Guid TheOtherVillage = Guid.Parse("88888888-8888-8888-8888-888888888882");

        /// <summary>A chief, a council and a village, which a headman needs to exist at all.</summary>
        /// <param name="signedInUser">Who is recording the changes.</param>
        /// <returns>A prepared harness.</returns>
        private static ServiceHarness AHarness(string signedInUser = "clerk@council.test")
        {
            var harness = new ServiceHarness(signedInUser);

            harness.GivenAMunicipality();
            harness.GivenAChief(TheChief, "Mofokeng");
            harness.GivenACouncil(TheCouncil, "Bakoena", TheChief);
            harness.GivenAVillage(TheVillage, "Ha Mofokeng", TheCouncil);
            harness.GivenAVillage(TheOtherVillage, "Ha Lerato", TheCouncil);

            return harness;
        }

        private static Domain.Entities.Headsman Reload(ServiceHarness harness, Guid id)
            => harness.Context.Headsmen.AsNoTracking().Single(h => h.Id == id);

        #region The standing and IsActive move together

        /// <summary>
        /// The core rule. Each of the five standings that end a tenure must clear
        /// <c>IsActive</c>, because every filtered index and every "serving" list in the
        /// system reads that column rather than the status.
        /// </summary>
        /// <param name="status">A standing that ends the tenure.</param>
        [Theory]
        [InlineData(eAppointmentStatus.Retired)]
        [InlineData(eAppointmentStatus.Resigned)]
        [InlineData(eAppointmentStatus.Deceased)]
        [InlineData(eAppointmentStatus.Dismissed)]
        [InlineData(eAppointmentStatus.TermExpired)]
        public async Task A_standing_that_ends_the_tenure_stops_the_headman_serving(
            eAppointmentStatus status)
        {
            using var harness = AHarness();
            harness.GivenAHeadman(TheHeadman, "Nkosi", TheChief);

            var result = await harness.Headsmen.SetStatusAsync(
                TheHeadman, status, "Stood down at the end of the season.");

            Assert.False(result.IsError, result.Message);

            var stored = Reload(harness, TheHeadman);

            Assert.Equal(status, stored.AppointmentStatus);
            Assert.False(stored.IsActive);
        }

        /// <summary>
        /// A suspension is deliberately not an ending: the headman keeps the office, so they
        /// keep their jurisdictions and their identification number stays claimed. Without
        /// this the rule above could be "any change ends it" and still pass.
        /// </summary>
        [Fact]
        public async Task A_suspension_does_not_end_the_tenure()
        {
            using var harness = AHarness();
            harness.GivenAHeadman(TheHeadman, "Nkosi", TheChief);
            harness.GivenAHeadmanJurisdiction(TheHeadman, TheVillage);

            var result = await harness.Headsmen.SetStatusAsync(
                TheHeadman, eAppointmentStatus.Suspended, "Pending the outcome of a hearing.");

            Assert.False(result.IsError, result.Message);

            var stored = Reload(harness, TheHeadman);

            Assert.Equal(eAppointmentStatus.Suspended, stored.AppointmentStatus);
            Assert.True(stored.IsActive);

            // The village is still theirs.
            Assert.Single(harness.Context.HeadmanJurisdictions.AsNoTracking()
                .Where(j => j.HeadsmanId == TheHeadman && j.IsActive));
        }

        /// <summary>A suspended headman can be reinstated, because they never lost the office.</summary>
        [Fact]
        public async Task A_suspended_headman_can_be_reinstated()
        {
            using var harness = AHarness();
            harness.GivenAHeadman(TheHeadman, "Nkosi", TheChief, eAppointmentStatus.Suspended);

            var result = await harness.Headsmen.SetStatusAsync(
                TheHeadman, eAppointmentStatus.Active, "Hearing concluded; no finding against them.");

            Assert.False(result.IsError, result.Message);
            Assert.True(Reload(harness, TheHeadman).IsActive);
        }

        /// <summary>
        /// A tenure that has ended is not reinstated. Someone returning to office is a new
        /// appointment, which keeps the first tenure intact in the history instead of
        /// overwriting it.
        /// </summary>
        [Fact]
        public async Task A_tenure_that_has_ended_is_not_reinstated()
        {
            using var harness = AHarness();
            harness.GivenAHeadman(TheHeadman, "Nkosi", TheChief, eAppointmentStatus.Retired);

            var result = await harness.Headsmen.SetStatusAsync(
                TheHeadman, eAppointmentStatus.Active, "Changed their mind.");

            Assert.True(result.IsError);
            Assert.Contains("new appointment", result.Message, StringComparison.OrdinalIgnoreCase);
            Assert.False(Reload(harness, TheHeadman).IsActive);
        }

        #endregion

        #region What the register remembers

        /// <summary>
        /// A standing that ends someone's office without a recorded reason is the gap the
        /// history table exists to close, so the reason is required.
        /// </summary>
        [Fact]
        public async Task Ending_a_tenure_requires_a_reason()
        {
            using var harness = AHarness();
            harness.GivenAHeadman(TheHeadman, "Nkosi", TheChief);

            var result = await harness.Headsmen.SetStatusAsync(
                TheHeadman, eAppointmentStatus.Dismissed, "   ");

            Assert.True(result.IsError);
            Assert.Contains("reason is required", result.Message, StringComparison.OrdinalIgnoreCase);

            // Nothing moved, and nothing was recorded.
            Assert.True(Reload(harness, TheHeadman).IsActive);
            Assert.Empty(harness.Context.HeadsmanChanges.AsNoTracking());
        }

        /// <summary>
        /// The change and the record of it must land together. The reason, the authority, the
        /// effective date and the actor are all part of the answer to "what happened here".
        /// </summary>
        [Fact]
        public async Task Ending_a_tenure_records_why_and_on_whose_authority()
        {
            using var harness = AHarness("registrar@council.test");
            harness.GivenAHeadman(TheHeadman, "Nkosi", TheChief);

            var effective = DateTime.UtcNow.Date.AddDays(-30);

            var result = await harness.Headsmen.SetStatusAsync(
                TheHeadman,
                eAppointmentStatus.Dismissed,
                "Found to have collected unauthorised levies.",
                effective,
                "Kgosi Mofokeng, decision of 12 October 2026");

            Assert.False(result.IsError, result.Message);

            var change = harness.Context.HeadsmanChanges.AsNoTracking()
                .Single(c => c.ChangeType == eHeadsmanChangeType.Status);

            Assert.Equal("Active", change.PreviousValue);
            Assert.Equal("Dismissed", change.NewValue);
            Assert.Equal("Found to have collected unauthorised levies.", change.Reason);
            Assert.Equal("Kgosi Mofokeng, decision of 12 October 2026", change.Authority);
            Assert.Equal(effective, change.EffectiveOn);
            Assert.Equal("registrar@council.test", change.CreatedBy);
        }

        /// <summary>
        /// A change in standing cannot be backdated into the future - a tenure that ends
        /// next month has not ended.
        /// </summary>
        [Fact]
        public async Task A_change_cannot_take_effect_in_the_future()
        {
            using var harness = AHarness();
            harness.GivenAHeadman(TheHeadman, "Nkosi", TheChief);

            var result = await harness.Headsmen.SetStatusAsync(
                TheHeadman,
                eAppointmentStatus.Retired,
                "Retiring.",
                DateTime.UtcNow.Date.AddDays(1));

            Assert.True(result.IsError);
            Assert.True(Reload(harness, TheHeadman).IsActive);
        }

        /// <summary>Recording the standing a headman already holds is refused, not duplicated.</summary>
        [Fact]
        public async Task Recording_the_standing_already_held_is_refused()
        {
            using var harness = AHarness();
            harness.GivenAHeadman(TheHeadman, "Nkosi", TheChief, eAppointmentStatus.Suspended);

            var result = await harness.Headsmen.SetStatusAsync(
                TheHeadman, eAppointmentStatus.Suspended, "Again.");

            Assert.True(result.IsError);
            Assert.Contains("already recorded", result.Message, StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>
        /// The history reads oldest first and begins with the appointment, so a register that
        /// has always kept one can show where every tenure started.
        /// </summary>
        [Fact]
        public async Task The_history_begins_with_the_appointment_and_reads_in_order()
        {
            using var harness = AHarness();
            harness.GivenAHeadman(TheHeadman, "Nkosi", TheChief);

            await harness.Headsmen.SetStatusAsync(
                TheHeadman, eAppointmentStatus.Suspended, "Pending a hearing.",
                DateTime.UtcNow.Date.AddDays(-20));

            await harness.Headsmen.SetStatusAsync(
                TheHeadman, eAppointmentStatus.Dismissed, "Hearing upheld the complaint.",
                DateTime.UtcNow.Date.AddDays(-5));

            var history = (await harness.Headsmen.GetHistoryAsync(TheHeadman)).ToList();

            Assert.Equal(2, history.Count);
            Assert.Equal("Suspended", history[0].NewValue);
            Assert.Equal("Dismissed", history[1].NewValue);
            Assert.True(history[0].EffectiveOn < history[1].EffectiveOn);
        }

        #endregion

        #region The jurisdictions go with the tenure

        /// <summary>
        /// The concrete harm this slice was built for. `tms_local` held two retired headmen
        /// still holding three villages between them, because ending a tenure was never
        /// connected to the areas it governed.
        /// </summary>
        [Fact]
        public async Task Ending_a_tenure_releases_the_jurisdictions_and_records_each()
        {
            using var harness = AHarness();
            harness.GivenAHeadman(TheHeadman, "Nkosi", TheChief);
            harness.GivenAHeadmanJurisdiction(TheHeadman, TheVillage);
            harness.GivenAHeadmanJurisdiction(TheHeadman, TheOtherVillage);

            var result = await harness.Headsmen.SetStatusAsync(
                TheHeadman, eAppointmentStatus.Retired, "Reached retirement age.");

            Assert.False(result.IsError, result.Message);

            Assert.Empty(harness.Context.HeadmanJurisdictions.AsNoTracking()
                .Where(j => j.HeadsmanId == TheHeadman && j.IsActive));

            // Each release is its own line in the history, not a silent side effect.
            Assert.Equal(
                2,
                harness.Context.HeadsmanChanges.AsNoTracking()
                    .Count(c => c.ChangeType == eHeadsmanChangeType.Jurisdiction));
        }

        /// <summary>
        /// One headman leaving must not disturb another's areas. The release is scoped to the
        /// departing headman, which a <c>WHERE</c> on the wrong column would break.
        /// </summary>
        [Fact]
        public async Task Another_headmans_jurisdictions_are_left_alone()
        {
            using var harness = AHarness();
            harness.GivenAHeadman(TheHeadman, "Nkosi", TheChief);
            harness.GivenAHeadman(TheOtherHeadman, "Thandi", TheChief);
            harness.GivenAHeadmanJurisdiction(TheHeadman, TheVillage);
            harness.GivenAHeadmanJurisdiction(TheOtherHeadman, TheOtherVillage);

            await harness.Headsmen.SetStatusAsync(
                TheHeadman, eAppointmentStatus.Deceased, "Passed away.");

            Assert.Single(harness.Context.HeadmanJurisdictions.AsNoTracking()
                .Where(j => j.HeadsmanId == TheOtherHeadman && j.IsActive));

            Assert.True(Reload(harness, TheOtherHeadman).IsActive);
        }

        #endregion

        #region Registration and the edit form

        /// <summary>
        /// Registration hardcoded <c>IsActive = true</c> while taking the standing from the
        /// form, so a headman could be registered as already departed and still count as
        /// serving - the same defect as in ChiefService and CouncillorService.
        /// </summary>
        /// <param name="status">A standing that ends the tenure.</param>
        [Theory]
        [InlineData(eAppointmentStatus.Retired)]
        [InlineData(eAppointmentStatus.Deceased)]
        [InlineData(eAppointmentStatus.Dismissed)]
        public async Task A_headman_registered_as_departed_is_not_serving(eAppointmentStatus status)
        {
            using var harness = AHarness();

            var result = await harness.Headsmen.AddHeadsmenAsync(new Domain.Entities.ViewModels.TraditionalLeaders.HeadsmenViewModel
            {
                Title = eTitle.Mr,
                FullName = "Nkosi",
                LastName = "Mahlangu",
                IDNumber = NkosisId,
                AppointedDate = new DateTime(2018, 6, 1),
                AppointmentStatus = status,
                ChiefId = TheChief,
            });

            Assert.False(result.IsError, result.Message);

            var stored = harness.Context.Headsmen.AsNoTracking().Single(h => h.IDNumber == NkosisId);

            Assert.Equal(status, stored.AppointmentStatus);
            Assert.False(stored.IsActive);
        }

        /// <summary>The other half, so the fix cannot be "always false" and still pass.</summary>
        [Fact]
        public async Task A_headman_registered_as_serving_is_active()
        {
            using var harness = AHarness();

            var result = await harness.Headsmen.AddHeadsmenAsync(new Domain.Entities.ViewModels.TraditionalLeaders.HeadsmenViewModel
            {
                Title = eTitle.Mr,
                FullName = "Nkosi",
                LastName = "Mahlangu",
                IDNumber = NkosisId,
                AppointedDate = new DateTime(2018, 6, 1),
                AppointmentStatus = eAppointmentStatus.Active,
                ChiefId = TheChief,
            });

            Assert.False(result.IsError, result.Message);
            Assert.True(harness.Context.Headsmen.AsNoTracking().Single(h => h.IDNumber == NkosisId).IsActive);
        }

        /// <summary>
        /// The edit form used to carry <c>AppointmentStatus</c>, which made it a silent way to
        /// end a tenure: the column moved, <c>IsActive</c> did not follow, no reason was
        /// recorded and nothing appeared in the history. The edit path now ignores it.
        /// </summary>
        [Fact]
        public async Task The_edit_form_cannot_change_a_standing()
        {
            using var harness = AHarness();
            harness.GivenAHeadman(TheHeadman, "Nkosi", TheChief, idNumber: NkosisId);

            var result = await harness.Headsmen.UpdateHeadsmen(new Domain.Entities.ViewModels.TraditionalLeaders.HeadsmenViewModel
            {
                Id = TheHeadman,
                Title = eTitle.Mr,
                FullName = "Nkosi",
                LastName = "Corrected",
                IDNumber = NkosisId,
                AppointedDate = new DateTime(2019, 4, 1),

                // The attempt.
                AppointmentStatus = eAppointmentStatus.Dismissed,
                ChiefId = TheChief,
            });

            Assert.False(result.IsError, result.Message);

            var stored = Reload(harness, TheHeadman);

            // The correction landed; the standing did not move.
            Assert.Equal("Corrected", stored.LastName);
            Assert.Equal(eAppointmentStatus.Active, stored.AppointmentStatus);
            Assert.True(stored.IsActive);
            Assert.Empty(harness.Context.HeadsmanChanges.AsNoTracking()
                .Where(c => c.ChangeType == eHeadsmanChangeType.Status));
        }

        #endregion

        #region The identification number follows the tenure

        /// <summary>
        /// A headman's identification number is theirs alone while they serve, and is freed
        /// once the tenure ends - so the same person can be recorded again for a later
        /// appointment without the register refusing them.
        /// </summary>
        [Fact]
        public async Task A_departed_headmans_identification_number_is_free_again()
        {
            using var harness = AHarness();
            harness.GivenAHeadman(TheHeadman, "Nkosi", TheChief, idNumber: NkosisId);

            await harness.Headsmen.SetStatusAsync(
                TheHeadman, eAppointmentStatus.Retired, "Reached retirement age.");

            var again = await harness.Headsmen.AddHeadsmenAsync(new Domain.Entities.ViewModels.TraditionalLeaders.HeadsmenViewModel
            {
                Title = eTitle.Mr,
                FullName = "Nkosi",
                LastName = "Mahlangu",
                IDNumber = NkosisId,
                AppointedDate = DateTime.UtcNow.Date,
                AppointmentStatus = eAppointmentStatus.Active,
                ChiefId = TheChief,
            });

            Assert.False(again.IsError, again.Message);

            Assert.Equal(
                1,
                harness.Context.Headsmen.AsNoTracking().Count(h => h.IDNumber == NkosisId && h.IsActive));
        }

        #endregion
    }
}
