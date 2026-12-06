// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Purpose:         Recording what a council's composition must be, and reporting where it is not

#region Usings
using ForekBase.Domain.Entities.Enums;
using ForekBase.Domain.Entities.ViewModels;
using ForekBase.Tests.Infrastructure;

using System;
using System.Linq;
using System.Threading.Tasks;

using Xunit;
#endregion

namespace ForekBase.Tests.CouncilMembers
{
    /// <summary>
    /// Covers Module 03 requirement 67: identifying potential non-compliance with a council's
    /// composition requirements.
    /// </summary>
    /// <remarks>
    /// <para>
    /// The requirement stayed Missing through four phases because nothing recorded what the
    /// composition requirements were. Phase E built every figure to count against — seats held
    /// by traditional leaders, members per village with the unrepresented named, gender, the
    /// appointment route — and a figure is not a finding until something says what it ought to
    /// be. <c>CouncilCompositionRule</c> is that something.
    /// </para>
    /// <para>
    /// The tests that matter most here are the ones about the word "potential". A council whose
    /// members' genders are half unrecorded must not be told it falls short of a gender
    /// threshold, because the unrecorded half might all be women; it must be told its records
    /// do not show the threshold being met. Those are different findings calling for different
    /// actions, and several tests below exist only to hold that line.
    /// </para>
    /// </remarks>
    public class CouncilComplianceTests
    {
        private const string ThabosId = "7505065800089";
        private const string PalesasId = "8001015009087";
        private const string NtsikisId = "8502105800087";
        private const string ChiefsId = "6203015800084";

        private static readonly Guid CouncilId = Guid.Parse("33333333-3333-3333-3333-33333333f701");
        private static readonly Guid OtherCouncilId = Guid.Parse("33333333-3333-3333-3333-33333333f702");
        private static readonly Guid ChiefId = Guid.Parse("44444444-4444-4444-4444-44444444f701");
        private static readonly Guid VillageId = Guid.Parse("55555555-5555-5555-5555-55555555f701");
        private static readonly Guid SecondVillageId = Guid.Parse("55555555-5555-5555-5555-55555555f702");

        private static readonly Guid PalesaId = Guid.Parse("66666666-6666-6666-6666-66666666f701");
        private static readonly Guid NtsikiId = Guid.Parse("66666666-6666-6666-6666-66666666f702");
        private static readonly Guid ThaboId = Guid.Parse("66666666-6666-6666-6666-66666666f703");

        #region Recording the requirements

        /// <summary>
        /// A council that has never had requirements recorded gets a blank model rather than
        /// null, so the maintenance screen has something to bind to.
        /// </summary>
        [Fact]
        public async Task A_council_with_no_requirements_still_has_something_to_edit()
        {
            using var harness = AHarness();

            var rule = await harness.Compliance.GetRuleAsync(CouncilId);

            Assert.NotNull(rule);
            Assert.Equal(CouncilId, rule.TraditionalCouncilId);
            Assert.Equal("Bakoena Traditional Council", rule.TraditionalCouncilName);

            // The statutory figures are deliberately NOT pre-filled. A pre-filled form invites
            // somebody to click save and so records a determination nobody made, which is
            // afterwards indistinguishable from one they did.
            Assert.Null(rule.WomenThresholdPercent);
            Assert.Null(rule.ElectedThresholdPercent);
            Assert.Null(rule.MinimumMembers);
            Assert.Null(rule.Id);
        }

        /// <summary>A council that does not exist has no requirements to edit.</summary>
        [Fact]
        public async Task Requirements_cannot_be_read_for_a_council_that_does_not_exist()
        {
            using var harness = AHarness();

            Assert.Null(await harness.Compliance.GetRuleAsync(Guid.NewGuid()));
            Assert.Null(await harness.Compliance.GetRuleAsync(Guid.Empty));
        }

        /// <summary>Requirements are recorded against the council and read back.</summary>
        [Fact]
        public async Task Requirements_are_recorded_and_read_back()
        {
            using var harness = AHarness();

            var saved = await harness.Compliance.SaveRuleAsync(new CouncilCompositionRuleViewModel
            {
                TraditionalCouncilId = CouncilId,
                MinimumMembers = 6,
                MaximumMembers = 12,
                WomenThresholdPercent = 33,
                ElectedThresholdPercent = 40,
                RequireEveryVillageRepresented = true,
                RequireSeniorTraditionalLeaderSeat = true,
                RequireSingleOccupantPositionsFilled = true,
                DeterminedBy = "The Premier's determination of 12 March 2024",
                DeterminedOn = new DateTime(2024, 3, 12),
                Notes = "Reviewed at the council's sitting of 3 April 2024.",
            });

            Assert.False(saved.IsError, saved.Message);

            var rule = await harness.Compliance.GetRuleAsync(CouncilId);

            Assert.NotNull(rule.Id);
            Assert.Equal(6, rule.MinimumMembers);
            Assert.Equal(12, rule.MaximumMembers);
            Assert.Equal(33, rule.WomenThresholdPercent);
            Assert.Equal(40, rule.ElectedThresholdPercent);
            Assert.True(rule.RequireEveryVillageRepresented);
            Assert.True(rule.RequireSeniorTraditionalLeaderSeat);
            Assert.True(rule.RequireSingleOccupantPositionsFilled);
            Assert.Equal("The Premier's determination of 12 March 2024", rule.DeterminedBy);
            Assert.Equal(new DateTime(2024, 3, 12), rule.DeterminedOn);
        }

