// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Purpose:         Tests for editing, deactivating and reactivating a village.

#region Usings
using ForekBase.Domain.Entities.Enums;
using ForekBase.Domain.Entities.ViewModels.Village;
using ForekBase.Tests.Infrastructure;
using System;
using System.Linq;
using System.Threading.Tasks;
#endregion

namespace ForekBase.Tests.Village
{
    /// <summary>
    /// What can be changed about a village after it is registered, and what taking one out
    /// of use does to the records hanging off it.
    /// </summary>
    public class VillageLifecycleTests
    {
        private static readonly Guid TheChief = Guid.Parse("33333333-3333-3333-3333-333333333333");
        private static readonly Guid TheCouncil = Guid.Parse("55555555-5555-5555-5555-555555555555");

        private static async Task<(ServiceHarness Harness, Guid VillageId)> ARegisteredVillageAsync(
            string name = "Tshiame")
        {
            var harness = new ServiceHarness();

            harness.GivenAMunicipality();
            harness.GivenAChief(TheChief, "Mofokeng");
            harness.GivenACouncil(TheCouncil, "Bakoena", TheChief);

            await harness.Villages.CreateVillageAsync(new CreateVillageViewModel
            {
                Name = name,
                TraditionalCouncilId = TheCouncil,
                Region = "Thabo Mofutsanyana",
                FoundedDate = new DateTime(1950, 1, 1),
                Population = 1200,
                LandHectares = 450,
                Latitude = -28.25,
                Longitude = 28.75,
            });

            return (harness, harness.ReloadVillage(name).Id);
        }

        private static UpdateVillageViewModel AnEdit(string name = "Tshiame") => new()
        {
            Name = name,
            Description = "Updated description",
            Region = "Maluti",
            FoundedDate = new DateTime(1948, 6, 1),
            Language = eLanguage.Sesotho,
            Culture = eCulture.Sotho,
            Tribe = eTribes.Sotho,
            Population = 1500,
            LandHectares = 500,
            Moto = "Unity",
            Latitude = -28.3,
            Longitude = 28.8,
        };

        /// <summary>
        /// The update model held a Name and a misspelled CheifId, and the service mapped it
        /// on - so the name was the only thing about a village that could be corrected.
        /// </summary>
        [Fact]
        public async Task Every_editable_field_is_actually_saved()
        {
            var (harness, villageId) = await ARegisteredVillageAsync();
            using var _ = harness;

            var result = await harness.Villages.UpdateVillageAsync(villageId, AnEdit());

            Assert.False(result.IsError, result.Message);

            var stored = harness.ReloadVillage("Tshiame");

            Assert.Equal("Updated description", stored.Description);
            Assert.Equal("Maluti", stored.Region);
            Assert.Equal(new DateTime(1948, 6, 1), stored.FoundedDate);
            Assert.Equal(1500, stored.Population);
            Assert.Equal(500, stored.LandHectares);
            Assert.Equal("Unity", stored.Moto);
            Assert.Equal(-28.3, stored.Latitude);
            Assert.Equal(28.8, stored.Longitude);
        }

        [Fact]
        public async Task An_edit_records_who_made_it()
        {
            var (harness, villageId) = await ARegisteredVillageAsync();
            using var _ = harness;

            await harness.Villages.UpdateVillageAsync(villageId, AnEdit());

            Assert.Equal("clerk@council.test", harness.ReloadVillage("Tshiame").ModifiedBy);
        }

        /// <summary>
        /// Create refused a duplicate name and update did not, so a village could simply be
        /// renamed onto another one.
        /// </summary>
        [Fact]
        public async Task A_village_cannot_be_renamed_onto_another_village()
        {
            var (harness, _) = await ARegisteredVillageAsync();
            using var __ = harness;

            await harness.Villages.CreateVillageAsync(new CreateVillageViewModel
            {
                Name = "Mahlakeng",
                TraditionalCouncilId = TheCouncil,
                Latitude = -28.25,
                Longitude = 28.75,
            });

            var second = harness.ReloadVillage("Mahlakeng");

            var result = await harness.Villages.UpdateVillageAsync(second.Id, AnEdit("Tshiame"));

            Assert.True(result.IsError);
            Assert.Contains("already exists", result.Message);
            Assert.Equal("Mahlakeng", harness.ReloadVillage("Mahlakeng").Name);
        }

        [Fact]
        public async Task A_village_can_keep_its_own_name_on_an_edit()
        {
            var (harness, villageId) = await ARegisteredVillageAsync();
            using var _ = harness;

            var result = await harness.Villages.UpdateVillageAsync(villageId, AnEdit("Tshiame"));

            Assert.False(result.IsError, result.Message);
        }

