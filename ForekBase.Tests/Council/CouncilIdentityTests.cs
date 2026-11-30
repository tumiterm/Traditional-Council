// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Purpose:         Tests for traditional council identity: references, names, duplicates.

#region Usings
using ForekBase.Domain.Entities.Enums;
using ForekBase.Domain.Entities.ViewModels.TradCouncil;
using ForekBase.Tests.Infrastructure;
using System;
using System.Threading.Tasks;
#endregion

namespace ForekBase.Tests.Council
{
    /// <summary>
    /// Covers requirements 2, 3, 4, 5 and 44: reference numbers, names, the recognition
    /// instrument, the establishment date, and refusing duplicates.
    /// </summary>
    public class CouncilIdentityTests
    {
        private static readonly Guid FirstChief = Guid.Parse("33333333-3333-3333-3333-333333333333");
        private static readonly Guid SecondChief = Guid.Parse("44444444-4444-4444-4444-444444444444");

        /// <summary>Builds a valid registration, which each test then varies.</summary>
        private static TraditionalCouncilViewModel AValidCouncil(string name, Guid chiefId) => new()
        {
            Name = name,
            ChiefId = chiefId,
            MunicipalityId = CouncilTestHarness.MunicipalityId,
            Province = eProvince.FreeState,
            Region = "Thabo Mofutsanyana",
            District = "Thabo Mofutsanyana",
            PhoneNumber = "0581234567",
            Email = "info@council.test",
        };

        private static CouncilTestHarness AHarnessWithTwoChiefs(string signedInUser = "clerk@council.test")
        {
            var harness = new CouncilTestHarness(signedInUser);

            harness.GivenAMunicipality();
            harness.GivenAChief(FirstChief, "Mofokeng");
            harness.GivenAChief(SecondChief, "Mokoena");

            return harness;
        }

        [Fact]
        public async Task A_council_registered_without_a_reference_is_given_the_first_one()
        {
            using var harness = AHarnessWithTwoChiefs();

            var result = await harness.Service.AddTraditionalCouncilAsync(AValidCouncil("Bakoena", FirstChief));

            Assert.False(result.IsError, result.Message);
            Assert.Equal("TC-0001", harness.Reload("Bakoena").ReferenceNumber);
        }

        [Fact]
        public async Task Generated_references_continue_from_the_councils_already_there()
        {
            using var harness = AHarnessWithTwoChiefs();

            await harness.Service.AddTraditionalCouncilAsync(AValidCouncil("Bakoena", FirstChief));
            await harness.Service.AddTraditionalCouncilAsync(AValidCouncil("Mokoena", SecondChief));

            Assert.Equal("TC-0002", harness.Reload("Mokoena").ReferenceNumber);
        }

        [Fact]
        public async Task A_council_that_brings_its_own_reference_keeps_it()
        {
            using var harness = AHarnessWithTwoChiefs();

            var model = AValidCouncil("Bakoena", FirstChief);
            model.ReferenceNumber = "FS/TC/0147";

            await harness.Service.AddTraditionalCouncilAsync(model);

            Assert.Equal("FS/TC/0147", harness.Reload("Bakoena").ReferenceNumber);
        }

        [Fact]
        public async Task A_reference_already_in_use_is_refused()
        {
            using var harness = AHarnessWithTwoChiefs();

            var first = AValidCouncil("Bakoena", FirstChief);
            first.ReferenceNumber = "FS/TC/0147";
            await harness.Service.AddTraditionalCouncilAsync(first);

            var second = AValidCouncil("Mokoena", SecondChief);
            second.ReferenceNumber = "FS/TC/0147";
            var result = await harness.Service.AddTraditionalCouncilAsync(second);

            Assert.True(result.IsError);
            Assert.Contains("already in use", result.Message);
        }

        [Fact]
        public async Task A_duplicate_name_is_refused()
        {
            using var harness = AHarnessWithTwoChiefs();

            await harness.Service.AddTraditionalCouncilAsync(AValidCouncil("Bakoena", FirstChief));

            var result = await harness.Service.AddTraditionalCouncilAsync(AValidCouncil("Bakoena", SecondChief));

            Assert.True(result.IsError);
            Assert.Contains("already exists", result.Message);
        }

        [Fact]
        public async Task A_chief_cannot_lead_a_second_council()
        {
            using var harness = AHarnessWithTwoChiefs();

            await harness.Service.AddTraditionalCouncilAsync(AValidCouncil("Bakoena", FirstChief));

            var result = await harness.Service.AddTraditionalCouncilAsync(AValidCouncil("Mokoena", FirstChief));

            Assert.True(result.IsError);
            Assert.Contains("already leads", result.Message);
        }