        /// <summary>
        /// Saving twice amends the row in place rather than adding a second one, because the
        /// question the compliance screen asks is always "what is required of this council
        /// now" and it has to get one answer.
        /// </summary>
        [Fact]
        public async Task Recording_requirements_twice_amends_rather_than_duplicates()
        {
            using var harness = AHarness();

            await GivenRequirements(harness, womenPercent: 33);
            await GivenRequirements(harness, womenPercent: 25);

            var rule = await harness.Compliance.GetRuleAsync(CouncilId);

            Assert.Equal(25, rule.WomenThresholdPercent);
            Assert.Single(harness.Context.CouncilCompositionRules.Where(r => r.IsActive));
        }

        /// <summary>
        /// A minimum above a maximum is not a stricter rule, it is a rule nothing can satisfy,
        /// and every council would be reported in breach of it for ever.
        /// </summary>
        [Fact]
        public async Task A_smallest_size_above_the_largest_is_refused()
        {
            using var harness = AHarness();

            var response = await harness.Compliance.SaveRuleAsync(new CouncilCompositionRuleViewModel
            {
                TraditionalCouncilId = CouncilId,
                MinimumMembers = 20,
                MaximumMembers = 10,
            });

            Assert.True(response.IsError);
            Assert.Contains("20", response.Message);
            Assert.Contains("10", response.Message);
            Assert.Empty(harness.Context.CouncilCompositionRules);
        }

        /// <summary>A threshold outside 0 to 100 percent is refused.</summary>
        [Theory]
        [InlineData(101)]
        [InlineData(-1)]
        public async Task A_threshold_outside_a_percentage_is_refused(int percent)
        {
            using var harness = AHarness();

            var women = await harness.Compliance.SaveRuleAsync(new CouncilCompositionRuleViewModel
            {
                TraditionalCouncilId = CouncilId,
                WomenThresholdPercent = percent,
            });

            var elected = await harness.Compliance.SaveRuleAsync(new CouncilCompositionRuleViewModel
            {
                TraditionalCouncilId = CouncilId,
                ElectedThresholdPercent = percent,
            });

            Assert.True(women.IsError);
            Assert.True(elected.IsError);
            Assert.Empty(harness.Context.CouncilCompositionRules);
        }

        /// <summary>Requirements cannot be recorded against a council that does not exist.</summary>
        [Fact]
        public async Task Requirements_cannot_be_recorded_against_an_unknown_council()
        {
            using var harness = AHarness();

            var response = await harness.Compliance.SaveRuleAsync(new CouncilCompositionRuleViewModel
            {
                TraditionalCouncilId = Guid.NewGuid(),
                WomenThresholdPercent = 33,
            });

            Assert.True(response.IsError);
            Assert.Contains("not found", response.Message);
        }

        /// <summary>
        /// Withdrawing deactivates the row rather than deleting it, so what the council was
        /// held to can still be read, and a replacement can be recorded afterwards despite the
        /// one-per-council index.
        /// </summary>
        [Fact]
        public async Task Withdrawing_requirements_keeps_the_record_and_allows_a_replacement()
        {
            using var harness = AHarness();

            await GivenRequirements(harness, womenPercent: 33);

            Assert.False((await harness.Compliance.WithdrawRuleAsync(CouncilId)).IsError);

            var afterWithdrawal = await harness.Compliance.GetRuleAsync(CouncilId);

            Assert.Null(afterWithdrawal.Id);
            Assert.Null(afterWithdrawal.WomenThresholdPercent);

            // The withdrawn row is still there - deactivated, not deleted.
            Assert.Single(harness.Context.CouncilCompositionRules.Where(r => !r.IsActive));

            await GivenRequirements(harness, womenPercent: 25);

            Assert.Equal(25, (await harness.Compliance.GetRuleAsync(CouncilId)).WomenThresholdPercent);
            Assert.Equal(2, harness.Context.CouncilCompositionRules.Count());
        }

        /// <summary>There is nothing to withdraw where nothing was recorded.</summary>
        [Fact]
        public async Task Withdrawing_requirements_that_were_never_recorded_is_refused()
        {
            using var harness = AHarness();

            var response = await harness.Compliance.WithdrawRuleAsync(CouncilId);

            Assert.True(response.IsError);
            Assert.Contains("no composition requirements", response.Message.ToLowerInvariant());
        }

        /// <summary>One council's requirements do not become another's.</summary>
        [Fact]
        public async Task Requirements_belong_to_one_council()
        {
            using var harness = AHarness();

            await GivenRequirements(harness, womenPercent: 33);

            var other = await harness.Compliance.GetRuleAsync(OtherCouncilId);

            Assert.Null(other.Id);
            Assert.Null(other.WomenThresholdPercent);
        }

        #endregion

        #region No requirements is not compliance

