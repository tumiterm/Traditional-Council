// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Purpose:         Tests for a traditional council's administrative standing.

#region Usings
using ForekBase.Domain.Entities.Enums;
using ForekBase.Domain.Entities.ViewModels.TradCouncil;
using ForekBase.Tests.Infrastructure;
using Microsoft.EntityFrameworkCore;
using System;
using System.Linq;
using System.Threading.Tasks;
#endregion

namespace ForekBase.Tests.Council
{
    /// <summary>
    /// Covers requirements 46 and 47: activate, suspend and deactivate, and retaining
    /// historical records when a council stops operating.
    /// </summary>
    public class CouncilStatusTests
    {
        private static readonly Guid TheChief = Guid.Parse("33333333-3333-3333-3333-333333333333");

        private static async Task<(CouncilTestHarness Harness, Guid CouncilId)> ARegisteredCouncilAsync()
        {
            var harness = new CouncilTestHarness();

            harness.GivenAMunicipality();
            harness.GivenAChief(TheChief, "Mofokeng");

            await harness.Service.AddTraditionalCouncilAsync(new TraditionalCouncilViewModel
            {
                Name = "Bakoena",
                ChiefId = TheChief,
                MunicipalityId = CouncilTestHarness.MunicipalityId,
                Province = eProvince.FreeState,
                Region = "Thabo Mofutsanyana",
                PhoneNumber = "0581234567",
                Email = "info@council.test",
            });

            return (harness, harness.Reload("Bakoena").Id);
        }

        [Theory]
        [InlineData(eCouncilStatus.Suspended)]
        [InlineData(eCouncilStatus.Deactivated)]
        public async Task Stopping_a_council_without_a_reason_is_refused(eCouncilStatus status)
        {
            var (harness, councilId) = await ARegisteredCouncilAsync();
            using var _ = harness;

            var result = await harness.Service.SetStatusAsync(councilId, status, reason: "   ");

            Assert.True(result.IsError);
            Assert.Contains("reason is required", result.Message);

            // And nothing moved.
            var stored = harness.Reload("Bakoena");
            Assert.Equal(eCouncilStatus.Active, stored.Status);
            Assert.True(stored.IsActive);
            Assert.Null(stored.StatusChangedOn);
        }

        [Fact]
        public async Task Suspending_records_the_reason_the_actor_and_the_time()
        {
            var (harness, councilId) = await ARegisteredCouncilAsync();
            using var _ = harness;

            var before = DateTime.UtcNow;

            var result = await harness.Service.SetStatusAsync(
                councilId, eCouncilStatus.Suspended, "Provincial inquiry into the succession dispute");

            Assert.False(result.IsError, result.Message);

            var stored = harness.Reload("Bakoena");

            Assert.Equal(eCouncilStatus.Suspended, stored.Status);
            Assert.False(stored.IsActive);
            Assert.Equal("Provincial inquiry into the succession dispute", stored.StatusReason);
            Assert.Equal("clerk@council.test", stored.ModifiedBy);
            Assert.NotNull(stored.StatusChangedOn);
            Assert.InRange(stored.StatusChangedOn.Value, before.AddSeconds(-1), DateTime.UtcNow.AddSeconds(1));
        }

        [Fact]
        public async Task Moving_a_council_to_the_standing_it_already_has_is_refused()
        {
            var (harness, councilId) = await ARegisteredCouncilAsync();
            using var _ = harness;

            await harness.Service.SetStatusAsync(councilId, eCouncilStatus.Suspended, "Inquiry");

            var result = await harness.Service.SetStatusAsync(councilId, eCouncilStatus.Suspended, "Inquiry again");

            Assert.True(result.IsError);
            Assert.Contains("already suspended", result.Message);
        }

        [Fact]
        public async Task Reactivating_needs_no_reason_and_restores_the_active_flag()
        {
            var (harness, councilId) = await ARegisteredCouncilAsync();
            using var _ = harness;

            await harness.Service.SetStatusAsync(councilId, eCouncilStatus.Suspended, "Inquiry");

            var result = await harness.Service.SetStatusAsync(councilId, eCouncilStatus.Active, reason: null);

            Assert.False(result.IsError, result.Message);

            var stored = harness.Reload("Bakoena");

            Assert.Equal(eCouncilStatus.Active, stored.Status);
            Assert.True(stored.IsActive);
        }

        /// <summary>
        /// This used to call the generic repository's soft delete, whose only mutation is
        /// commented out - it reported success and changed nothing at all.
        /// </summary>
        [Fact]
        public async Task Deleting_a_council_deactivates_it_rather_than_doing_nothing()
        {
            var (harness, councilId) = await ARegisteredCouncilAsync();
            using var _ = harness;

            var result = await harness.Service.DeleteTraditionalCouncilAsync(councilId, "Amalgamated");

            Assert.False(result.IsError, result.Message);

            var stored = harness.Reload("Bakoena");

            Assert.Equal(eCouncilStatus.Deactivated, stored.Status);
            Assert.False(stored.IsActive);
            Assert.Equal("Amalgamated", stored.StatusReason);
        }

        [Fact]
        public async Task Deleting_a_council_without_a_reason_is_refused()
        {
            var (harness, councilId) = await ARegisteredCouncilAsync();
            using var _ = harness;

            var result = await harness.Service.DeleteTraditionalCouncilAsync(councilId, reason: null);

            Assert.True(result.IsError);
            Assert.Equal(eCouncilStatus.Active, harness.Reload("Bakoena").Status);
        }

        /// <summary>Requirement 47: the council stops, the records stay.</summary>
        [Fact]
        public async Task Deactivation_retains_the_villages_under_the_council()
        {
            var (harness, councilId) = await ARegisteredCouncilAsync();
            using var _ = harness;

            harness.Context.Add(new Domain.Entities.Village
            {
                Id = Guid.NewGuid(),
                Name = "Tshiame",
                TraditionalCouncilId = councilId,
            });
            await harness.Context.SaveChangesAsync();

            await harness.Service.DeleteTraditionalCouncilAsync(councilId, "Amalgamated");

            Assert.Equal(1, await harness.Context.Villages.CountAsync(v => v.TraditionalCouncilId == councilId));
            Assert.NotNull(harness.Context.TraditionalCouncil.AsNoTracking().SingleOrDefault(c => c.Id == councilId));
        }

        [Fact]
        public async Task A_council_that_does_not_exist_is_reported_as_not_found()
        {
            var (harness, _) = await ARegisteredCouncilAsync();
            using var __ = harness;

            var result = await harness.Service.SetStatusAsync(Guid.NewGuid(), eCouncilStatus.Suspended, "Inquiry");

            Assert.True(result.IsError);
            Assert.Contains("not found", result.Message);
        }

        [Fact]
        public async Task An_empty_identifier_is_refused_before_any_lookup()
        {
            var (harness, _) = await ARegisteredCouncilAsync();
            using var __ = harness;

            var result = await harness.Service.SetStatusAsync(Guid.Empty, eCouncilStatus.Suspended, "Inquiry");

            Assert.True(result.IsError);
            Assert.Contains("No council was identified", result.Message);
        }
    }
}
