// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Purpose:         Tests for municipalities - shared public geography.

#region Usings
using ForekBase.Domain.Entities.Enums;
using ForekBase.Domain.Entities.ViewModels.Municipal;
using ForekBase.Tests.Infrastructure;
using Microsoft.EntityFrameworkCore;
using System;
using System.Linq;
using System.Threading.Tasks;
#endregion

namespace ForekBase.Tests.Municipal
{
    /// <summary>
    /// Registering and reading municipalities.
    /// </summary>
    public class MunicipalityTests
    {
        private static MunicipalityViewModel AValidMunicipality(string name, string code) => new()
        {
            Name = name,
            Code = code,
            Category = eMunicipalityCategory.Local,
            Province = eProvince.FreeState,
            DistrictName = "Thabo Mofutsanyana",
            Region = "Eastern Free State",
            Mayor = "M. Radebe",
            AreaSquareMeter = 4338,
            StreetLine = "1 Setsoto Street",
            PostalCode = 9870,
            city = "Phuthaditjhaba",
            Email = "info@map.gov.za",
            PhoneNumber = "0587180000",
        };

        /// <summary>
        /// The registration form never collected the code, so every municipality was stored
        /// with an empty one and the pickers read "() Name Municipality".
        /// </summary>
        [Fact]
        public async Task A_municipality_without_a_code_is_refused()
        {
            using var harness = new ServiceHarness();

            var model = AValidMunicipality("Setsoto", code: null);

            var result = await harness.Municipalities.AddMunicipalityAsync(model);

            Assert.True(result.IsError);
            Assert.Contains("municipal code is required", result.Message);
        }

        [Fact]
        public async Task A_municipality_without_a_name_is_refused()
        {
            using var harness = new ServiceHarness();

            var result = await harness.Municipalities.AddMunicipalityAsync(AValidMunicipality("  ", "FS191"));

            Assert.True(result.IsError);
            Assert.Contains("name is required", result.Message);
        }

        [Fact]
        public async Task A_valid_municipality_is_stored_with_its_code_upper_cased()
        {
            using var harness = new ServiceHarness();

            var result = await harness.Municipalities.AddMunicipalityAsync(AValidMunicipality("Setsoto", " fs191 "));

            Assert.False(result.IsError, result.Message);

            var stored = harness.Context.Municipalities.AsNoTracking().Single(m => m.Name == "Setsoto");

            Assert.Equal("FS191", stored.Code);
            Assert.True(stored.IsActive);
        }

        [Fact]
        public async Task A_duplicate_code_is_refused()
        {
            using var harness = new ServiceHarness();

            await harness.Municipalities.AddMunicipalityAsync(AValidMunicipality("Setsoto", "FS191"));

            var result = await harness.Municipalities.AddMunicipalityAsync(AValidMunicipality("Dihlabeng", "FS191"));

            Assert.True(result.IsError);
            Assert.Contains("already in use", result.Message);
        }

        [Fact]
        public async Task A_duplicate_name_is_refused()
        {
            using var harness = new ServiceHarness();

            await harness.Municipalities.AddMunicipalityAsync(AValidMunicipality("Setsoto", "FS191"));

            var result = await harness.Municipalities.AddMunicipalityAsync(AValidMunicipality("Setsoto", "FS192"));

            Assert.True(result.IsError);
            Assert.Contains("already exists", result.Message);
        }

        /// <summary>The index behind the service's reads, which two requests can both pass.</summary>
        [Fact]
        public async Task The_database_itself_refuses_a_duplicate_code()
        {
            using var harness = new ServiceHarness();

            await harness.Municipalities.AddMunicipalityAsync(AValidMunicipality("Setsoto", "FS191"));

            harness.Context.Add(new Domain.Entities.Municipality { Name = "Dihlabeng", Code = "FS191" });

            await Assert.ThrowsAnyAsync<DbUpdateException>(() => harness.Context.SaveChangesAsync());
        }

        [Fact]
        public async Task The_signed_in_user_is_recorded_on_the_audit_columns()
        {
            using var harness = new ServiceHarness("thabo@council.test");

            await harness.Municipalities.AddMunicipalityAsync(AValidMunicipality("Setsoto", "FS191"));

            var stored = harness.Context.Municipalities.AsNoTracking().Single(m => m.Name == "Setsoto");

            Assert.Equal("thabo@council.test", stored.CreatedBy);
        }

        /// <summary>
        /// This threw a bare Exception("Error: municipality not found"), so asking for one
        /// that is not there was a 500 rather than a not-found.
        /// </summary>
        [Fact]
        public async Task A_municipality_that_does_not_exist_comes_back_null()
        {
            using var harness = new ServiceHarness();

            Assert.Null(await harness.Municipalities.GetMunicipalityByIdAsync(Guid.NewGuid()));
            Assert.Null(await harness.Municipalities.GetMunicipalityByIdAsync(Guid.Empty));
        }

        /// <summary>
        /// The projection reads these and nothing was included, so they were always empty.
        /// </summary>
        [Fact]
        public async Task Reading_a_municipality_brings_its_address_contact_and_wards_with_it()
        {
            using var harness = new ServiceHarness();

            await harness.Municipalities.AddMunicipalityAsync(AValidMunicipality("Setsoto", "FS191"));

            var stored = harness.Context.Municipalities.AsNoTracking().Single(m => m.Name == "Setsoto");
            harness.GivenAWard(Guid.NewGuid(), 1, stored.Id);
            harness.GivenAWard(Guid.NewGuid(), 2, stored.Id);

            var read = await harness.Municipalities.GetMunicipalityByIdAsync(stored.Id);

            Assert.NotNull(read.Address);
            Assert.Equal("1 Setsoto Street", read.Address.StreetLine);
            Assert.NotNull(read.ContactDetails);
            Assert.Equal("info@map.gov.za", read.ContactDetails.Email);
            Assert.Equal(2, read.Wards.Count);
        }

        /// <summary>
        /// NumberOfWards was a column the form set by hand, beside the ward rows themselves.
        /// </summary>
        [Fact]
        public async Task The_ward_count_is_counted_rather_than_typed()
        {
            using var harness = new ServiceHarness();

            await harness.Municipalities.AddMunicipalityAsync(AValidMunicipality("Setsoto", "FS191"));

            var stored = harness.Context.Municipalities.AsNoTracking().Single(m => m.Name == "Setsoto");

            Assert.Equal(0, (await harness.Municipalities.GetMunicipalityByIdAsync(stored.Id)).NumberOfWards);

            harness.GivenAWard(Guid.NewGuid(), 1, stored.Id);
            harness.GivenAWard(Guid.NewGuid(), 2, stored.Id);
            harness.GivenAWard(Guid.NewGuid(), 3, stored.Id);

            Assert.Equal(3, (await harness.Municipalities.GetMunicipalityByIdAsync(stored.Id)).NumberOfWards);
        }

        [Fact]
        public async Task The_picker_labels_a_municipality_with_its_code()
        {
            using var harness = new ServiceHarness();

            await harness.Municipalities.AddMunicipalityAsync(AValidMunicipality("Setsoto", "FS191"));

            var listed = (await harness.Municipalities.GetMunicipalitiesForSelectAsync()).Single();

            Assert.Equal("(FS191) Setsoto Municipality", listed.DisplayText);
        }

        [Fact]
        public async Task An_empty_village_id_comes_back_null_rather_than_throwing()
        {
            using var harness = new ServiceHarness();

            Assert.Null(await harness.Municipalities.GetMunicipalityByVillage(Guid.Empty));
        }
    }
}
