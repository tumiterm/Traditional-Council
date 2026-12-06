// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Purpose:         Defines the Council Composition Compliance Service

#region Usings
using ForekBase.Application.Common.Interfaces;
using ForekBase.Domain.Entities;
using ForekBase.Domain.Entities.Common;
using ForekBase.Domain.Entities.Enums;
using ForekBase.Domain.Entities.ViewModels;
using ForekBase.Application.Common.Utility;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
#endregion

namespace ForekBase.Application.Service.CouncilMembers
{
    /// <summary>
    /// Records what a council's composition is required to look like, and reports where the
    /// council's composition does not show those requirements being met.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Requirement 67, which stayed Missing through four phases for a reason worth keeping in
    /// view: nothing in the system recorded what the composition requirements were, so there
    /// was nothing to compare against. Phase E built every figure — seats held by traditional
    /// leaders, members per village with the unrepresented named, gender, the appointment
    /// route — and a figure is not a finding until something says what the figure ought to be.
    /// <see cref="CouncilCompositionRule"/> is that something, and it is per council because
    /// the statute itself is: the gender threshold may expressly be lowered for a particular
    /// council, and the number of members comes from a formula against the size of the
    /// community.
    /// </para>
    /// <para>
    /// <strong>The word in the requirement is "potential".</strong> That is the whole design.
    /// A council whose members' genders are half unrecorded cannot be told it falls short of a
    /// gender threshold — the unrecorded half might all be women. So a shortfall is reported as
    /// <see cref="eCouncilComplianceSeverity.Breach"/> only when it holds even after every
    /// unrecorded member is counted in the council's favour; anything the records merely fail
    /// to establish is <see cref="eCouncilComplianceSeverity.Unestablished"/>, and the two call
    /// for different actions — appoint somebody, or go and capture the data.
    /// </para>
    /// <para>
    /// This service does not count the council. It takes the composition the membership service
    /// produced and judges it, so there is exactly one place that knows how to count a council
    /// and the two cannot drift apart.
    /// </para>
    /// </remarks>
    public class CouncilComplianceService : ICouncilComplianceService
    {
        #region Fields

        /// <summary>Audit actor used when no user is attached to the request.</summary>
        private const string SystemActor = "System";

        private readonly IUnitOfWork _context;
        private readonly ILogger<CouncilComplianceService> _logger;
        private readonly ICurrentUserContext _currentUser;
        private readonly ICouncilContext _councilContext;

        #endregion

        /// <summary>
        /// Initializes a new instance of the <see cref="CouncilComplianceService"/> class.
        /// </summary>
        /// <param name="context">The unit of work for data access and persistence.</param>
        /// <param name="logger">The logger instance.</param>
        /// <param name="currentUser">Supplies the acting user for the audit columns.</param>
        /// <param name="councilContext">
        /// The council a confined user is held to. Optional: when it is absent the service
        /// behaves as it did before Phase H, which keeps every existing caller working.
        /// </param>
        public CouncilComplianceService(
            IUnitOfWork context,
            ILogger<CouncilComplianceService> logger,
            ICurrentUserContext currentUser,
            ICouncilContext councilContext = null)
        {
            _context = context ?? throw new ArgumentNullException(nameof(context));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
            _currentUser = currentUser ?? throw new ArgumentNullException(nameof(currentUser));
            _councilContext = councilContext;
        }

        #region The requirements

