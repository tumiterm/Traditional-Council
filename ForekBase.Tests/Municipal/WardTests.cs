// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Purpose:         Tests for municipal electoral wards.

#region Usings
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
    /// Adding, correcting and retiring a municipal ward.
    /// </summary>
    public class WardTests
    {
        private static ServiceHarness AHarness(string signedInUser = "clerk@council.test")
        {
            var harness = new ServiceHarness(signedInUser);
            harness.GivenAMunicipality();
            return harness;
        }

        private static WardViewModel AWard(int number, string description = "Phuthaditjhaba North") => new()
        {
            Number = number,
            Description = description,
            MunicipalityId = ServiceHarness.MunicipalityId,
        };

        private static Domain.Entities.Ward Reload(ServiceHarness harness, int number)
            => harness.Context.Ward.AsNoTracking().Single(w => w.Number == number);

        [Fact]
        public async Task A_valid_ward_is_added()
        {
            using var harness = AHarness();

            var result = await harness.Wards.AddWardAsync(AWard(5));

            Assert.False(result.IsError, result.Message);
            Assert.Equal(ServiceHarness.MunicipalityId, Reload(harness, 5).MunicipalityId);
        }

        [Fact]
        public async Task A_ward_without_a_municipality_is_refused()
        {
            using var harness = AHarness();

            var model = AWard(5);
            model.MunicipalityId = Guid.Empty;

            var result = await harness.Wards.AddWardAsync(model);

            Assert.True(result.IsError);
            Assert.Contains("municipality must be selected", result.Message);
        }

        [Fact]
        public async Task A_ward_naming_a_municipality_that_does_not_exist_is_refused()
        {
            using var harness = AHarness();

            var model = AWard(5);
            model.MunicipalityId = Guid.NewGuid();

            var result = await harness.Wards.AddWardAsync(model);

            Assert.True(result.IsError);
            Assert.Contains("could not be found", result.Message);
        }

        /// <summary>
        /// The duplicate check was on Description, so one municipality could hold two wards
        /// numbered 5 while being refused two called "Ward 5".
        /// </summary>
        [Fact]
        public async Task A_duplicate_ward_number_in_the_same_municipality_is_refused()
        {
            using var harness = AHarness();

            await harness.Wards.AddWardAsync(AWard(5, "North"));

            var result = await harness.Wards.AddWardAsync(AWard(5, "South"));

            Assert.True(result.IsError);
            Assert.Contains("already exists", result.Message);
        }

        [Fact]
        public async Task The_database_itself_refuses_a_duplicate_ward_number()
        {
            using var harness = AHarness();

            await harness.Wards.AddWardAsync(AWard(5));

            harness.Context.Add(new Domain.Entities.Ward
            {
                Number = 5,
                Description = "Another five",
                MunicipalityId = ServiceHarness.MunicipalityId,
            });

            await Assert.ThrowsAnyAsync<DbUpdateException>(() => harness.Context.SaveChangesAsync());
        }

        [Fact]
        public async Task The_same_ward_number_is_allowed_in_a_different_municipality()
        {
            using var harness = AHarness();

            var other = Guid.NewGuid();
            harness.Context.Add(new Domain.Entities.Municipality { Id = other, Name = "Setsoto", Code = "FS191" });
            await harness.Context.SaveChangesAsync();

            await harness.Wards.AddWardAsync(AWard(5));

            var model = AWard(5);
            model.MunicipalityId = other;

            var result = await harness.Wards.AddWardAsync(model);

            Assert.False(result.IsError, result.Message);
            Assert.Equal(2, harness.Context.Ward.Count(w => w.Number == 5));
        }

        /// <summary>
        /// The service assigned Municipality straight from the posted view model, so a
        /// crafted post could reach a table every council in the system shares.
        /// </summary>
        [Fact]
        public async Task A_posted_municipality_entity_cannot_create_one_through_a_ward()
        {
            using var harness = AHarness();

            var model = AWard(5);
            model.Municipality = new Domain.Entities.Municipality
            {
                Id = Guid.NewGuid(),
                Name = "Injected",
                Code = "XX999",
            };

            await harness.Wards.AddWardAsync(model);

            Assert.False(harness.Context.Municipalities.Any(m => m.Name == "Injected"));
        }

        [Fact]
        public async Task The_signed_in_user_is_recorded_on_the_audit_columns()
        {
            using var harness = AHarness("thabo@council.test");

            await harness.Wards.AddWardAsync(AWard(5));

            Assert.Equal("thabo@council.test", Reload(harness, 5).CreatedBy);
        }

        /// <summary>
        /// Updating loaded a collection, mapped a view model onto it, and saved through the
        /// ServiceProvider repository. Every call ended in the catch.
        /// </summary>
        [Fact]
        public async Task Updating_a_ward_actually_updates_it()
        {
            using var harness = AHarness();

            await harness.Wards.AddWardAsync(AWard(5, "North"));
            var ward = Reload(harness, 5);

            var result = await harness.Wards.UpdateWardAsync(new WardViewModel
            {
                Id = ward.Id,
                Number = 6,
                Description = "North East",
                MunicipalityId = ServiceHarness.MunicipalityId,
            });

            Assert.False(result.IsError, result.Message);

            var updated = Reload(harness, 6);

            Assert.Equal("North East", updated.Description);
            Assert.Equal("clerk@council.test", updated.ModifiedBy);
        }

        [Fact]
        public async Task Renaming_a_ward_onto_an_existing_number_is_refused()
        {
            using var harness = AHarness();

            await harness.Wards.AddWardAsync(AWard(5));
            await harness.Wards.AddWardAsync(AWard(6));

            var six = Reload(harness, 6);

            var result = await harness.Wards.UpdateWardAsync(new WardViewModel
            {
                Id = six.Id,
                Number = 5,
                MunicipalityId = ServiceHarness.MunicipalityId,
            });

            Assert.True(result.IsError);
            Assert.Contains("already exists", result.Message);
        }

        /// <summary>
        /// The guard tested an ICollection for null, which an empty one is not, so a ward
        /// that did not exist passed straight through.
        /// </summary>
        [Fact]
        public async Task Updating_a_ward_that_does_not_exist_is_reported_as_not_found()
        {
            using var harness = AHarness();

            var result = await harness.Wards.UpdateWardAsync(new WardViewModel
            {
                Id = Guid.NewGuid(),
                Number = 5,
                MunicipalityId = ServiceHarness.MunicipalityId,
            });

            Assert.True(result.IsError);
            Assert.Contains("not found", result.Message);
        }

        [Fact]
        public async Task A_ward_can_be_taken_out_of_use_and_drops_out_of_the_pickers()
        {
            using var harness = AHarness();

            await harness.Wards.AddWardAsync(AWard(5));
            var ward = Reload(harness, 5);

            var result = await harness.Wards.DeactivateWardAsync(ward.Id);

            Assert.False(result.IsError, result.Message);
            Assert.False(Reload(harness, 5).IsActive);
            Assert.Empty(await harness.Wards.GetWardsByMunicipality(ServiceHarness.MunicipalityId));
            Assert.Empty(await harness.Wards.GetWardsForSelectAsync());
            Assert.Single(await harness.Wards.GetAllWardsAsync(includeInactive: true));
        }

        [Fact]
        public async Task Deactivating_a_ward_twice_is_refused()
        {
            using var harness = AHarness();

            await harness.Wards.AddWardAsync(AWard(5));
            var ward = Reload(harness, 5);

            await harness.Wards.DeactivateWardAsync(ward.Id);
            var result = await harness.Wards.DeactivateWardAsync(ward.Id);

            Assert.True(result.IsError);
            Assert.Contains("already inactive", result.Message);
        }

        /// <summary>
        /// This fed the ward dropdowns, which call it whenever the municipality select
        /// changes - including when it is cleared. It used to throw.
        /// </summary>
        [Fact]
        public async Task An_empty_municipality_id_comes_back_empty_rather_than_throwing()
        {
            using var harness = AHarness();

            Assert.Empty(await harness.Wards.GetWardsByMunicipality(Guid.Empty));
        }

        [Fact]
        public async Task A_ward_that_does_not_exist_comes_back_null()
        {
            using var harness = AHarness();

            Assert.Null(await harness.Wards.GetWardByIdAsync(Guid.NewGuid()));
            Assert.Null(await harness.Wards.GetWardByIdAsync(Guid.Empty));
        }

        [Fact]
        public async Task A_ward_reads_back_with_its_municipality_name_and_no_entity()
        {
            using var harness = AHarness();

            await harness.Wards.AddWardAsync(AWard(5));
            var ward = Reload(harness, 5);

            var read = await harness.Wards.GetWardByIdAsync(ward.Id);

            Assert.Equal("Maluti-a-Phofung", read.MunicipalityName);
            Assert.Null(read.Municipality);
        }
    }
}