        /// <summary>
        /// The most important test in this file. A council with nothing recorded produces no
        /// findings, and a screen that read that as a clean bill of health would be the most
        /// misleading thing this feature could do.
        /// </summary>
        [Fact]
        public async Task A_council_with_no_requirements_is_not_reported_compliant()
        {
            using var harness = AHarness();
            harness.GivenTheCouncilPositions();

            await AMemberAsync(harness);

            var compliance = await ComplianceFor(harness);

            Assert.False(compliance.HasRequirements);
            Assert.Empty(compliance.Findings);
            Assert.Equal(0, compliance.ChecksRun);

            // No findings, and still not compliant.
            Assert.False(compliance.IsCompliant);
        }

        /// <summary>
        /// A council whose requirements are all blank has a rule row but nothing to check, and
        /// is still not reported compliant: a threshold left null means nobody recorded that
        /// requirement, not that it is zero.
        /// </summary>
        [Fact]
        public async Task Requirements_that_are_all_blank_check_nothing_and_are_not_compliance()
        {
            using var harness = AHarness();
            harness.GivenTheCouncilPositions();

            await AMemberAsync(harness);

            await harness.Compliance.SaveRuleAsync(new CouncilCompositionRuleViewModel
            {
                TraditionalCouncilId = CouncilId,
                DeterminedBy = "Recorded but not yet filled in",
            });

            var compliance = await ComplianceFor(harness);

            Assert.True(compliance.HasRequirements);
            Assert.Equal(0, compliance.ChecksRun);
            Assert.Empty(compliance.Findings);
            Assert.False(compliance.IsCompliant);

            // All six are reported as not checked, each with its reason, rather than hidden.
            Assert.Equal(6, compliance.NotChecked.Count);
            Assert.All(compliance.NotChecked, s => Assert.False(string.IsNullOrWhiteSpace(s.Reason)));
        }

        /// <summary>Nothing to judge where no composition was supplied.</summary>
        [Fact]
        public async Task Compliance_of_nothing_is_nothing()
        {
            using var harness = AHarness();

            Assert.Null(await harness.Compliance.GetComplianceAsync(null));
        }

        #endregion

        #region Council size

        /// <summary>
        /// An undersized council is a plain count of rows against a recorded number, so it is
        /// an established shortfall and never merely unconfirmed.
        /// </summary>
        [Fact]
        public async Task A_council_below_its_smallest_size_is_in_breach()
        {
            using var harness = AHarness();
            harness.GivenTheCouncilPositions();

            await AMemberAsync(harness);
            await GivenRequirements(harness, minimum: 6);

            var finding = await TheFinding(harness, eCouncilComplianceCheck.Size);

            Assert.Equal(eCouncilComplianceSeverity.Breach, finding.Severity);
            Assert.Contains("At least 6", finding.Required);
            Assert.Contains("1 serving", finding.Actual);
            Assert.Contains("5 more", finding.Detail);
        }

        /// <summary>A council within its determined size produces no size finding.</summary>
        [Fact]
        public async Task A_council_within_its_determined_size_is_compliant()
        {
            using var harness = AHarness();
            harness.GivenTheCouncilPositions();

            await AMemberAsync(harness);
            await GivenRequirements(harness, minimum: 1, maximum: 3);

            var compliance = await ComplianceFor(harness);

            Assert.Empty(compliance.Findings);
            Assert.Equal(1, compliance.ChecksRun);
            Assert.True(compliance.IsCompliant);
        }

        /// <summary>A council over its determined size is reported too.</summary>
        [Fact]
        public async Task A_council_above_its_largest_size_is_in_breach()
        {
            using var harness = AHarness();
            harness.GivenTheCouncilPositions();

            await AMemberAsync(harness, ThabosId, "Thabo");
            await AMemberAsync(
                harness, PalesasId, "Palesa", eTraditionalCouncilMemberPosition.Member);

            await GivenRequirements(harness, maximum: 1);

            var finding = await TheFinding(harness, eCouncilComplianceCheck.Size);

            Assert.Equal(eCouncilComplianceSeverity.Breach, finding.Severity);
            Assert.Contains("No more than 1", finding.Required);
            Assert.Contains("2 serving", finding.Actual);
        }

        /// <summary>
        /// A council sitting exactly on its determined limits is compliant. Both boundaries are
        /// asserted because an off-by-one in either comparison would otherwise pass every other
        /// size test in this file: a council of one against a minimum of one and a maximum of
        /// three never touches the maximum at all.
        /// </summary>
        [Fact]
        public async Task A_council_exactly_on_its_determined_limits_is_compliant()
        {
            using var harness = AHarness();
            harness.GivenTheCouncilPositions();

            await AMemberAsync(harness, ThabosId, "Thabo");
            await AMemberAsync(
                harness, PalesasId, "Palesa", eTraditionalCouncilMemberPosition.Member);

            // Exactly two serving members, against a minimum and a maximum of exactly two.
            await GivenRequirements(harness, minimum: 2, maximum: 2);

            var compliance = await ComplianceFor(harness);

            Assert.Empty(compliance.Findings);
            Assert.Equal(1, compliance.ChecksRun);
            Assert.True(compliance.IsCompliant);
        }