        /// <summary>
        /// The service's name and chief checks are reads, so two requests can both pass them.
        /// This is the index behind them - without it the second insert succeeds.
        /// </summary>
        [Fact]
        public async Task The_database_itself_refuses_a_duplicate_name()
        {
            using var harness = AHarnessWithTwoChiefs();

            await harness.Service.AddTraditionalCouncilAsync(AValidCouncil("Bakoena", FirstChief));

            // Straight past the service, as a second concurrent request effectively is.
            harness.Context.Add(new Domain.Entities.TraditionalCouncil
            {
                Name = "Bakoena",
                ReferenceNumber = "TC-9999",
                ChiefId = SecondChief,
                MunicipalityId = CouncilTestHarness.MunicipalityId,
            });

            await Assert.ThrowsAnyAsync<Microsoft.EntityFrameworkCore.DbUpdateException>(
                () => harness.Context.SaveChangesAsync());
        }

        /// <summary>
        /// The form posted this and the service threw it away, setting DateTime.UtcNow, so
        /// every council was recorded as established on the day it was captured.
        /// </summary>
        [Fact]
        public async Task The_posted_establishment_date_is_the_one_stored()
        {
            using var harness = AHarnessWithTwoChiefs();

            var model = AValidCouncil("Bakoena", FirstChief);
            model.EstablishedDate = new DateTime(1884, 6, 1);

            await harness.Service.AddTraditionalCouncilAsync(model);

            Assert.Equal(new DateTime(1884, 6, 1), harness.Reload("Bakoena").EstablishedDate);
        }

        [Fact]
        public async Task An_omitted_establishment_date_falls_back_to_today()
        {
            using var harness = AHarnessWithTwoChiefs();

            await harness.Service.AddTraditionalCouncilAsync(AValidCouncil("Bakoena", FirstChief));

            Assert.Equal(DateTime.UtcNow.Date, harness.Reload("Bakoena").EstablishedDate.Date);
        }

        [Fact]
        public async Task The_alternative_name_and_recognition_instrument_are_stored()
        {
            using var harness = AHarnessWithTwoChiefs();

            var model = AValidCouncil("Bakoena", FirstChief);
            model.AlternativeName = "Bakoena ba Mopeli";
            model.RecognitionReference = "Proclamation R.112 of 1972";
            model.RecognitionDate = new DateTime(1972, 4, 21);

            await harness.Service.AddTraditionalCouncilAsync(model);

            var stored = harness.Reload("Bakoena");

            Assert.Equal("Bakoena ba Mopeli", stored.AlternativeName);
            Assert.Equal("Proclamation R.112 of 1972", stored.RecognitionReference);
            Assert.Equal(new DateTime(1972, 4, 21), stored.RecognitionDate);
        }

        [Fact]
        public async Task A_new_council_starts_active()
        {
            using var harness = AHarnessWithTwoChiefs();

            await harness.Service.AddTraditionalCouncilAsync(AValidCouncil("Bakoena", FirstChief));

            var stored = harness.Reload("Bakoena");

            Assert.Equal(eCouncilStatus.Active, stored.Status);
            Assert.True(stored.IsActive);
        }

        [Fact]
        public async Task The_signed_in_user_is_recorded_on_the_audit_columns()
        {
            using var harness = AHarnessWithTwoChiefs("thabo@council.test");

            await harness.Service.AddTraditionalCouncilAsync(AValidCouncil("Bakoena", FirstChief));

            Assert.Equal("thabo@council.test", harness.Reload("Bakoena").CreatedBy);
        }

        [Fact]
        public async Task With_nobody_signed_in_the_system_actor_is_recorded()
        {
            using var harness = AHarnessWithTwoChiefs(signedInUser: null);

            await harness.Service.AddTraditionalCouncilAsync(AValidCouncil("Bakoena", FirstChief));

            Assert.Equal("System", harness.Reload("Bakoena").CreatedBy);
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("   ")]
        public async Task A_council_without_a_name_is_refused(string name)
        {
            using var harness = AHarnessWithTwoChiefs();

            var model = AValidCouncil(name, FirstChief);

            var result = await harness.Service.AddTraditionalCouncilAsync(model);

            Assert.True(result.IsError);
            Assert.Contains("name is required", result.Message);
        }

        [Fact]
        public async Task A_council_without_a_traditional_leader_is_refused()
        {
            using var harness = AHarnessWithTwoChiefs();

            var result = await harness.Service.AddTraditionalCouncilAsync(AValidCouncil("Bakoena", Guid.Empty));

            Assert.True(result.IsError);
            Assert.Contains("traditional leader must be selected", result.Message);
        }

        [Fact]
        public async Task Names_are_stored_trimmed()
        {
            using var harness = AHarnessWithTwoChiefs();

            var model = AValidCouncil("  Bakoena  ", FirstChief);

            await harness.Service.AddTraditionalCouncilAsync(model);

            Assert.Equal("Bakoena", harness.Reload("Bakoena").Name);
        }
    }
}
