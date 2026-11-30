// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Purpose:         Tests for registering a village.

#region Usings
using ForekBase.Domain.Entities.Enums;
using ForekBase.Domain.Entities.ViewModels.Village;
using ForekBase.Tests.Infrastructure;
using Microsoft.EntityFrameworkCore;
using System;
using System.Linq;
using System.Threading.Tasks;
#endregion

namespace ForekBase.Tests.Village
{
    /// <summary>
    /// Registering a village: the council it hangs off, its code, its position, duplicates.
    /// </summary>
    public class VillageRegistrationTests
    {
        private static readonly Guid TheChief = Guid.Parse("33333333-3333-3333-3333-333333333333");
        private static readonly Guid TheCouncil = Guid.Parse("55555555-5555-5555-5555-555555555555");
        private static readonly Guid TheHeadman = Guid.Parse("66666666-6666-6666-6666-666666666666");

        private static ServiceHarness AHarness(string signedInUser = "clerk@council.test")
        {
            var harness = new ServiceHarness(signedInUser);

            harness.GivenAMunicipality();
            harness.GivenAChief(TheChief, "Mofokeng");
            harness.GivenACouncil(TheCouncil, "Bakoena", TheChief, eProvince.FreeState);
            harness.GivenAHeadman(TheHeadman, "Radebe", TheChief);

            return harness;
        }

        private static CreateVillageViewModel AValidVillage(string name) => new()
        {
            Name = name,
            TraditionalCouncilId = TheCouncil,
            Region = "Thabo Mofutsanyana",
            FoundedDate = new DateTime(1950, 1, 1),
            Language = eLanguage.Sesotho,
            Population = 1200,
            LandHectares = 450,
            Latitude = -28.25,
            Longitude = 28.75,
        };

        /// <summary>
        /// The create form never posted a council: it offered a "Select Traditional Leader"
        /// dropdown bound to a ChiefId the village has no column for. So every registration
        /// arrived with Guid.Empty and died on
        /// FK_Villages_TraditionalCouncil_TraditionalCouncilId. Registering a village through
        /// the screen could not succeed at all.
        /// </summary>
        [Fact]
        public async Task A_village_without_a_council_is_refused_with_a_message()
        {
            using var harness = AHarness();

            var model = AValidVillage("Tshiame");
            model.TraditionalCouncilId = Guid.Empty;

            var result = await harness.Villages.CreateVillageAsync(model);

            Assert.True(result.IsError);
            Assert.Contains("traditional council must be selected", result.Message);
        }

        [Fact]
        public async Task A_village_naming_a_council_that_does_not_exist_is_refused()
        {
            using var harness = AHarness();

            var model = AValidVillage("Tshiame");
            model.TraditionalCouncilId = Guid.NewGuid();

            var result = await harness.Villages.CreateVillageAsync(model);

            Assert.True(result.IsError);
            Assert.Contains("could not be found", result.Message);
        }

        [Fact]
        public async Task A_valid_village_is_registered_under_its_council()
        {
            using var harness = AHarness();

            var result = await harness.Villages.CreateVillageAsync(AValidVillage("Tshiame"));

            Assert.False(result.IsError, result.Message);
            Assert.Equal(TheCouncil, harness.ReloadVillage("Tshiame").TraditionalCouncilId);
        }

        [Fact]
        public async Task A_village_with_no_code_is_given_one_derived_from_its_name()
        {
            using var harness = AHarness();

            await harness.Villages.CreateVillageAsync(AValidVillage("Tshiame"));

            Assert.Equal("TSH", harness.ReloadVillage("Tshiame").Code);
        }

        [Fact]
        public async Task A_second_village_whose_name_starts_the_same_gets_a_distinct_code()
        {
            using var harness = AHarness();

            await harness.Villages.CreateVillageAsync(AValidVillage("Tshiame"));
            await harness.Villages.CreateVillageAsync(AValidVillage("Tshepiso"));

            Assert.Equal("TSH2", harness.ReloadVillage("Tshepiso").Code);
        }

        [Fact]
        public async Task A_village_that_brings_its_own_code_keeps_it()
        {
            using var harness = AHarness();

            var model = AValidVillage("Tshiame");
            model.Code = "fs-014";

            await harness.Villages.CreateVillageAsync(model);

            Assert.Equal("FS-014", harness.ReloadVillage("Tshiame").Code);
        }