        /// <summary>
        /// With no size determined the check does not run, and says why rather than passing
        /// silently.
        /// </summary>
        [Fact]
        public async Task With_no_size_determined_the_size_is_not_checked()
        {
            using var harness = AHarness();
            harness.GivenTheCouncilPositions();

            await AMemberAsync(harness);
            await GivenRequirements(harness, womenPercent: 0);

            var compliance = await ComplianceFor(harness);
            var skipped = compliance.NotChecked.Single(s => s.Check == eCouncilComplianceCheck.Size);

            Assert.Contains("formula", skipped.Reason);
            Assert.DoesNotContain(compliance.Findings, f => f.Check == eCouncilComplianceCheck.Size);
        }

        #endregion

        #region Women's representation, and the word "potential"

        /// <summary>
        /// A shortfall that no missing record could close is an established breach. Two men
        /// and one woman against a one-third threshold needs one woman and has one — so this
        /// test uses three men against a 50% threshold, where two women are needed, every
        /// gender is known, and no capture could help.
        /// </summary>
        [Fact]
        public async Task A_gender_shortfall_that_no_missing_record_could_close_is_a_breach()
        {
            using var harness = AHarness();
            harness.GivenTheCouncilPositions();

            GivenAResident(harness, ThaboId, "Thabo", ThabosId, eGender.Male);
            GivenAResident(harness, PalesaId, "Palesa", PalesasId, eGender.Male);

            await AResidentMemberAsync(harness, ThaboId);
            await AResidentMemberAsync(
                harness, PalesaId, eTraditionalCouncilMemberPosition.Member);

            await GivenRequirements(harness, womenPercent: 50);

            var finding = await TheFinding(harness, eCouncilComplianceCheck.Women);

            Assert.Equal(eCouncilComplianceSeverity.Breach, finding.Severity);
            Assert.Contains("0 of 2", finding.Actual);
            Assert.DoesNotContain("not recorded", finding.Actual);

            // Every gender here is on record, so the detail must NOT hedge about unrecorded
            // members - that clause is vacuous when there are none, and it was being printed
            // anyway until the HTTP check showed it on screen.
            // Half of two members is one woman, and there are none, so one is short - and the
            // sentence has to say "woman", not "women".
            Assert.Contains("1 more woman to appoint", finding.Detail);
            Assert.DoesNotContain("even if", finding.Detail);
        }

        /// <summary>
        /// The test this whole design exists for. A council whose members' genders are
        /// unrecorded must not be told it falls short — the unrecorded ones might all be women.
        /// It is told its records do not show the threshold being met, which calls for
        /// capturing data rather than appointing anybody.
        /// </summary>
        [Fact]
        public async Task A_gender_shortfall_the_unrecorded_members_could_close_is_not_a_breach()
        {
            using var harness = AHarness();
            harness.GivenTheCouncilPositions();

            // One member on the residents' register, a man. One with own particulars, whose
            // gender is recorded nowhere.
            GivenAResident(harness, ThaboId, "Thabo", ThabosId, eGender.Male);
            await AResidentMemberAsync(harness, ThaboId);
            await AMemberAsync(harness, PalesasId, "Palesa", eTraditionalCouncilMemberPosition.Member);

            await GivenRequirements(harness, womenPercent: 50);

            var finding = await TheFinding(harness, eCouncilComplianceCheck.Women);

            // One woman is needed of two members; there are none known but one unknown, so the
            // threshold may already be met.
            Assert.Equal(eCouncilComplianceSeverity.Unestablished, finding.Severity);
            Assert.Contains("1 not recorded", finding.Actual);
            Assert.Contains("no gender on record", finding.Detail);
            Assert.Contains("before reading this as a shortfall", finding.Detail);
        }

        /// <summary>A council meeting its threshold produces no gender finding.</summary>
        [Fact]
        public async Task A_council_meeting_its_gender_threshold_is_compliant()
        {
            using var harness = AHarness();
            harness.GivenTheCouncilPositions();

            GivenAResident(harness, PalesaId, "Palesa", PalesasId, eGender.Female);
            GivenAResident(harness, ThaboId, "Thabo", ThabosId, eGender.Male);

            await AResidentMemberAsync(harness, PalesaId);
            await AResidentMemberAsync(harness, ThaboId, eTraditionalCouncilMemberPosition.Member);

            await GivenRequirements(harness, womenPercent: 50);

            var compliance = await ComplianceFor(harness);

            Assert.DoesNotContain(compliance.Findings, f => f.Check == eCouncilComplianceCheck.Women);
            Assert.True(compliance.IsCompliant);
        }

