// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Purpose:         Defines the CouncilCompositionRule Class

#region Usings
using ForekBase.Domain.Entities.Common;
using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
#endregion

namespace ForekBase.Domain.Entities
{
    /// <summary>
    /// What a particular traditional council's composition is required to look like, so that a
    /// departure from it can be detected.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Requirement 67, and the reason it stayed Missing through four phases: nothing in the
    /// system recorded what the composition requirements <em>were</em>. Phase E built every
    /// figure needed to count against them — seats held by traditional leaders, members per
    /// village with the unrepresented named, gender and the appointment route — but a figure
    /// is not a finding until something says what the figure ought to be.
    /// </para>
    /// <para>
    /// <strong>Why this is a per-council row and not a set of constants.</strong> The statute
    /// does not state one set of numbers that holds everywhere. The requirement that at least
    /// a third of a council's members be women comes with an express proviso that a lower
    /// threshold may be determined for a particular council where too few women are
    /// available — so the threshold is a fact about <em>this</em> council, set by someone with
    /// the authority to set it, not a constant. The number of members a council is to have is
    /// likewise determined by a formula published by the Minister against the size of the
    /// community, so it differs council by council and is not derivable from code at all.
    /// </para>
    /// <para>
    /// There is a second reason, and it is the stronger one. The Act this would otherwise be
    /// hard-coded from is contested: in <em>Mogale and Others v Speaker of the National
    /// Assembly</em> (30 May 2023) the Constitutional Court declared the Traditional and
    /// Khoi-San Leadership Act 3 of 2019 invalid for want of public participation, suspending
    /// the declaration for twenty-four months, and that period ran out in May 2025 with the
    /// replacement Bill still out for comment. Numbers written into a service would be this
    /// system asserting a legal position on which Parliament has not settled. A row that a
    /// council fills in, with the authority for it recorded alongside, asserts only what
    /// somebody at that council actually told us.
    /// </para>
    /// <para>
    /// Every threshold is therefore nullable, and a null threshold is not zero: it means the
    /// requirement has not been recorded for this council, and the corresponding check is not
    /// run rather than run against an assumed figure. A council with no rule row at all is
    /// reported as having no requirements recorded — which is itself worth saying on screen,
    /// and is very different from being compliant.
    /// </para>
    /// </remarks>
    [Table("CouncilCompositionRule", Schema = "MasterData")]
    public class CouncilCompositionRule : IEntity
    {
        /// <summary>Gets or sets the unique identifier for the rule.</summary>
        public Guid Id { get; set; } = Guid.NewGuid();

        /// <summary>Gets or sets the council these requirements apply to.</summary>
        /// <remarks>
        /// One row per council, enforced by a filtered unique index. A council's requirements
        /// are amended in place rather than superseded by a second row, because the question
        /// on screen is always "what is required of this council now".
        /// </remarks>
        public Guid TraditionalCouncilId { get; set; }

        /// <summary>Gets or sets the council these requirements apply to.</summary>
        public TraditionalCouncil TraditionalCouncil { get; set; }

        /// <summary>
        /// Gets or sets the fewest members the council is to have, where a number has been
        /// determined.
        /// </summary>
        /// <remarks>
        /// Null where no determination has been recorded. Not defaulted: the number comes from
        /// a formula published against the size of the community, so guessing it would invent
        /// a determination nobody made.
        /// </remarks>
        [Range(1, 200)]
        public int? MinimumMembers { get; set; }

        /// <summary>
        /// Gets or sets the most members the council is to have, where a number has been
        /// determined.
        /// </summary>
        [Range(1, 200)]
        public int? MaximumMembers { get; set; }

        /// <summary>
        /// Gets or sets the smallest share of the council's members, as a percentage, that must
        /// be women.
        /// </summary>
        /// <remarks>
        /// A third is the figure the statute states, and the maintenance screen offers 33 as
        /// its starting point, but the column is nullable and freely editable because the same
        /// provision allows a lower threshold to be determined for a council where too few
        /// women are available.
        /// </remarks>
        [Range(0, 100)]
        public int? WomenThresholdPercent { get; set; }

        /// <summary>
        /// Gets or sets the smallest share of the council's members, as a percentage, that must
        /// hold their seats by election rather than by selection or appointment.
        /// </summary>
        /// <remarks>
        /// Forty percent is the figure the statute states, against sixty percent selected by
        /// the senior traditional leader. Counted over
        /// <c>eCouncilAppointmentType.Elected</c>, which Phase C stored for exactly this.
        /// </remarks>
        [Range(0, 100)]
        public int? ElectedThresholdPercent { get; set; }

        /// <summary>
        /// Gets or sets whether every village of the council is required to have at least one
        /// member answering for it.
        /// </summary>
        /// <remarks>
        /// Not a statutory figure but a rule councils hold themselves to, and the one Phase D
        /// deliberately made answerable by keeping the membership's village distinct from the
        /// member's residence. Off by default: a council that has not said this is required
        /// should not be told it is in breach of it.
        /// </remarks>
        public bool RequireEveryVillageRepresented { get; set; }

        /// <summary>
        /// Gets or sets whether the council's senior traditional leader is required to hold a
        /// seat on it.
        /// </summary>
        /// <remarks>
        /// The senior traditional leader sits ex officio and chairs the council, so his absence
        /// from the register is ordinarily a gap in the record rather than a real vacancy —
        /// which is precisely why it is worth surfacing.
        /// </remarks>
        public bool RequireSeniorTraditionalLeaderSeat { get; set; }

        /// <summary>
        /// Gets or sets whether the council's single-occupant positions are required to be
        /// filled.
        /// </summary>
        /// <remarks>
        /// The chairperson, deputy chairperson, secretary, deputy secretary and treasurer.
        /// Requirement 20 already refuses a second holder and requirement 42 already lists the
        /// vacancies; this turns a standing vacancy into a finding rather than a note.
        /// </remarks>
        public bool RequireSingleOccupantPositionsFilled { get; set; }

        /// <summary>
        /// Gets or sets who determined these requirements, where that was recorded.
        /// </summary>
        /// <remarks>
        /// Free text, because the answer is a sentence and no dropdown holds it — "the
        /// Premier's determination of 12 March 2024 under section 16(2)(b)" is the sort of
        /// thing that belongs here. Without it a threshold is a number nobody can account for,
        /// which is worse than no threshold at all.
        /// </remarks>
        [MaxLength(256)]
        public string DeterminedBy { get; set; }

        /// <summary>Gets or sets the date the determination takes effect from.</summary>
        public DateTime? DeterminedOn { get; set; }

        /// <summary>Gets or sets anything further worth recording about the determination.</summary>
        [MaxLength(1024)]
        public string Notes { get; set; }

        /// <inheritdoc/>
        public string CreatedBy { get; set; } = "System";

        /// <inheritdoc/>
        public DateTime CreatedOn { get; set; } = DateTime.UtcNow;

        /// <inheritdoc/>
        public string ModifiedBy { get; set; } = "System";

        /// <inheritdoc/>
        public DateTime ModifiedOn { get; set; } = DateTime.UtcNow;

        /// <summary>
        /// Gets or sets whether these requirements are the ones in force for the council.
        /// </summary>
        /// <remarks>
        /// Withdrawing a determination deactivates the row rather than deleting it, so that
        /// what the council was held to last year can still be read.
        /// </remarks>
        public bool IsActive { get; set; } = true;

        /// <inheritdoc/>
        public string Version { get; set; } = "1.0.0";
    }
}