        /// <inheritdoc />
        public async Task<CouncilCompositionRuleViewModel> GetRuleAsync(
            Guid traditionalCouncilId, CancellationToken cancellationToken = default)
        {
            if (traditionalCouncilId == Guid.Empty)
            {
                return null;
            }

            var council = await _context.TraditionalCouncil.GetEntityAsync<Domain.Entities.TraditionalCouncil>(
                c => c.Id == traditionalCouncilId, cancellationToken: cancellationToken);

            if (council == null)
            {
                return null;
            }

            var rule = await FindRuleAsync(traditionalCouncilId, cancellationToken);

            // A blank model rather than null, so the maintenance screen has something to bind
            // to for a council whose requirements have never been recorded. It carries no
            // thresholds: the statutory figures are offered by the screen as a starting point
            // somebody has to accept, not pre-filled here as though they had been determined.
            if (rule == null)
            {
                return new CouncilCompositionRuleViewModel
                {
                    TraditionalCouncilId = traditionalCouncilId,
                    TraditionalCouncilName = council.Name,
                };
            }

            return new CouncilCompositionRuleViewModel
            {
                Id = rule.Id,
                TraditionalCouncilId = rule.TraditionalCouncilId,
                TraditionalCouncilName = council.Name,
                MinimumMembers = rule.MinimumMembers,
                MaximumMembers = rule.MaximumMembers,
                WomenThresholdPercent = rule.WomenThresholdPercent,
                ElectedThresholdPercent = rule.ElectedThresholdPercent,
                RequireEveryVillageRepresented = rule.RequireEveryVillageRepresented,
                RequireSeniorTraditionalLeaderSeat = rule.RequireSeniorTraditionalLeaderSeat,
                RequireSingleOccupantPositionsFilled = rule.RequireSingleOccupantPositionsFilled,
                DeterminedBy = rule.DeterminedBy,
                DeterminedOn = rule.DeterminedOn,
                Notes = rule.Notes,
            };
        }

        /// <inheritdoc />
        public async Task<ValidationResponse> SaveRuleAsync(
            CouncilCompositionRuleViewModel model, CancellationToken cancellationToken = default)
        {
            if (model == null)
            {
                return new ValidationResponse("No composition requirements were supplied.");
            }

            if (model.TraditionalCouncilId == Guid.Empty)
            {
                return new ValidationResponse("The traditional council was not supplied.");
            }

            // Phase H. Checked before the lookup below, which is council-filtered and would
            // otherwise report another council as "not found" - true from where the user
            // stands, but it reads like a missing record rather than a refusal, and someone
            // would reasonably go looking for the record.
            var outsideScope = CouncilScope.Refuse(
                _councilContext, model.TraditionalCouncilId, "composition requirements");

            if (outsideScope != null)
            {
                return outsideScope;
            }

            var council = await _context.TraditionalCouncil.GetEntityAsync<Domain.Entities.TraditionalCouncil>(
                c => c.Id == model.TraditionalCouncilId, cancellationToken: cancellationToken);

            if (council == null)
            {
                return new ValidationResponse("The traditional council was not found.");
            }

            var invalid = Validate(model);

            if (invalid != null)
            {
                return invalid;
            }

            try
            {
                var actor = GetActor();
                var existing = await FindRuleAsync(model.TraditionalCouncilId, cancellationToken, forUpdate: true);

                if (existing == null)
                {
                    await _context.CouncilCompositionRule.CreateEntityAsync(
                        new CouncilCompositionRule
                        {
                            Id = Guid.NewGuid(),
                            TraditionalCouncilId = model.TraditionalCouncilId,
                            MinimumMembers = model.MinimumMembers,
                            MaximumMembers = model.MaximumMembers,
                            WomenThresholdPercent = model.WomenThresholdPercent,
                            ElectedThresholdPercent = model.ElectedThresholdPercent,
                            RequireEveryVillageRepresented = model.RequireEveryVillageRepresented,
                            RequireSeniorTraditionalLeaderSeat = model.RequireSeniorTraditionalLeaderSeat,
                            RequireSingleOccupantPositionsFilled =
                                model.RequireSingleOccupantPositionsFilled,
                            DeterminedBy = Trimmed(model.DeterminedBy),
                            DeterminedOn = model.DeterminedOn,
                            Notes = Trimmed(model.Notes),
                            IsActive = true,
                            CreatedBy = actor,
                            ModifiedBy = actor,
                        },
                        cancellationToken: cancellationToken);

                    await _context.SaveChangesAsync(cancellationToken);

                    _logger.LogInformation(
                        "Composition requirements recorded for council {Council} by {Actor}.",
                        model.TraditionalCouncilId,
                        actor);

                    return new ValidationResponse();
                }

                // Amended in place rather than superseded by a second row. The question the
                // compliance screen asks is always "what is required of this council now", and
                // the filtered unique index guarantees it gets one answer.
                existing.MinimumMembers = model.MinimumMembers;
                existing.MaximumMembers = model.MaximumMembers;
                existing.WomenThresholdPercent = model.WomenThresholdPercent;
                existing.ElectedThresholdPercent = model.ElectedThresholdPercent;
                existing.RequireEveryVillageRepresented = model.RequireEveryVillageRepresented;
                existing.RequireSeniorTraditionalLeaderSeat = model.RequireSeniorTraditionalLeaderSeat;
                existing.RequireSingleOccupantPositionsFilled =
                    model.RequireSingleOccupantPositionsFilled;
                existing.DeterminedBy = Trimmed(model.DeterminedBy);
                existing.DeterminedOn = model.DeterminedOn;
                existing.Notes = Trimmed(model.Notes);
                existing.ModifiedBy = actor;
                existing.ModifiedOn = DateTime.UtcNow;

                await _context.CouncilCompositionRule.UpdateEntityAsync(
                    existing, cancellationToken: cancellationToken);

                await _context.SaveChangesAsync(cancellationToken);

                _logger.LogInformation(
                    "Composition requirements amended for council {Council} by {Actor}.",
                    model.TraditionalCouncilId,
                    actor);

                return new ValidationResponse();
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Failed to record composition requirements for council {Council}.",
                    model.TraditionalCouncilId);

                return new ValidationResponse(
                    "An unexpected error occurred while recording the composition requirements.");
            }
        }