        /// <summary>
        /// A threshold is rounded up, which is the only defensible direction: a third of seven
        /// members is 2.33, and a council with two women does not have a third of its members
        /// being women. Rounding down would let a council sit one short of every threshold and
        /// be reported compliant.
        /// </summary>
        [Fact]
        public async Task A_threshold_is_rounded_up_so_a_council_cannot_sit_just_under_it()
        {
            using var harness = AHarness();
            harness.GivenTheCouncilPositions();

            // Three members, one a woman. A third of three is exactly 1, so one woman meets a
            // 33% threshold; but 34% of 3 is 1.02, which rounds up to 2, and one woman does
            // not meet that.
            GivenAResident(harness, PalesaId, "Palesa", PalesasId, eGender.Female);
            GivenAResident(harness, ThaboId, "Thabo", ThabosId, eGender.Male);
            GivenAResident(harness, NtsikiId, "Ntsiki", NtsikisId, eGender.Male);

            await AResidentMemberAsync(harness, PalesaId);
            await AResidentMemberAsync(harness, ThaboId, eTraditionalCouncilMemberPosition.Member);
            await AResidentMemberAsync(harness, NtsikiId, eTraditionalCouncilMemberPosition.Elder);

            await GivenRequirements(harness, womenPercent: 33);

            Assert.DoesNotContain(
                (await ComplianceFor(harness)).Findings,
                f => f.Check == eCouncilComplianceCheck.Women);

            await GivenRequirements(harness, womenPercent: 34);

            var finding = await TheFinding(harness, eCouncilComplianceCheck.Women);

            Assert.Equal(eCouncilComplianceSeverity.Breach, finding.Severity);
            Assert.Contains("2 women", finding.Required);
        }

        /// <summary>
        /// A council with nobody serving has no composition to measure, and is not reported in
        /// breach of a threshold taken of nothing.
        /// </summary>
        [Fact]
        public async Task A_council_with_no_members_has_no_composition_to_measure()
        {
            using var harness = AHarness();
            harness.GivenTheCouncilPositions();

            await GivenRequirements(harness, womenPercent: 33, electedPercent: 40);

            var compliance = await ComplianceFor(harness);

            Assert.Empty(compliance.Findings);
            Assert.Equal(0, compliance.ChecksRun);
            Assert.False(compliance.IsCompliant);
            Assert.Contains(
                compliance.NotChecked,
                s => s.Check == eCouncilComplianceCheck.Women && s.Reason.Contains("no serving members"));
        }

        /// <summary>
        /// The senior traditional leader's gender is held on his leadership record, so he
        /// counts towards the threshold. Without this the council would be told a gender was
        /// unrecorded for a member whose gender the system holds.
        /// </summary>
        [Fact]
        public async Task The_senior_traditional_leaders_gender_counts_towards_the_threshold()
        {
            using var harness = AHarness();
            harness.GivenTheCouncilPositions();

            // The harness records the chief as a woman.
            var leader = ALeaderMembership();
            leader.ChiefId = ChiefId;

            Assert.False(
                (await harness.CouncilMembers.CreateTraditionalCouncilMemberAsync(leader)).IsError);

            GivenAResident(harness, ThaboId, "Thabo", ThabosId, eGender.Male);
            await AResidentMemberAsync(harness, ThaboId, eTraditionalCouncilMemberPosition.Member);

            await GivenRequirements(harness, womenPercent: 50);

            var compliance = await ComplianceFor(harness);
            var composition = await harness.CouncilMembers.GetCompositionAsync(CouncilId);

            // One of two members is a woman, and no gender is unrecorded - the chief's comes
            // from his leadership record.
            Assert.DoesNotContain(compliance.Findings, f => f.Check == eCouncilComplianceCheck.Women);
            Assert.Equal(0, composition.Demographics.NotRecorded);
            Assert.Equal(1, composition.Demographics.Women);
        }

        #endregion

        #region Elected members

        /// <summary>A council short of its elected threshold is reported.</summary>
        [Fact]
        public async Task A_council_short_of_its_elected_threshold_is_reported()
        {
            using var harness = AHarness();
            harness.GivenTheCouncilPositions();

            await AMemberAsync(harness, ThabosId, "Thabo", appointmentType: eCouncilAppointmentType.Appointed);
            await AMemberAsync(
                harness,
                PalesasId,
                "Palesa",
                eTraditionalCouncilMemberPosition.Member,
                appointmentType: eCouncilAppointmentType.Appointed);

            await GivenRequirements(harness, electedPercent: 40);

            var finding = await TheFinding(harness, eCouncilComplianceCheck.Elected);

            Assert.Equal(eCouncilComplianceSeverity.Breach, finding.Severity);
            Assert.Contains("1 elected", finding.Required);
            Assert.Contains("0 of 2", finding.Actual);

            // The honest caveat runs the other way here: the route is a non-nullable column, so
            // a membership captured before it existed reads as Elected and the check
            // under-reports rather than over-reports. The detail has to say so.
            Assert.Contains("reads as elected", finding.Detail);
        }

        /// <summary>A council meeting its elected threshold produces no finding.</summary>
        [Fact]
        public async Task A_council_meeting_its_elected_threshold_is_compliant()
        {
            using var harness = AHarness();
            harness.GivenTheCouncilPositions();

            await AMemberAsync(harness, ThabosId, "Thabo", appointmentType: eCouncilAppointmentType.Elected);
            await AMemberAsync(
                harness,
                PalesasId,
                "Palesa",
                eTraditionalCouncilMemberPosition.Member,
                appointmentType: eCouncilAppointmentType.Appointed);

            await GivenRequirements(harness, electedPercent: 40);

            var compliance = await ComplianceFor(harness);

            Assert.Empty(compliance.Findings);
            Assert.True(compliance.IsCompliant);
        }

        #endregion

        #region Village representation