        [Fact]
        public async Task An_edit_with_an_impossible_position_is_refused()
        {
            var (harness, villageId) = await ARegisteredVillageAsync();
            using var _ = harness;

            var edit = AnEdit();
            edit.Latitude = 2000;

            var result = await harness.Villages.UpdateVillageAsync(villageId, edit);

            Assert.True(result.IsError);
            Assert.Contains("must be between", result.Message);
            Assert.Equal(-28.25, harness.ReloadVillage("Tshiame").Latitude);
        }

        /// <summary>
        /// This called the repository soft delete, whose only mutation is commented out, and
        /// then never called SaveChanges either - it reported success and changed nothing,
        /// twice over.
        /// </summary>
        [Fact]
        public async Task Deactivating_a_village_actually_deactivates_it()
        {
            var (harness, villageId) = await ARegisteredVillageAsync();
            using var _ = harness;

            var result = await harness.Villages.DeleteVillageAsync(villageId);

            Assert.False(result.IsError, result.Message);
            Assert.False(harness.ReloadVillage("Tshiame").IsActive);
        }

        [Fact]
        public async Task Deactivating_a_village_twice_is_refused_rather_than_reported_as_done()
        {
            var (harness, villageId) = await ARegisteredVillageAsync();
            using var _ = harness;

            await harness.Villages.DeleteVillageAsync(villageId);

            var result = await harness.Villages.DeleteVillageAsync(villageId);

            Assert.True(result.IsError);
            Assert.Contains("already inactive", result.Message);
        }

        [Fact]
        public async Task A_deactivated_village_drops_out_of_the_pickers()
        {
            var (harness, villageId) = await ARegisteredVillageAsync();
            using var _ = harness;

            await harness.Villages.DeleteVillageAsync(villageId);

            Assert.Empty(await harness.Villages.GetVillagesForSelectAsync());
            Assert.Empty(await harness.Villages.GetAllVillagesAsync());
        }

        [Fact]
        public async Task A_deactivated_village_is_still_reachable_when_asked_for()
        {
            var (harness, villageId) = await ARegisteredVillageAsync();
            using var _ = harness;

            await harness.Villages.DeleteVillageAsync(villageId);

            var listed = await harness.Villages.GetAllVillagesAsync(includeInactive: true);

            Assert.Single(listed);
            Assert.False(listed.Single().IsActive);
        }

        /// <summary>
        /// There was no way back: deactivation set IsActive false, every listing filtered on
        /// it, and nothing in the application could restore it.
        /// </summary>
        [Fact]
        public async Task A_deactivated_village_can_be_brought_back()
        {
            var (harness, villageId) = await ARegisteredVillageAsync();
            using var _ = harness;

            await harness.Villages.DeleteVillageAsync(villageId);

            var result = await harness.Villages.ReactivateVillageAsync(villageId);

            Assert.False(result.IsError, result.Message);
            Assert.True(harness.ReloadVillage("Tshiame").IsActive);
            Assert.Single(await harness.Villages.GetAllVillagesAsync());
        }

        [Fact]
        public async Task Reactivating_an_active_village_is_refused()
        {
            var (harness, villageId) = await ARegisteredVillageAsync();
            using var _ = harness;

            var result = await harness.Villages.ReactivateVillageAsync(villageId);

            Assert.True(result.IsError);
            Assert.Contains("already active", result.Message);
        }

        [Fact]
        public async Task Deactivation_retains_the_records_under_the_village()
        {
            var (harness, villageId) = await ARegisteredVillageAsync();
            using var _ = harness;

            harness.Context.Add(new Domain.Entities.VillageSection
            {
                Id = Guid.NewGuid(),
                VillageId = villageId,
                SectionName = "Section A",
                Name = "Section A",
            });
            await harness.Context.SaveChangesAsync();

            await harness.Villages.DeleteVillageAsync(villageId);

            Assert.Single(harness.Context.VillageSections.Where(s => s.VillageId == villageId));
            Assert.NotNull(harness.ReloadVillage("Tshiame"));
        }

        [Fact]
        public async Task A_village_that_does_not_exist_is_reported_as_not_found()
        {
            var (harness, _) = await ARegisteredVillageAsync();
            using var __ = harness;

            var result = await harness.Villages.UpdateVillageAsync(Guid.NewGuid(), AnEdit());

            Assert.True(result.IsError);
            Assert.Contains("not found", result.Message);
        }
    }
}
