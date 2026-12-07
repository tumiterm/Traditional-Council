// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Purpose:         Tests for shared councillors, ward assignment and visibility scoping.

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
    /// The ward relationship, and what a council can see now that councillors are shared.
    /// </summary>
    /// <remarks>
    /// Covers requirements 9, 10, 19 and 21, and the core of 23.
    /// </remarks>
    public class CouncillorWardTests
    {
        private const string ValidId = "8001015009087";
        private const string OtherValidId = "9202204720083";

        private static readonly Guid TheChief = Guid.Parse("33333333-3333-3333-3333-333333333333");
        private static readonly Guid CouncilA = Guid.Parse("55555555-5555-5555-5555-55555555555a");
        private static readonly Guid CouncilB = Guid.Parse("55555555-5555-5555-5555-55555555555b");
        private static readonly Guid WardOne = Guid.Parse("77777777-7777-7777-7777-777777777771");
        private static readonly Guid WardTwo = Guid.Parse("77777777-7777-7777-7777-777777777772");
        private static readonly Guid OtherMunicipality = Guid.Parse("88888888-8888-8888-8888-888888888888");
        private static readonly Guid WardElsewhere = Guid.Parse("99999999-9999-9999-9999-999999999999");

        /// <summary>One municipality, two wards, and a second municipality with its own ward.</summary>
        private static ServiceHarness AHarness()
        {
            var harness = new ServiceHarness();

            harness.GivenAMunicipality();
            harness.GivenAChief(TheChief, "Mofokeng");
            harness.GivenACouncil(CouncilA, "Bakoena", TheChief);
            harness.GivenAWard(WardOne, 1, ServiceHarness.MunicipalityId);
            harness.GivenAWard(WardTwo, 2, ServiceHarness.MunicipalityId);

            harness.Context.Add(new Domain.Entities.Municipality
            {
                Id = OtherMunicipality,
                Name = "Setsoto",
                Code = "FS191",
            });
            harness.Context.SaveChanges();
            harness.GivenAWard(WardElsewhere, 9, OtherMunicipality);

            return harness;
        }

        private static CouncillorViewModel ACouncillor(
            string fullName = "Nomsa",
            string idNumber = ValidId,
            eCouncillorType type = eCouncillorType.WardCouncillor,
            Guid? wardId = null,
            Guid? municipalityId = null) => new()
            {
                Title = eTitle.Ms,
                FullName = fullName,
                LastName = "Dlamini",
                IdNumber = idNumber,
                CouncillorType = type,
                WardId = type == eCouncillorType.WardCouncillor ? wardId ?? WardOne : wardId,
                MunicipalityId = municipalityId ?? ServiceHarness.MunicipalityId,
                TermStartDate = new DateTime(2021, 11, 1),
                AppointmentStatus = eAppointmentStatus.Active,
            };

        #region The ward rule

        /// <summary>Requirement 9.</summary>
        [Fact]
        public async Task A_ward_councillor_must_be_given_a_ward()
        {
            using var harness = AHarness();
            await harness.CouncilWards.DeclareAsync(CouncilA, WardOne);

            var model = ACouncillor();
            model.WardId = null;

            var result = await harness.Councillors.AddCouncillorAsync(model);

            Assert.True(result.IsError);
            Assert.Contains("must be assigned a municipal ward", result.Message);
        }

        /// <summary>
        /// Requirement 10. The old ForcedWardFK was non-nullable, so a PR councillor was
        /// forced to carry a ward id - in practice Guid.Empty.
        /// </summary>
        [Fact]
        public async Task A_pr_councillor_is_registered_without_a_ward()
        {
            using var harness = AHarness();
            await harness.CouncilWards.DeclareAsync(CouncilA, WardOne);

            var result = await harness.Councillors.AddCouncillorAsync(
                ACouncillor(type: eCouncillorType.PRCouncillor));

            Assert.False(result.IsError, result.Message);
            Assert.Empty(harness.Context.CouncillorWards.Where(a => a.IsActive));
        }

        [Fact]
        public async Task A_pr_councillor_given_a_ward_is_refused()
        {
            using var harness = AHarness();
            await harness.CouncilWards.DeclareAsync(CouncilA, WardOne);

            var result = await harness.Councillors.AddCouncillorAsync(
                ACouncillor(type: eCouncillorType.PRCouncillor, wardId: WardOne));

            Assert.True(result.IsError);
            Assert.Contains("does not hold a ward", result.Message);
        }

        /// <summary>
        /// The old column had no foreign key, so it could name a ward in any municipality -
        /// or a value that was not a ward at all.
        /// </summary>
        [Fact]
        public async Task A_ward_in_another_municipality_is_refused()
        {
            using var harness = AHarness();
            await harness.CouncilWards.DeclareAsync(CouncilA, WardOne);

            var result = await harness.Councillors.AddCouncillorAsync(ACouncillor(wardId: WardElsewhere));

            Assert.True(result.IsError);
            Assert.Contains("not in the selected municipality", result.Message);
        }

        [Fact]
        public async Task A_ward_that_does_not_exist_is_refused()
        {
            using var harness = AHarness();
            await harness.CouncilWards.DeclareAsync(CouncilA, WardOne);

            var result = await harness.Councillors.AddCouncillorAsync(ACouncillor(wardId: Guid.NewGuid()));

            Assert.True(result.IsError);
            Assert.Contains("could not be found", result.Message);
        }

        [Fact]
        public async Task Registering_a_ward_councillor_creates_the_assignment()
        {
            using var harness = AHarness();
            await harness.CouncilWards.DeclareAsync(CouncilA, WardOne);

            await harness.Councillors.AddCouncillorAsync(ACouncillor());

            var assignment = harness.Context.CouncillorWards.AsNoTracking().Single();

            Assert.Equal(WardOne, assignment.WardId);
            Assert.True(assignment.IsSubstantive);
            Assert.Null(assignment.EndedOn);
            Assert.Equal(new DateTime(2021, 11, 1), assignment.StartedOn);
        }

        #endregion

        #region One substantive councillor per ward

        /// <summary>Requirement 21.</summary>
        [Fact]
        public async Task A_second_substantive_councillor_for_the_same_ward_is_refused()
        {
            using var harness = AHarness();
            await harness.CouncilWards.DeclareAsync(CouncilA, WardOne);

            await harness.Councillors.AddCouncillorAsync(ACouncillor());

            var result = await harness.Councillors.AddCouncillorAsync(
                ACouncillor(fullName: "Sipho", idNumber: OtherValidId, wardId: WardOne));

            Assert.True(result.IsError);
            Assert.Contains("already has a substantive councillor", result.Message);
        }

        [Fact]
        public async Task A_different_ward_in_the_same_municipality_is_fine()
        {
            using var harness = AHarness();
            await harness.CouncilWards.DeclareAsync(CouncilA, WardOne);
            await harness.CouncilWards.DeclareAsync(CouncilA, WardTwo);

            await harness.Councillors.AddCouncillorAsync(ACouncillor());

            var result = await harness.Councillors.AddCouncillorAsync(
                ACouncillor(fullName: "Sipho", idNumber: OtherValidId, wardId: WardTwo));

            Assert.False(result.IsError, result.Message);
            Assert.Equal(2, await harness.Context.CouncillorWards.CountAsync(a => a.IsActive));
        }

        /// <summary>The index behind the service's read, which two requests can both pass.</summary>
        [Fact]
        public async Task The_database_itself_refuses_two_current_substantive_councillors_for_a_ward()
        {
            using var harness = AHarness();
            await harness.CouncilWards.DeclareAsync(CouncilA, WardOne);
            await harness.Councillors.AddCouncillorAsync(ACouncillor());

            harness.Context.Add(new Domain.Entities.CouncillorWard
            {
                CouncillorId = harness.Context.Councillor.AsNoTracking().Single().Id,
                WardId = WardOne,
                StartedOn = DateTime.UtcNow.Date,
                IsSubstantive = true,
                Name = "Conflicting",
            });

            await Assert.ThrowsAnyAsync<DbUpdateException>(() => harness.Context.SaveChangesAsync());
        }

        /// <summary>
        /// An acting councillor serves alongside a vacancy or a suspended officeholder, so
        /// the index is filtered on IsSubstantive and does not constrain them.
        /// </summary>
        [Fact]
        public async Task An_acting_assignment_does_not_collide_with_the_substantive_one()
        {
            using var harness = AHarness();
            await harness.CouncilWards.DeclareAsync(CouncilA, WardOne);
            await harness.Councillors.AddCouncillorAsync(ACouncillor());

            harness.Context.Add(new Domain.Entities.CouncillorWard
            {
                CouncillorId = harness.Context.Councillor.AsNoTracking().Single().Id,
                WardId = WardOne,
                StartedOn = DateTime.UtcNow.Date,
                IsSubstantive = false,
                Name = "Acting",
            });

            await harness.Context.SaveChangesAsync();

            Assert.Equal(2, await harness.Context.CouncillorWards.CountAsync(a => a.WardId == WardOne));
        }

        #endregion

        #region Changing ward

        /// <summary>
        /// The core of requirement 23: the previous assignment is ended rather than
        /// overwritten, so the councillor who held the ward is still on record.
        /// </summary>
        [Fact]
        public async Task Moving_a_councillor_to_another_ward_ends_the_old_assignment()
        {
            using var harness = AHarness();
            await harness.CouncilWards.DeclareAsync(CouncilA, WardOne);
            await harness.CouncilWards.DeclareAsync(CouncilA, WardTwo);

            await harness.Councillors.AddCouncillorAsync(ACouncillor());
            var councillor = harness.Context.Councillor.AsNoTracking().Single();

            var edit = ACouncillor(wardId: WardTwo);
            edit.Id = councillor.Id;

            var result = await harness.Councillors.UpdateCouncillorAsync(edit);

            Assert.False(result.IsError, result.Message);

            var assignments = harness.Context.CouncillorWards.AsNoTracking()
                .Where(a => a.CouncillorId == councillor.Id)
                .ToList();

            Assert.Equal(2, assignments.Count);
            Assert.NotNull(assignments.Single(a => a.WardId == WardOne).EndedOn);
            Assert.Null(assignments.Single(a => a.WardId == WardTwo).EndedOn);
        }

        [Fact]
        public async Task Becoming_a_pr_councillor_ends_the_ward_assignment()
        {
            using var harness = AHarness();
            await harness.CouncilWards.DeclareAsync(CouncilA, WardOne);

            await harness.Councillors.AddCouncillorAsync(ACouncillor());
            var councillor = harness.Context.Councillor.AsNoTracking().Single();

            var edit = ACouncillor(type: eCouncillorType.PRCouncillor);
            edit.Id = councillor.Id;

            var result = await harness.Councillors.UpdateCouncillorAsync(edit);

            Assert.False(result.IsError, result.Message);
            Assert.NotNull(harness.Context.CouncillorWards.AsNoTracking().Single().EndedOn);
        }

        [Fact]
        public async Task Leaving_the_ward_unchanged_does_not_churn_the_assignment()
        {
            using var harness = AHarness();
            await harness.CouncilWards.DeclareAsync(CouncilA, WardOne);

            await harness.Councillors.AddCouncillorAsync(ACouncillor());
            var councillor = harness.Context.Councillor.AsNoTracking().Single();

            var edit = ACouncillor();
            edit.Id = councillor.Id;
            edit.ContactNumber = "0840000000";

            await harness.Councillors.UpdateCouncillorAsync(edit);

            var assignment = harness.Context.CouncillorWards.AsNoTracking().Single();

            Assert.Null(assignment.EndedOn);
            Assert.Equal(new DateTime(2021, 11, 1), assignment.StartedOn);
        }

        #endregion

        #region Visibility - requirement 19

        /// <summary>
        /// The point of the whole change: one shared councillor record, visible to every
        /// council whose declared wards they represent.
        /// </summary>
        [Fact]
        public async Task A_councillor_is_visible_to_every_council_that_declared_their_ward()
        {
            using var harness = AHarness();

            // The second council needs its own chief: TraditionalCouncil.ChiefId is a real
            // foreign key, and uniquely indexed, so it cannot reuse the first one.
            var secondChief = Guid.Parse("33333333-3333-3333-3333-33333333333b");
            harness.GivenAChief(secondChief, "Mokoena");
            harness.GivenACouncil(CouncilB, "Mokoena", secondChief);

            await harness.CouncilWards.DeclareAsync(CouncilA, WardOne);
            await harness.CouncilWards.DeclareAsync(CouncilB, WardOne);

            await harness.Councillors.AddCouncillorAsync(ACouncillor());

            // Both declarations are this tenant's, so both are in scope and the councillor
            // is listed once rather than duplicated.
            Assert.Single(await harness.Councillors.GetAllCouncillorsAsync());
            Assert.Single(harness.Context.Councillor.AsNoTracking().ToList());
        }

        /// <summary>
        /// A council that has declared no wards sees nothing. Deliberate: the alternative is
        /// showing every councillor in the country until the wards are filled in.
        /// </summary>
        [Fact]
        public async Task A_council_with_no_declared_wards_sees_no_councillors()
        {
            using var harness = AHarness();

            await harness.CouncilWards.DeclareAsync(CouncilA, WardOne);
            await harness.Councillors.AddCouncillorAsync(ACouncillor());

            Assert.Single(await harness.Councillors.GetAllCouncillorsAsync());

            var declared = (await harness.CouncilWards.GetDeclaredWardsAsync()).Single();
            await harness.CouncilWards.WithdrawAsync(declared.Id);

            Assert.Empty(await harness.Councillors.GetAllCouncillorsAsync());
        }

        [Fact]
        public async Task A_councillor_holding_an_undeclared_ward_is_not_visible()
        {
            using var harness = AHarness();

            await harness.CouncilWards.DeclareAsync(CouncilA, WardOne);
            await harness.CouncilWards.DeclareAsync(CouncilA, WardTwo);
            await harness.Councillors.AddCouncillorAsync(ACouncillor(wardId: WardTwo));

            // Withdraw ward two, leaving only ward one declared.
            var two = (await harness.CouncilWards.GetDeclaredWardsAsync()).Single(w => w.WardNumber == 2);
            await harness.CouncilWards.WithdrawAsync(two.Id);

            Assert.Empty(await harness.Councillors.GetAllCouncillorsAsync());
        }

        /// <summary>
        /// A PR councillor holds no ward, so a ward-only visibility rule would hide every one
        /// of them from everyone. They are in scope for any council with a declared ward in
        /// the same municipality.
        /// </summary>
        [Fact]
        public async Task A_pr_councillor_is_visible_through_the_municipality()
        {
            using var harness = AHarness();

            await harness.CouncilWards.DeclareAsync(CouncilA, WardOne);
            await harness.Councillors.AddCouncillorAsync(
                ACouncillor(type: eCouncillorType.PRCouncillor));

            Assert.Single(await harness.Councillors.GetAllCouncillorsAsync());
        }

        [Fact]
        public async Task A_pr_councillor_in_another_municipality_is_not_visible()
        {
            using var harness = AHarness();

            await harness.CouncilWards.DeclareAsync(CouncilA, WardOne);
            await harness.Councillors.AddCouncillorAsync(ACouncillor(
                type: eCouncillorType.PRCouncillor, municipalityId: OtherMunicipality));

            Assert.Empty(await harness.Councillors.GetAllCouncillorsAsync());
        }

        #endregion

        #region Declaring wards

        [Fact]
        public async Task Two_councils_may_declare_the_same_ward()
        {
            using var harness = AHarness();

            // The second council needs its own chief: TraditionalCouncil.ChiefId is a real
            // foreign key, and uniquely indexed, so it cannot reuse the first one.
            var secondChief = Guid.Parse("33333333-3333-3333-3333-33333333333b");
            harness.GivenAChief(secondChief, "Mokoena");
            harness.GivenACouncil(CouncilB, "Mokoena", secondChief);

            Assert.False((await harness.CouncilWards.DeclareAsync(CouncilA, WardOne)).IsError);

            var second = await harness.CouncilWards.DeclareAsync(CouncilB, WardOne);

            Assert.False(second.IsError, second.Message);
        }

        [Fact]
        public async Task The_same_council_cannot_declare_a_ward_twice()
        {
            using var harness = AHarness();

            await harness.CouncilWards.DeclareAsync(CouncilA, WardOne);

            var again = await harness.CouncilWards.DeclareAsync(CouncilA, WardOne);

            Assert.True(again.IsError);
            Assert.Contains("already declared", again.Message);
        }

        [Fact]
        public async Task Declaring_a_ward_that_does_not_exist_is_refused()
        {
            using var harness = AHarness();

            var result = await harness.CouncilWards.DeclareAsync(CouncilA, Guid.NewGuid());

            Assert.True(result.IsError);
            Assert.Contains("ward could not be found", result.Message);
        }

        [Fact]
        public async Task A_declared_ward_reports_how_many_councillors_hold_it()
        {
            using var harness = AHarness();

            await harness.CouncilWards.DeclareAsync(CouncilA, WardOne);
            await harness.Councillors.AddCouncillorAsync(ACouncillor());

            var declared = (await harness.CouncilWards.GetDeclaredWardsAsync()).Single();

            Assert.Equal(1, declared.CurrentCouncillors);
            Assert.Equal("Maluti-a-Phofung", declared.MunicipalityName);
        }

        /// <summary>
        /// And the rule this service already stated - "a council that has declared no
        /// municipal wards sees no councillors" - was not true until Phase H's second pass.
        /// </summary>
        /// <remarks>
        /// The derivation reads the declarations, and the query it reads them with filters on
        /// <c>IsActive</c> and nothing else. So it was reading every declaration in the tenant:
        /// a clerk of a council that had declared nothing saw every councillor, and a clerk of
        /// a council that had declared ward 1 saw ward 2's councillor as well. Opting the
        /// declarations into the council filter is what makes the stated rule hold, and the
        /// service itself did not change - which is why the test is written against the
        /// service rather than the declarations.
        /// </remarks>
        [Fact]
        public async Task A_confined_clerk_sees_only_the_councillors_of_their_own_declared_wards()
        {
            using var harness = AHarness();

            var secondChief = Guid.Parse("33333333-3333-3333-3333-33333333333b");
            harness.GivenAChief(secondChief, "Mokoena");
            harness.GivenACouncil(CouncilB, "Mokoena", secondChief);

            await harness.CouncilWards.DeclareAsync(CouncilA, WardOne);
            await harness.CouncilWards.DeclareAsync(CouncilB, WardTwo);

            await harness.Councillors.AddCouncillorAsync(ACouncillor());
            await harness.Councillors.AddCouncillorAsync(
                ACouncillor(fullName: "Sipho", idNumber: OtherValidId, wardId: WardTwo));

            // Unconfined, both are in scope: two councils of this tenant between them have
            // declared both wards.
            Assert.Equal(2, (await harness.Councillors.GetAllCouncillorsAsync()).Count());

            harness.ConfineTo(CouncilA);

            var seen = (await harness.Councillors.GetAllCouncillorsAsync()).ToList();

            Assert.Single(seen);
            Assert.Equal("Nomsa", seen[0].FullName);

            // The other direction, so this is scoping rather than the second councillor
            // being unreachable for some reason of its own.
            harness.ConfineTo(CouncilB);

            Assert.Equal("Sipho", (await harness.Councillors.GetAllCouncillorsAsync()).Single().FullName);
        }

        /// <summary>
        /// The companion to the rule: a council that has declared no wards now really does
        /// see no councillors, where before it saw all of them.
        /// </summary>
        [Fact]
        public async Task A_council_that_has_declared_no_wards_sees_no_councillors()
        {
            using var harness = AHarness();

            var secondChief = Guid.Parse("33333333-3333-3333-3333-33333333333b");
            harness.GivenAChief(secondChief, "Mokoena");
            harness.GivenACouncil(CouncilB, "Mokoena", secondChief);

            await harness.CouncilWards.DeclareAsync(CouncilA, WardOne);
            await harness.Councillors.AddCouncillorAsync(ACouncillor());

            harness.ConfineTo(CouncilB);

            Assert.Empty(await harness.Councillors.GetAllCouncillorsAsync());
        }

        #endregion
    }
}