        /// <summary>
        /// Every serving member has a village, so the villages with nobody genuinely have
        /// nobody and the shortfall is established.
        /// </summary>
        [Fact]
        public async Task Villages_with_nobody_answering_for_them_are_reported()
        {
            using var harness = AHarness();
            harness.GivenTheCouncilPositions();

            await AMemberAsync(harness, villageId: VillageId);
            await GivenRequirements(harness, requireVillages: true);

            var finding = await TheFinding(harness, eCouncilComplianceCheck.VillageRepresentation);

            Assert.Equal(eCouncilComplianceSeverity.Breach, finding.Severity);
            Assert.Contains("1 of 2", finding.Actual);
            Assert.Contains("Mabolela", finding.Actual);
            Assert.Contains("genuinely", finding.Detail);
        }

        /// <summary>
        /// A member with no village recorded might already answer for one of the villages
        /// reported as empty, so the shortfall is not established. Phase D kept the
        /// membership's village distinct from the member's residence precisely so that a gap
        /// here is a gap and not a claim.
        /// </summary>
        [Fact]
        public async Task A_member_with_no_village_makes_the_representation_gap_unconfirmed()
        {
            using var harness = AHarness();
            harness.GivenTheCouncilPositions();

            await AMemberAsync(harness, villageId: VillageId);
            await AMemberAsync(
                harness, PalesasId, "Palesa", eTraditionalCouncilMemberPosition.Member);

            await GivenRequirements(harness, requireVillages: true);

            var finding = await TheFinding(harness, eCouncilComplianceCheck.VillageRepresentation);

            Assert.Equal(eCouncilComplianceSeverity.Unestablished, finding.Severity);
            Assert.Contains("no village on record", finding.Detail);
        }

        /// <summary>Every village represented means no finding.</summary>
        [Fact]
        public async Task A_council_with_every_village_represented_is_compliant()
        {
            using var harness = AHarness();
            harness.GivenTheCouncilPositions();

            await AMemberAsync(harness, villageId: VillageId);
            await AMemberAsync(
                harness,
                PalesasId,
                "Palesa",
                eTraditionalCouncilMemberPosition.Member,
                villageId: SecondVillageId);

            await GivenRequirements(harness, requireVillages: true);

            var compliance = await ComplianceFor(harness);

            Assert.Empty(compliance.Findings);
            Assert.True(compliance.IsCompliant);
        }

        /// <summary>
        /// A council that has not recorded the requirement is not held to it, and the skipped
        /// check says so.
        /// </summary>
        [Fact]
        public async Task A_council_that_has_not_required_village_representation_is_not_held_to_it()
        {
            using var harness = AHarness();
            harness.GivenTheCouncilPositions();

            await AMemberAsync(harness, villageId: VillageId);
            await GivenRequirements(harness, requireVillages: false, minimum: 1);

            var compliance = await ComplianceFor(harness);

            Assert.DoesNotContain(
                compliance.Findings, f => f.Check == eCouncilComplianceCheck.VillageRepresentation);

            Assert.Contains(
                compliance.NotChecked, s => s.Check == eCouncilComplianceCheck.VillageRepresentation);
        }

        #endregion

        #region The senior traditional leader's seat

        /// <summary>
        /// The leader sits ex officio, so his absence from the register is far more often a
        /// membership nobody captured than a seat he does not hold — which is why this is never
        /// reported as an established breach.
        /// </summary>
        [Fact]
        public async Task An_absent_senior_traditional_leader_is_reported_as_unconfirmed()
        {
            using var harness = AHarness();
            harness.GivenTheCouncilPositions();

            await AMemberAsync(harness);
            await GivenRequirements(harness, requireLeaderSeat: true);

            var finding = await TheFinding(
                harness, eCouncilComplianceCheck.SeniorTraditionalLeaderSeat);

            Assert.Equal(eCouncilComplianceSeverity.Unestablished, finding.Severity);
            Assert.Contains("ex officio", finding.Detail);
        }

        /// <summary>The leader holding a seat means no finding.</summary>
        [Fact]
        public async Task A_seated_senior_traditional_leader_is_compliant()
        {
            using var harness = AHarness();
            harness.GivenTheCouncilPositions();

            var leader = ALeaderMembership();
            leader.ChiefId = ChiefId;

            Assert.False(
                (await harness.CouncilMembers.CreateTraditionalCouncilMemberAsync(leader)).IsError);

            await GivenRequirements(harness, requireLeaderSeat: true);

            var compliance = await ComplianceFor(harness);

            Assert.Empty(compliance.Findings);
            Assert.True(compliance.IsCompliant);
        }