        /// <inheritdoc />
        public async Task<ValidationResponse> WithdrawRuleAsync(
            Guid traditionalCouncilId, CancellationToken cancellationToken = default)
        {
            if (traditionalCouncilId == Guid.Empty)
            {
                return new ValidationResponse("The traditional council was not supplied.");
            }

            try
            {
                var rule = await FindRuleAsync(traditionalCouncilId, cancellationToken, forUpdate: true);

                if (rule == null)
                {
                    return new ValidationResponse(
                        "There are no composition requirements recorded for this council to withdraw.");
                }

                var actor = GetActor();

                rule.IsActive = false;
                rule.ModifiedBy = actor;
                rule.ModifiedOn = DateTime.UtcNow;

                await _context.CouncilCompositionRule.UpdateEntityAsync(
                    rule, cancellationToken: cancellationToken);

                await _context.SaveChangesAsync(cancellationToken);

                _logger.LogInformation(
                    "Composition requirements withdrawn for council {Council} by {Actor}.",
                    traditionalCouncilId,
                    actor);

                return new ValidationResponse();
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Failed to withdraw composition requirements for council {Council}.",
                    traditionalCouncilId);

                return new ValidationResponse(
                    "An unexpected error occurred while withdrawing the composition requirements.");
            }
        }

        #endregion

        #region The findings

        /// <inheritdoc />
        public async Task<CouncilComplianceViewModel> GetComplianceAsync(
            CouncilCompositionViewModel composition, CancellationToken cancellationToken = default)
        {
            if (composition == null)
            {
                return null;
            }

            var result = new CouncilComplianceViewModel
            {
                TraditionalCouncilId = composition.TraditionalCouncilId,
                TraditionalCouncilName = composition.TraditionalCouncilName,
                ServingMembers = composition.ActiveMembers,
            };

            var rule = await FindRuleAsync(composition.TraditionalCouncilId, cancellationToken);

            if (rule == null)
            {
                // Deliberately not a finding and deliberately not compliance. The screen reads
                // this as "no requirements recorded", which is a different instruction to the
                // reader than either a clean bill of health or a breach.
                return result;
            }

            result.HasRequirements = true;
            result.DeterminedBy = rule.DeterminedBy;
            result.DeterminedOn = rule.DeterminedOn;

            var findings = new List<CouncilComplianceFindingViewModel>();
            var skipped = new List<CouncilComplianceSkippedViewModel>();
            var run = 0;

            CheckSize(rule, composition, findings, skipped, ref run);
            CheckWomen(rule, composition, findings, skipped, ref run);
            CheckElected(rule, composition, findings, skipped, ref run);
            CheckVillages(rule, composition, findings, skipped, ref run);
            CheckLeaderSeat(rule, composition, findings, skipped, ref run);
            CheckOfficeBearers(rule, composition, findings, skipped, ref run);

            result.ChecksRun = run;

            // Established shortfalls first: they are the ones somebody has to act on, and a
            // screen that buries them under things the records merely cannot confirm reads as
            // noise.
            result.Findings = findings
                .OrderBy(f => f.Severity)
                .ThenBy(f => f.Check)
                .ToList();

            result.NotChecked = skipped.OrderBy(s => s.Check).ToList();

            return result;
        }

        /// <summary>
        /// Checks the number of serving members against the determined size of the council.
        /// </summary>
        private static void CheckSize(
            CouncilCompositionRule rule,
            CouncilCompositionViewModel composition,
            List<CouncilComplianceFindingViewModel> findings,
            List<CouncilComplianceSkippedViewModel> skipped,
            ref int run)
        {
            if (rule.MinimumMembers == null && rule.MaximumMembers == null)
            {
                skipped.Add(Skip(
                    eCouncilComplianceCheck.Size,
                    "No council size has been determined. The number of members a council is to "
                    + "have comes from a formula published against the size of the community, so "
                    + "it has to be recorded rather than worked out here."));
                return;
            }

            run++;
            var serving = composition.ActiveMembers;

            if (rule.MinimumMembers != null && serving < rule.MinimumMembers)
            {
                findings.Add(new CouncilComplianceFindingViewModel
                {
                    Check = eCouncilComplianceCheck.Size,
                    CheckName = eCouncilComplianceCheck.Size.GetDisplayName(),

                    // An undersized council is a plain count of rows against a recorded number.
                    // Nothing unrecorded can change it, so it is never merely unestablished.
                    Severity = eCouncilComplianceSeverity.Breach,
                    Required = $"At least {rule.MinimumMembers} members.",
                    Actual = $"{serving} serving.",
                    Detail = $"{rule.MinimumMembers - serving} more "
                        + $"{(rule.MinimumMembers - serving == 1 ? "member" : "members")} to appoint.",
                });

                return;
            }

            if (rule.MaximumMembers != null && serving > rule.MaximumMembers)
            {
                findings.Add(new CouncilComplianceFindingViewModel
                {
                    Check = eCouncilComplianceCheck.Size,
                    CheckName = eCouncilComplianceCheck.Size.GetDisplayName(),
                    Severity = eCouncilComplianceSeverity.Breach,
                    Required = $"No more than {rule.MaximumMembers} members.",
                    Actual = $"{serving} serving.",
                    Detail = $"{serving - rule.MaximumMembers} over the determined size. A "
                        + "membership that has ended but is still recorded as serving will show "
                        + "up here, so check the register before treating this as an "
                        + "over-appointment.",
                });
            }
        }

        /// <summary>
        /// Checks the share of serving members who are women against the council's threshold.
        /// </summary>
        private static void CheckWomen(
            CouncilCompositionRule rule,
            CouncilCompositionViewModel composition,
            List<CouncilComplianceFindingViewModel> findings,
            List<CouncilComplianceSkippedViewModel> skipped,
            ref int run)
        {
            if (rule.WomenThresholdPercent == null)
            {
                skipped.Add(Skip(
                    eCouncilComplianceCheck.Women,
                    "No threshold for women's representation has been recorded for this council. "
                    + "A third is the figure the statute states, but the same provision allows a "
                    + "lower threshold to be determined where too few women are available, so it "
                    + "is not assumed."));
                return;
            }

            var serving = composition.ActiveMembers;

            if (serving == 0)
            {
                skipped.Add(Skip(
                    eCouncilComplianceCheck.Women,
                    "The council has no serving members, so there is no composition to measure."));
                return;
            }

            run++;

            var threshold = rule.WomenThresholdPercent.Value;
            var required = RequiredCount(threshold, serving);
            var women = composition.Demographics.Women;

            // Demographics.NotRecorded is the count of serving members with no gender on
            // record anywhere - neither a resident's record nor a chief's.
            var unknown = composition.Demographics.NotRecorded;

            if (women >= required)
            {
                return;
            }

            // The distinction requirement 67's "potential" asks for. If every member whose
            // gender nobody has captured turned out to be a woman and the threshold would then
            // be met, the council is not in breach - its records are incomplete, and the action
            // is to capture them rather than to appoint anybody.
            var couldStillBeMet = women + unknown >= required;

            findings.Add(new CouncilComplianceFindingViewModel
            {
                Check = eCouncilComplianceCheck.Women,
                CheckName = eCouncilComplianceCheck.Women.GetDisplayName(),
                Severity = couldStillBeMet
                    ? eCouncilComplianceSeverity.Unestablished
                    : eCouncilComplianceSeverity.Breach,
                Required = $"At least {threshold}% of {serving} serving "
                    + $"{(serving == 1 ? "member" : "members")} — {required} "
                    + $"{(required == 1 ? "woman" : "women")}.",
                Actual = Describe(women, serving, unknown, "women"),
                // Three sentences for three situations, because one sentence covering all of
                // them read as nonsense in the commonest case: "would be needed even if every
                // member whose gender is unrecorded were a woman" is a vacuous clause when
                // nobody's gender is unrecorded, which is exactly the state a council that has
                // captured its records properly is in.
                Detail = couldStillBeMet
                    ? $"{unknown} serving {(unknown == 1 ? "member has" : "members have")} no "
                      + "gender on record, so the threshold may already be met. Capture those "
                      + "records before reading this as a shortfall."
                    : unknown > 0
                        ? $"{required - women} more "
                          + $"{(required - women == 1 ? "woman" : "women")} would be needed even "
                          + "if every member whose gender is unrecorded were a woman."
                        : $"{required - women} more "
                          + $"{(required - women == 1 ? "woman" : "women")} to appoint.",
            });
        }

        /// <summary>
        /// Checks the share of serving members holding their seat by election.
        /// </summary>
        private static void CheckElected(
            CouncilCompositionRule rule,
            CouncilCompositionViewModel composition,
            List<CouncilComplianceFindingViewModel> findings,
            List<CouncilComplianceSkippedViewModel> skipped,
            ref int run)
        {
            if (rule.ElectedThresholdPercent == null)
            {
                skipped.Add(Skip(
                    eCouncilComplianceCheck.Elected,
                    "No threshold for elected members has been recorded for this council."));
                return;
            }

            var serving = composition.ActiveMembers;

            if (serving == 0)
            {
                skipped.Add(Skip(
                    eCouncilComplianceCheck.Elected,
                    "The council has no serving members, so there is no composition to measure."));
                return;
            }

            run++;

            var threshold = rule.ElectedThresholdPercent.Value;
            var required = RequiredCount(threshold, serving);

            var elected = composition.ByAppointmentType
                .Where(t => t.AppointmentType == eCouncilAppointmentType.Elected)
                .Sum(t => t.Count);

            if (elected >= required)
            {
                return;
            }

            findings.Add(new CouncilComplianceFindingViewModel
            {
                Check = eCouncilComplianceCheck.Elected,
                CheckName = eCouncilComplianceCheck.Elected.GetDisplayName(),

                // Always a breach rather than merely unestablished, because the appointment
                // route is a non-nullable column: every membership has one. The honest caveat
                // runs the other way and is in the detail - a membership captured before the
                // route existed reads as Elected, which is the enum's zero, so this check
                // under-reports rather than over-reports.
                Severity = eCouncilComplianceSeverity.Breach,
                Required = $"At least {threshold}% of {serving} serving "
                    + $"{(serving == 1 ? "member" : "members")} — {required} elected.",
                Actual = $"{elected} of {serving} serving "
                    + $"{(serving == 1 ? "member holds" : "members hold")} a seat by election "
                    + $"({Percent(elected, serving)}%).",
                Detail = $"{required - elected} more elected "
                    + $"{(required - elected == 1 ? "member" : "members")} would be needed. Note "
                    + "that a membership recorded before the appointment route was captured "
                    + "reads as elected, so a council may show more elected members than it has.",
            });
        }

        /// <summary>
        /// Checks that every village of the council has a member answering for it.
        /// </summary>
        private static void CheckVillages(
            CouncilCompositionRule rule,
            CouncilCompositionViewModel composition,
            List<CouncilComplianceFindingViewModel> findings,
            List<CouncilComplianceSkippedViewModel> skipped,
            ref int run)
        {
            if (!rule.RequireEveryVillageRepresented)
            {
                skipped.Add(Skip(
                    eCouncilComplianceCheck.VillageRepresentation,
                    "This council has not recorded that every village must have a member "
                    + "answering for it."));
                return;
            }

            if (composition.ByVillage.Count == 0)
            {
                skipped.Add(Skip(
                    eCouncilComplianceCheck.VillageRepresentation,
                    "The council has no active villages recorded against it, so there is nothing "
                    + "to be represented."));
                return;
            }

            run++;

            var unrepresented = composition.ByVillage.Where(v => v.IsUnrepresented).ToList();

            if (unrepresented.Count == 0)
            {
                return;
            }

            // The membership's village is the area the member answers for on the council, which
            // Phase D kept deliberately distinct from where the member lives. A member with no
            // village recorded therefore cannot be counted towards any village here: that would
            // be reading a gap in the record as a claim.
            var orphans = composition.WithoutVillage;

            findings.Add(new CouncilComplianceFindingViewModel
            {
                Check = eCouncilComplianceCheck.VillageRepresentation,
                CheckName = eCouncilComplianceCheck.VillageRepresentation.GetDisplayName(),
                Severity = orphans > 0
                    ? eCouncilComplianceSeverity.Unestablished
                    : eCouncilComplianceSeverity.Breach,
                Required = "Every village of the council must have at least one member answering "
                    + "for it.",
                Actual = $"{unrepresented.Count} of {composition.ByVillage.Count} "
                    + $"{(composition.ByVillage.Count == 1 ? "village has" : "villages have")} "
                    + $"nobody: {string.Join(", ", unrepresented.Select(v => v.VillageName))}.",
                Detail = orphans > 0
                    ? $"{orphans} serving {(orphans == 1 ? "member answers" : "members answer")} "
                      + "for no village on record. One of them may already answer for a village "
                      + "listed here, so record their village before reading this as a shortfall."
                    : "Every serving member has a village recorded, so these villages genuinely "
                      + "have nobody answering for them.",
            });
        }

        /// <summary>
        /// Checks that the council's senior traditional leader holds a seat.
        /// </summary>
        private static void CheckLeaderSeat(
            CouncilCompositionRule rule,
            CouncilCompositionViewModel composition,
            List<CouncilComplianceFindingViewModel> findings,
            List<CouncilComplianceSkippedViewModel> skipped,
            ref int run)
        {
            if (!rule.RequireSeniorTraditionalLeaderSeat)
            {
                skipped.Add(Skip(
                    eCouncilComplianceCheck.SeniorTraditionalLeaderSeat,
                    "This council has not recorded that its senior traditional leader must hold "
                    + "a seat."));
                return;
            }

            run++;

            if (composition.SeniorTraditionalLeaderSeated)
            {
                return;
            }

            findings.Add(new CouncilComplianceFindingViewModel
            {
                Check = eCouncilComplianceCheck.SeniorTraditionalLeaderSeat,
                CheckName = eCouncilComplianceCheck.SeniorTraditionalLeaderSeat.GetDisplayName(),

                // Not a Breach. The leader sits ex officio, so his absence from the register is
                // far more often a membership nobody captured than a seat he does not hold -
                // and the composition cannot tell the two apart from here.
                Severity = eCouncilComplianceSeverity.Unestablished,
                Required = "The council's senior traditional leader must hold a seat on it.",
                Actual = "No serving membership is held by the council's senior traditional leader.",
                Detail = "He sits ex officio, so this is usually a membership that was never "
                    + "captured rather than a seat he does not hold. Register him against the "
                    + "council, or check that the council's record names the right leader.",
            });
        }

        /// <summary>
        /// Checks that the single-occupant positions are filled.
        /// </summary>
        private static void CheckOfficeBearers(
            CouncilCompositionRule rule,
            CouncilCompositionViewModel composition,
            List<CouncilComplianceFindingViewModel> findings,
            List<CouncilComplianceSkippedViewModel> skipped,
            ref int run)
        {
            if (!rule.RequireSingleOccupantPositionsFilled)
            {
                skipped.Add(Skip(
                    eCouncilComplianceCheck.SingleOccupantPositions,
                    "This council has not recorded that its office bearers' positions must be "
                    + "filled."));
                return;
            }

            run++;

            if (composition.Vacancies.Count == 0)
            {
                return;
            }

            findings.Add(new CouncilComplianceFindingViewModel
            {
                Check = eCouncilComplianceCheck.SingleOccupantPositions,
                CheckName = eCouncilComplianceCheck.SingleOccupantPositions.GetDisplayName(),

                // A vacancy is a position with no serving holder - a fact about the register
                // with nothing unrecorded behind it.
                Severity = eCouncilComplianceSeverity.Breach,
                Required = "Every office bearer's position must have a holder.",
                Actual = $"{composition.Vacancies.Count} "
                    + $"{(composition.Vacancies.Count == 1 ? "position stands" : "positions stand")} "
                    + $"vacant: "
                    + $"{string.Join(", ", composition.Vacancies.Select(v => v.PositionName))}.",
                Detail = "Appoint a holder, or retire the position on the council's positions "
                    + "screen if the council does not use it.",
            });
        }

        #endregion

        #region Helpers

        /// <summary>
        /// Returns the smallest whole number of members that satisfies a percentage threshold.
        /// </summary>
        /// <param name="percent">The threshold, as a percentage.</param>
        /// <param name="total">The number of members the threshold is taken of.</param>
        /// <returns>The number of members required.</returns>
        /// <remarks>
        /// Rounded up, which is the only defensible direction: a third of seven members is
        /// 2.33, and a council with two women does not have a third of its members being women.
        /// Rounding down would let a council sit one short of every threshold and be reported
        /// compliant. Integer arithmetic rather than <c>Math.Ceiling</c> over doubles, so there
        /// is no floating-point edge where a threshold of 50% of 2 members comes out at 0.9999
        /// and rounds to 1 by luck rather than by rule.
        /// </remarks>
        private static int RequiredCount(int percent, int total)
        {
            var required = (((long)percent * total) + 99) / 100;

            // A threshold over 100% would otherwise ask for more members than the council has,
            // and the finding would read "3 of 2 members". The table refuses such a threshold
            // and so does Validate, but the arithmetic should not depend on that holding.
            return required > total ? total : (int)required;
        }

        /// <summary>Returns a percentage of a total, rounded to the nearest whole number.</summary>
        private static int Percent(int part, int total)
            => total == 0 ? 0 : (int)Math.Round(part * 100.0 / total, MidpointRounding.AwayFromZero);

        /// <summary>
        /// Describes a count against its total, naming what is unrecorded.
        /// </summary>
        /// <remarks>
        /// Every figure this feature reports carries its denominator, for the same reason the
        /// demographics do: "1 of 7" is a figure somebody can act on and "14%" on its own is
        /// not. The unrecorded count is named rather than left implicit, because it is the
        /// difference between a shortfall and a gap in the data.
        /// </remarks>
        private static string Describe(int part, int total, int unknown, string noun)
        {
            var text = $"{part} of {total} serving "
                + $"{(total == 1 ? "member is" : "members are")} {noun} ({Percent(part, total)}%)";

            return unknown > 0
                ? $"{text}, with {unknown} not recorded."
                : $"{text}.";
        }

        /// <summary>Builds a skipped-check entry.</summary>
        private static CouncilComplianceSkippedViewModel Skip(
            eCouncilComplianceCheck check, string reason)
            => new CouncilComplianceSkippedViewModel
            {
                Check = check,
                CheckName = check.GetDisplayName(),
                Reason = reason,
            };

        /// <summary>
        /// Refuses requirements that nothing could satisfy, before they are stored looking
        /// authoritative.
        /// </summary>
        /// <param name="model">The requirements as captured.</param>
        /// <returns>The refusal, or null when the requirements are coherent.</returns>
        private static ValidationResponse Validate(CouncilCompositionRuleViewModel model)
        {
            if (model.MinimumMembers != null && (model.MinimumMembers < 1 || model.MinimumMembers > 200))
            {
                return new ValidationResponse(
                    "A council's smallest size has to be between 1 and 200 members.");
            }

            if (model.MaximumMembers != null && (model.MaximumMembers < 1 || model.MaximumMembers > 200))
            {
                return new ValidationResponse(
                    "A council's largest size has to be between 1 and 200 members.");
            }

            // A minimum above a maximum is not a stricter rule, it is a rule nothing can meet,
            // and every council would be reported in breach of it for ever.
            if (model.MinimumMembers != null
                && model.MaximumMembers != null
                && model.MinimumMembers > model.MaximumMembers)
            {
                return new ValidationResponse(
                    $"The smallest size ({model.MinimumMembers}) cannot be more than the largest "
                    + $"({model.MaximumMembers}) - no council could ever meet that.");
            }

            if (model.WomenThresholdPercent != null
                && (model.WomenThresholdPercent < 0 || model.WomenThresholdPercent > 100))
            {
                return new ValidationResponse(
                    "The threshold for women has to be between 0 and 100 percent.");
            }

            if (model.ElectedThresholdPercent != null
                && (model.ElectedThresholdPercent < 0 || model.ElectedThresholdPercent > 100))
            {
                return new ValidationResponse(
                    "The threshold for elected members has to be between 0 and 100 percent.");
            }

            if (Trimmed(model.DeterminedBy)?.Length > 256)
            {
                return new ValidationResponse(
                    "Who determined the requirements cannot be longer than 256 characters.");
            }

            if (Trimmed(model.Notes)?.Length > 1024)
            {
                return new ValidationResponse("The notes cannot be longer than 1024 characters.");
            }

            return null;
        }

        /// <summary>Returns the requirements in force for a council, or null where none are.</summary>
        /// <param name="traditionalCouncilId">The council.</param>
        /// <param name="cancellationToken">Cancels the request.</param>
        /// <param name="forUpdate">
        /// Whether the row is about to be written to. The repository reads untracked by
        /// default, and a detached row loses its shadow <c>TenantId</c>, so saving one back
        /// writes an empty tenant and the row vanishes behind the tenant query filter. Every
        /// write path in this module therefore reads tracked; this says so once instead of at
        /// each call.
        /// </param>
        private Task<CouncilCompositionRule> FindRuleAsync(
            Guid traditionalCouncilId, CancellationToken cancellationToken, bool forUpdate = false)
            => _context.CouncilCompositionRule.GetEntityAsync<CouncilCompositionRule>(
                r => r.TraditionalCouncilId == traditionalCouncilId && r.IsActive,
                asNoTracking: !forUpdate,
                cancellationToken: cancellationToken);

        /// <summary>Trims a value and turns an empty one into null.</summary>
        private static string Trimmed(string value)
            => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

        /// <summary>Returns the acting user for the audit columns.</summary>
        private string GetActor()
        {
            var name = _currentUser.Principal?.Identity?.Name;
            return string.IsNullOrWhiteSpace(name) ? SystemActor : name;
        }

        #endregion
    }
}
