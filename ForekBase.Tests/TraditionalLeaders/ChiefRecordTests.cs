// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Purpose:         The senior traditional leader's own record: capture, correction, identity.

#region Usings
using ForekBase.Domain.Entities.Enums;
using ForekBase.Domain.Entities.ViewModels;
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
    /// Covers a traditional leader's record: what is captured, what can be corrected and
    /// what the register refuses.
    /// </summary>
    public class ChiefRecordTests
    {
        /// <summary>Valid South African ID numbers, Luhn check digit included.</summary>
        private const string MosesId = "8001015009087";
        private const string NaledisId = "9202204720083";
        private const string ThabosId = "7505065800089";

        /// <summary>
        /// Four columns the entity carries - contact number, email, the recognising
        /// authority and the proclamation reference - were never written by the service, so
        /// a leader's contact details and the document recognising them could not be held
        /// at all. Requirements 62, 63 and 64.
        /// </summary>
        [Fact]
        public async Task Registering_a_leader_keeps_their_contact_and_recognition_particulars()
        {
            using var harness = new ServiceHarness();

            var response = await harness.Chiefs.AddChiefAsync(AValidLeader(MosesId, "Moses", "Mokoena") with
            {
                ContactNumber = "0825550101",
                Email = "moses@council.test",
                RecognisedBy = "Premier of the Free State",
                RecognitionReference = "PN 142 of 2015",
                ClanName = "Bakoena",
                Lineage = "Son of Kgosi Mokoena",
            });

            Assert.False(response.IsError, response.Message);

            var stored = harness.Context.Chief.AsNoTracking().Single(c => c.IDNumber == MosesId);

            Assert.Equal("0825550101", stored.ContactNumber);
            Assert.Equal("moses@council.test", stored.Email);
            Assert.Equal("Premier of the Free State", stored.RecognisedBy);
            Assert.Equal("PN 142 of 2015", stored.RecognitionReference);
            Assert.Equal("Bakoena", stored.ClanName);
            Assert.Equal("Son of Kgosi Mokoena", stored.Lineage);
        }

        /// <summary>
        /// UpdateChiefAsync had no caller anywhere in the application and there was no edit
        /// form, so a registered leader's record could not be corrected. Requirement 65.
        /// </summary>
        [Fact]
        public async Task A_leaders_record_can_be_corrected()
        {
            using var harness = new ServiceHarness();

            var leader = AValidLeader(MosesId, "Mosess", "Mokoena");
            Assert.False((await harness.Chiefs.AddChiefAsync(leader)).IsError);

            var correction = await harness.Chiefs.UpdateChiefAsync(leader with
            {
                FullName = "Moses",
                ContactNumber = "0825550102",
            });

            Assert.False(correction.IsError, correction.Message);

            harness.Context.ChangeTracker.Clear();
            var stored = harness.Context.Chief.AsNoTracking().Single(c => c.Id == leader.Id);

            Assert.Equal("Moses", stored.FullName);
            Assert.Equal("0825550102", stored.ContactNumber);

            // IEntity.Name is the display label every screen reads, so a corrected name has
            // to reach it as well.
            Assert.Contains("Moses", stored.Name);
        }

        /// <summary>
        /// The edit path used to assign AppointmentStatus straight from the form, which
        /// meant the ordinary correction screen could retire or dismiss a traditional leader
        /// with no reason, no date and nothing in the history - and without clearing
        /// IsActive, so the retired leader kept their ID number locked and went on appearing
        /// as though serving. Standing changes belong to SetStatusAsync.
        /// </summary>
        [Fact]
        public async Task Correcting_a_record_cannot_quietly_end_a_leaders_term()
        {
            using var harness = new ServiceHarness();

            var leader = AValidLeader(MosesId, "Moses", "Mokoena");
            Assert.False((await harness.Chiefs.AddChiefAsync(leader)).IsError);

            await harness.Chiefs.UpdateChiefAsync(leader with
            {
                AppointmentStatus = eAppointmentStatus.Retired,
            });

            harness.Context.ChangeTracker.Clear();
            var stored = harness.Context.Chief.AsNoTracking().Single(c => c.Id == leader.Id);

            Assert.Equal(eAppointmentStatus.Active, stored.AppointmentStatus);
            Assert.True(stored.IsActive);
            Assert.Empty(harness.Context.ChiefChanges.AsNoTracking().Where(c => c.ChiefId == leader.Id));
        }

        /// <summary>
        /// A change of title is part of the record, not a silent overwrite of it.
        /// Requirement 66.
        /// </summary>
        [Fact]
        public async Task A_change_of_title_is_recorded()
        {
            using var harness = new ServiceHarness();

            var leader = AValidLeader(MosesId, "Moses", "Mokoena");
            Assert.False((await harness.Chiefs.AddChiefAsync(leader)).IsError);

            Assert.False((await harness.Chiefs.UpdateChiefAsync(leader with
            {
                Title = eTitle.King,
            })).IsError);

            var history = (await harness.Chiefs.GetHistoryAsync(leader.Id)).ToList();

            var entry = Assert.Single(history);
            Assert.Contains("King", entry.Detail);
            Assert.Equal("clerk@council.test", entry.RecordedBy);
        }

        /// <summary>
        /// Correcting a record must not report a conflict against itself.
        /// </summary>
        [Fact]
        public async Task Correcting_a_record_without_changing_the_id_number_is_allowed()
        {
            using var harness = new ServiceHarness();

            var leader = AValidLeader(MosesId, "Moses", "Mokoena");
            Assert.False((await harness.Chiefs.AddChiefAsync(leader)).IsError);

            var response = await harness.Chiefs.UpdateChiefAsync(leader with { Tribe = eTribes.Zulu });

            Assert.False(response.IsError, response.Message);
        }

        /// <summary>
        /// Two serving leaders sharing an ID number is one person recorded twice. Enforced
        /// by a filtered unique index as well as by the service, which is why these tests
        /// run against a real SQL Server rather than EF Core's in-memory provider.
        /// </summary>
        [Fact]
        public async Task A_serving_leaders_id_number_cannot_be_taken_twice()
        {
            using var harness = new ServiceHarness();

            Assert.False((await harness.Chiefs.AddChiefAsync(AValidLeader(MosesId, "Moses", "Mokoena"))).IsError);

            var second = await harness.Chiefs.AddChiefAsync(AValidLeader(MosesId, "Jacob", "Radebe"));

            Assert.True(second.IsError);
            Assert.Contains(MosesId, second.Message);
            Assert.Single(harness.Context.Chief.AsNoTracking().Where(c => c.IDNumber == MosesId));
        }

        /// <summary>
        /// A leader who has left office must not hold their ID number hostage: the same
        /// person can be registered again, which is exactly why the unique index is
        /// filtered on IsActive rather than applied to the whole table.
        /// </summary>
        [Fact]
        public async Task A_former_leaders_id_number_is_free_again()
        {
            using var harness = new ServiceHarness();

            var first = AValidLeader(MosesId, "Moses", "Mokoena");
            Assert.False((await harness.Chiefs.AddChiefAsync(first)).IsError);

            Assert.False((await harness.Chiefs.SetStatusAsync(
                first.Id, eAppointmentStatus.Retired, "Stood down in favour of his son.")).IsError);

            var again = await harness.Chiefs.AddChiefAsync(AValidLeader(MosesId, "Moses", "Mokoena"));

            Assert.False(again.IsError, again.Message);
            Assert.Equal(2, harness.Context.Chief.AsNoTracking().Count(c => c.IDNumber == MosesId));
        }

        /// <summary>
        /// Requirements 84, 85 and 86: searching and filtering, applied in the database.
        /// </summary>
        [Fact]
        public async Task The_register_can_be_searched_and_filtered()
        {
            using var harness = new ServiceHarness();

            await harness.Chiefs.AddChiefAsync(AValidLeader(MosesId, "Moses", "Mokoena") with
            {
                ClanName = "Bakoena",
                Title = eTitle.Chief,
            });

            await harness.Chiefs.AddChiefAsync(AValidLeader(NaledisId, "Naledi", "Dlamini") with
            {
                ClanName = "Amazizi",
                Title = eTitle.Kgoshigadi,
            });

            var byClan = await harness.Chiefs.GetAllChiefsAsync("Amazizi");
            Assert.Equal("Dlamini", Assert.Single(byClan).LastName);

            var byIdNumber = await harness.Chiefs.GetAllChiefsAsync(MosesId);
            Assert.Equal("Mokoena", Assert.Single(byIdNumber).LastName);

            var byTitle = await harness.Chiefs.GetAllChiefsAsync(title: eTitle.Kgoshigadi);
            Assert.Equal("Dlamini", Assert.Single(byTitle).LastName);

            var byStatus = await harness.Chiefs.GetAllChiefsAsync(appointmentStatus: eAppointmentStatus.Suspended);
            Assert.Empty(byStatus);
        }

        /// <summary>
        /// A leader who has left office is out of the register by default and visible only
        /// when asked for, because a register that mixes serving and former leaders cannot
        /// answer who holds the position today.
        /// </summary>
        [Fact]
        public async Task Former_leaders_are_listed_only_when_asked_for()
        {
            using var harness = new ServiceHarness();

            var serving = AValidLeader(MosesId, "Moses", "Mokoena");
            var retiring = AValidLeader(ThabosId, "Thabo", "Letsie");

            await harness.Chiefs.AddChiefAsync(serving);
            await harness.Chiefs.AddChiefAsync(retiring);

            Assert.False((await harness.Chiefs.SetStatusAsync(
                retiring.Id, eAppointmentStatus.Retired, "Age.")).IsError);

            var current = await harness.Chiefs.GetAllChiefsAsync();
            Assert.Equal("Mokoena", Assert.Single(current).LastName);

            var all = await harness.Chiefs.GetAllChiefsAsync(includeFormer: true);
            Assert.Equal(2, all.Count());
        }

        /// <summary>
        /// A leader with a well-formed but impossible ID number is refused, by the same
        /// validator every other person record in the application is held to. Nothing
        /// validated a chief's ID number at all before this service was wired up.
        /// </summary>
        [Fact]
        public async Task An_invalid_id_number_is_refused()
        {
            using var harness = new ServiceHarness();

            var response = await harness.Chiefs.AddChiefAsync(AValidLeader("8001015009080", "Moses", "Mokoena"));

            Assert.True(response.IsError);
            Assert.Empty(harness.Context.Chief.AsNoTracking());
        }

        /// <summary>
        /// Every chief used to be saved with the year 0001 because the installation date was
        /// on no form, and the entity requires it.
        /// </summary>
        [Fact]
        public async Task An_installation_date_is_required_and_cannot_be_in_the_future()
        {
            using var harness = new ServiceHarness();

            var missing = await harness.Chiefs.AddChiefAsync(
                AValidLeader(MosesId, "Moses", "Mokoena") with { InstalledDate = default });

            Assert.True(missing.IsError);

            var future = await harness.Chiefs.AddChiefAsync(
                AValidLeader(MosesId, "Moses", "Mokoena") with { InstalledDate = DateTime.UtcNow.Date.AddDays(1) });

            Assert.True(future.IsError);
            Assert.Empty(harness.Context.Chief.AsNoTracking());
        }

        /// <summary>
        /// Registration took <c>AppointmentStatus</c> from the form and hardcoded
        /// <c>IsActive = true</c>, so a leader could be registered with a standing that had
        /// already ended and still count as serving. `tms_local` held exactly that: a retired
        /// chief, written by the seeder, still flagged active - so they stayed in the register
        /// of serving leaders with no "Former" badge, and any path trusting <c>IsActive</c>
        /// alone treated them as in office.
        /// </summary>
        /// <param name="status">A standing that ends the tenure.</param>
        [Theory]
        [InlineData(eAppointmentStatus.Retired)]
        [InlineData(eAppointmentStatus.Resigned)]
        [InlineData(eAppointmentStatus.Deceased)]
        [InlineData(eAppointmentStatus.Dismissed)]
        [InlineData(eAppointmentStatus.TermExpired)]
        public async Task A_leader_registered_with_a_standing_that_has_ended_is_not_serving(
            eAppointmentStatus status)
        {
            using var harness = new ServiceHarness();

            var response = await harness.Chiefs.AddChiefAsync(
                AValidLeader(MosesId, "Moses", "Mokoena") with { AppointmentStatus = status });

            // Capturing a predecessor for the historical record is legitimate, so this is
            // allowed. What must not happen is the two columns disagreeing.
            Assert.False(response.IsError, response.Message);

            var stored = harness.Context.Chief.AsNoTracking().Single(c => c.IDNumber == MosesId);

            Assert.Equal(status, stored.AppointmentStatus);
            Assert.False(stored.IsActive);
        }

        /// <summary>
        /// The other half of the rule: a leader registered as serving, or in any standing that
        /// does not end the tenure, is active. Without this the fix above could be "always
        /// false" and still pass.
        /// </summary>
        /// <param name="status">A standing that leaves the tenure in place.</param>
        [Theory]
        [InlineData(eAppointmentStatus.Active)]
        [InlineData(eAppointmentStatus.Acting)]
        [InlineData(eAppointmentStatus.Suspended)]
        [InlineData(eAppointmentStatus.Disputed)]
        [InlineData(eAppointmentStatus.PendingRecognition)]
        public async Task A_leader_whose_tenure_stands_is_serving(eAppointmentStatus status)
        {
            using var harness = new ServiceHarness();

            var response = await harness.Chiefs.AddChiefAsync(
                AValidLeader(MosesId, "Moses", "Mokoena") with { AppointmentStatus = status });

            Assert.False(response.IsError, response.Message);

            var stored = harness.Context.Chief.AsNoTracking().Single(c => c.IDNumber == MosesId);

            Assert.Equal(status, stored.AppointmentStatus);
            Assert.True(stored.IsActive);
        }

        /// <summary>Builds a leader that passes validation, for a test to vary.</summary>
        /// <param name="idNumber">The leader's ID number.</param>
        /// <param name="givenName">The leader's given name.</param>
        /// <param name="surname">The leader's surname.</param>
        /// <returns>A registrable traditional leader.</returns>
        private static ChiefViewModel AValidLeader(string idNumber, string givenName, string surname)
            => new()
            {
                Id = Guid.NewGuid(),
                Title = eTitle.Chief,
                FullName = givenName,
                LastName = surname,
                IDNumber = idNumber,
                Gender = eGender.Male,
                Tribe = eTribes.Sotho,
                InstalledDate = new DateTime(2015, 3, 1),
                AppointmentStatus = eAppointmentStatus.Active,
            };
    }
}