        /// <summary>
        /// A seated headman is not the senior traditional leader. The composition's
        /// <c>TraditionalLeaders</c> count includes headmen, so a check written against it
        /// would pass here — which is why the check asks after the council's own chief.
        /// </summary>
        [Fact]
        public async Task A_seated_headman_does_not_satisfy_the_leaders_seat()
        {
            using var harness = AHarness();
            harness.GivenTheCouncilPositions();

            var headsmanId = harness.GivenAHeadman(
                Guid.Parse("77777777-7777-7777-7777-77777777f701"), "Lesedi", ChiefId);

            var membership = ALeaderMembership();
            membership.HeadsmanId = headsmanId;

            Assert.False(
                (await harness.CouncilMembers.CreateTraditionalCouncilMemberAsync(membership)).IsError);

            await GivenRequirements(harness, requireLeaderSeat: true);

            var compliance = await ComplianceFor(harness);
            var composition = await harness.CouncilMembers.GetCompositionAsync(CouncilId);

            // A traditional leader is seated...
            Assert.Equal(1, composition.TraditionalLeaders);

            // ...but not the senior traditional leader, so the finding stands.
            Assert.False(composition.SeniorTraditionalLeaderSeated);
            Assert.Contains(
                compliance.Findings,
                f => f.Check == eCouncilComplianceCheck.SeniorTraditionalLeaderSeat);
        }

        #endregion

        #region Office bearers

        /// <summary>A vacant single-occupant position is an established shortfall.</summary>
        [Fact]
        public async Task Vacant_office_bearer_positions_are_reported()
        {
            using var harness = AHarness();
            harness.GivenTheCouncilPositions();

            await AMemberAsync(harness, position: eTraditionalCouncilMemberPosition.Chairperson);
            await GivenRequirements(harness, requireOfficeBearers: true);

            var finding = await TheFinding(
                harness, eCouncilComplianceCheck.SingleOccupantPositions);

            Assert.Equal(eCouncilComplianceSeverity.Breach, finding.Severity);

            // The chairpersonship is filled, so the four other single-occupant positions are
            // not. Asserted over the vacancy list itself rather than over the sentence: a
            // substring check for "Chairperson" matches "Deputy Chairperson" too, and would
            // have passed whichever position was named.
            var composition = await harness.CouncilMembers.GetCompositionAsync(CouncilId);
            var vacant = composition.Vacancies.Select(v => v.Position).ToList();

            Assert.Equal(4, vacant.Count);
            Assert.DoesNotContain(eTraditionalCouncilMemberPosition.Chairperson, vacant);
            Assert.Contains(eTraditionalCouncilMemberPosition.Secretary, vacant);
            Assert.Contains(eTraditionalCouncilMemberPosition.DeputyChairperson, vacant);
            Assert.Contains("4 positions stand vacant", finding.Actual);
        }

        #endregion

        #region Findings together

        /// <summary>
        /// Established shortfalls come before the ones the records merely cannot confirm,
        /// because they are the ones somebody has to act on.
        /// </summary>
        [Fact]
        public async Task Established_shortfalls_are_listed_before_unconfirmed_ones()
        {
            using var harness = AHarness();
            harness.GivenTheCouncilPositions();

            // A size breach (established) and an absent senior traditional leader (never
            // established), together.
            await AMemberAsync(harness);
            await GivenRequirements(harness, minimum: 6, requireLeaderSeat: true);

            var compliance = await ComplianceFor(harness);

            Assert.Equal(2, compliance.Findings.Count);
            Assert.Equal(eCouncilComplianceSeverity.Breach, compliance.Findings[0].Severity);
            Assert.Equal(eCouncilComplianceSeverity.Unestablished, compliance.Findings[1].Severity);
            Assert.Equal(1, compliance.Breaches);
            Assert.Equal(1, compliance.Unestablished);
            Assert.False(compliance.IsCompliant);
        }

        /// <summary>
        /// Every check that ran and passed counts, so a council told it is compliant knows how
        /// much was actually measured.
        /// </summary>
        [Fact]
        public async Task A_compliant_council_reports_how_much_was_checked()
        {
            using var harness = AHarness();
            harness.GivenTheCouncilPositions();

            GivenAResident(harness, PalesaId, "Palesa", PalesasId, eGender.Female);
            await AResidentMemberAsync(harness, PalesaId);

            await GivenRequirements(
                harness, minimum: 1, maximum: 5, womenPercent: 50, requireVillages: false);

            var compliance = await ComplianceFor(harness);

            Assert.True(compliance.IsCompliant);
            Assert.Equal(2, compliance.ChecksRun);
            Assert.Equal(4, compliance.NotChecked.Count);
            Assert.Equal(1, compliance.ServingMembers);
        }

        /// <summary>
        /// A member whose membership has ended is not counted. A council could otherwise meet
        /// a size requirement on people who have left.
        /// </summary>
        [Fact]
        public async Task A_departed_member_does_not_count_towards_the_requirements()
        {
            using var harness = AHarness();
            harness.GivenTheCouncilPositions();

            var thabo = await AMemberAsync(harness);
            await AMemberAsync(
                harness, PalesasId, "Palesa", eTraditionalCouncilMemberPosition.Member);

            await GivenRequirements(harness, minimum: 2);

            Assert.True((await ComplianceFor(harness)).IsCompliant);

            var departed = await harness.CouncilMembers.SetMembershipStatusAsync(
                thabo,
                eAppointmentStatus.Resigned,
                "Left the area",
                new DateTime(2026, 1, 1));

            Assert.False(departed.IsError, departed.Message);

            var finding = await TheFinding(harness, eCouncilComplianceCheck.Size);

            Assert.Equal(eCouncilComplianceSeverity.Breach, finding.Severity);
            Assert.Contains("1 serving", finding.Actual);
        }