        [Fact]
        public async Task A_code_already_in_use_is_refused()
        {
            using var harness = AHarness();

            var first = AValidVillage("Tshiame");
            first.Code = "FS-014";
            await harness.Villages.CreateVillageAsync(first);

            var second = AValidVillage("Mahlakeng");
            second.Code = "FS-014";
            var result = await harness.Villages.CreateVillageAsync(second);

            Assert.True(result.IsError);
            Assert.Contains("already in use", result.Message);
        }

        [Fact]
        public async Task A_duplicate_village_name_is_refused()
        {
            using var harness = AHarness();

            await harness.Villages.CreateVillageAsync(AValidVillage("Tshiame"));

            var result = await harness.Villages.CreateVillageAsync(AValidVillage("Tshiame"));

            Assert.True(result.IsError);
            Assert.Contains("already exists", result.Message);
        }

        /// <summary>
        /// The service's name check is a read, so two requests can both pass it. This is the
        /// index behind it - without it the second insert succeeds.
        /// </summary>
        [Fact]
        public async Task The_database_itself_refuses_a_duplicate_village_name()
        {
            using var harness = AHarness();

            await harness.Villages.CreateVillageAsync(AValidVillage("Tshiame"));

            harness.Context.Add(new Domain.Entities.Village
            {
                Name = "Tshiame",
                Code = "XYZ",
                TraditionalCouncilId = TheCouncil,
            });

            await Assert.ThrowsAnyAsync<DbUpdateException>(() => harness.Context.SaveChangesAsync());
        }

        [Theory]
        [InlineData(-91, 28.75)]
        [InlineData(91, 28.75)]
        [InlineData(-28.25, -181)]
        [InlineData(-28.25, 181)]
        public async Task A_position_that_is_not_on_the_earth_is_refused(double latitude, double longitude)
        {
            using var harness = AHarness();

            var model = AValidVillage("Tshiame");
            model.Latitude = latitude;
            model.Longitude = longitude;

            var result = await harness.Villages.CreateVillageAsync(model);

            Assert.True(result.IsError);
            Assert.Contains("must be between", result.Message);
        }

        [Fact]
        public async Task The_signed_in_user_is_recorded_on_the_audit_columns()
        {
            using var harness = AHarness("thabo@council.test");

            await harness.Villages.CreateVillageAsync(AValidVillage("Tshiame"));

            var stored = harness.ReloadVillage("Tshiame");

            Assert.Equal("thabo@council.test", stored.CreatedBy);
            Assert.Equal("thabo@council.test", stored.ModifiedBy);
        }

        [Fact]
        public async Task Naming_a_headman_gives_them_the_whole_village()
        {
            using var harness = AHarness();

            var model = AValidVillage("Tshiame");
            model.HeadsmenId = TheHeadman;

            var result = await harness.Villages.CreateVillageAsync(model);

            Assert.False(result.IsError, result.Message);

            var village = harness.ReloadVillage("Tshiame");
            var jurisdiction = harness.Context.HeadmanJurisdictions
                .AsNoTracking()
                .Single(j => j.VillageId == village.Id);

            Assert.Equal(TheHeadman, jurisdiction.HeadsmanId);
            Assert.Null(jurisdiction.VillageSectionId);
        }

        [Fact]
        public async Task A_headman_who_does_not_exist_is_refused()
        {
            using var harness = AHarness();

            var model = AValidVillage("Tshiame");
            model.HeadsmenId = Guid.NewGuid();

            var result = await harness.Villages.CreateVillageAsync(model);

            Assert.True(result.IsError);
            Assert.Contains("headman could not be found", result.Message);
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("   ")]
        public async Task A_village_without_a_name_is_refused(string name)
        {
            using var harness = AHarness();

            var result = await harness.Villages.CreateVillageAsync(AValidVillage(name));

            Assert.True(result.IsError);
            Assert.Contains("name is required", result.Message);
        }

        /// <summary>
        /// The province is the council's. The village has no column for it, so the create
        /// form's province was discarded and the listings showed the enum's default.
        /// </summary>
        [Fact]
        public async Task The_province_shown_for_a_village_is_its_councils()
        {
            using var harness = new ServiceHarness();

            harness.GivenAMunicipality();
            harness.GivenAChief(TheChief, "Mofokeng");
            harness.GivenACouncil(TheCouncil, "Bakoena", TheChief, eProvince.Limpopo);

            await harness.Villages.CreateVillageAsync(AValidVillage("Tshiame"));

            var listed = (await harness.Villages.GetAllVillagesAsync()).Single();

            Assert.Equal(eProvince.Limpopo, listed.Province);

        }
    }
}