        #endregion

        #region Helpers

        private static ServiceHarness AHarness(string signedInUser = "clerk@council.test")
        {
            var harness = new ServiceHarness(signedInUser);

            harness.GivenAMunicipality();
            harness.GivenAChief(ChiefId, "Morena");
            harness.GivenACouncil(CouncilId, "Bakoena Traditional Council", ChiefId);
            harness.GivenACouncil(OtherCouncilId, "Batlokoa Traditional Council");

            harness.GivenAVillage(VillageId, "Tholang", CouncilId);
            harness.GivenAVillage(SecondVillageId, "Mabolela", CouncilId);

            // The chief needs an identification number and a gender, so that a membership he
            // holds can be found and counted.
            var chief = harness.Context.Chief.First(c => c.Id == ChiefId);
            chief.IDNumber = ChiefsId;
            chief.Gender = eGender.Female;
            harness.Context.SaveChanges();
            harness.Context.ChangeTracker.Clear();

            return harness;
        }

        /// <summary>Records requirements for the council, replacing whatever was there.</summary>
        private static async Task GivenRequirements(
            ServiceHarness harness,
            int? minimum = null,
            int? maximum = null,
            int? womenPercent = null,
            int? electedPercent = null,
            bool requireVillages = false,
            bool requireLeaderSeat = false,
            bool requireOfficeBearers = false)
        {
            var response = await harness.Compliance.SaveRuleAsync(new CouncilCompositionRuleViewModel
            {
                TraditionalCouncilId = CouncilId,
                MinimumMembers = minimum,
                MaximumMembers = maximum,
                WomenThresholdPercent = womenPercent,
                ElectedThresholdPercent = electedPercent,
                RequireEveryVillageRepresented = requireVillages,
                RequireSeniorTraditionalLeaderSeat = requireLeaderSeat,
                RequireSingleOccupantPositionsFilled = requireOfficeBearers,
                DeterminedBy = "The council's own resolution",
            });

            Assert.False(response.IsError, response.Message);
        }

        /// <summary>Judges the council's composition against its recorded requirements.</summary>
        private static async Task<CouncilComplianceViewModel> ComplianceFor(ServiceHarness harness)
        {
            var composition = await harness.CouncilMembers.GetCompositionAsync(CouncilId);

            return await harness.Compliance.GetComplianceAsync(composition);
        }

        /// <summary>
        /// Returns the one finding for a check, asserting that exactly one was produced.
        /// </summary>
        private static async Task<CouncilComplianceFindingViewModel> TheFinding(
            ServiceHarness harness, eCouncilComplianceCheck check)
        {
            var compliance = await ComplianceFor(harness);

            return Assert.Single(compliance.Findings.Where(f => f.Check == check));
        }

        private static TraditionalCouncilMemberViewModel AMembership(
            eTraditionalCouncilMemberPosition position)
            => new()
            {
                TraditionalCouncilId = CouncilId,
                Position = position,
                Title = eTitle.Mr,
                FullName = "Thabo",
                LastName = "Letsie",
                IDNumber = ThabosId,
                AppointmentDate = new DateTime(2024, 1, 15),
                TermStart = new DateTime(2024, 2, 1),
                TermEnd = new DateTime(2029, 1, 31),
            };

        private static TraditionalCouncilMemberViewModel ALeaderMembership(
            eTraditionalCouncilMemberPosition position = eTraditionalCouncilMemberPosition.Chairperson)
            => new()
            {
                TraditionalCouncilId = CouncilId,
                Position = position,
                AppointmentDate = new DateTime(2024, 1, 15),
                TermStart = new DateTime(2024, 2, 1),
                TermEnd = new DateTime(2029, 1, 31),
            };

        private static async Task<Guid> AMemberAsync(
            ServiceHarness harness,
            string idNumber = ThabosId,
            string firstName = "Thabo",
            eTraditionalCouncilMemberPosition position = eTraditionalCouncilMemberPosition.Chairperson,
            Guid? villageId = null,
            eCouncilAppointmentType appointmentType = eCouncilAppointmentType.Appointed)
        {
            var model = AMembership(position);
            model.IDNumber = idNumber;
            model.FullName = firstName;
            model.VillageId = villageId;
            model.AppointmentType = appointmentType;

            var response = await harness.CouncilMembers.CreateTraditionalCouncilMemberAsync(model);

            Assert.False(response.IsError, response.Message);

            return model.Id;
        }

        private static async Task<Guid> AResidentMemberAsync(
            ServiceHarness harness,
            Guid communityMemberId,
            eTraditionalCouncilMemberPosition position = eTraditionalCouncilMemberPosition.Chairperson)
        {
            var model = ALeaderMembership(position);
            model.CommunityMemberId = communityMemberId;

            var response = await harness.CouncilMembers.CreateTraditionalCouncilMemberAsync(model);

            Assert.False(response.IsError, response.Message);

            return model.Id;
        }

        private static void GivenAResident(
            ServiceHarness harness,
            Guid id,
            string firstName,
            string idNumber,
            eGender gender)
            => harness.GivenACommunityMember(id, firstName, "Letsie", idNumber, VillageId, gender);

        #endregion
    }
}
