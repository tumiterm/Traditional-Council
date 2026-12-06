// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Purpose:         Read models for council membership history and vacancies.

#region Usings
using ForekBase.Domain.Entities.Enums;
using System;
using System.Collections.Generic;
#endregion

namespace ForekBase.Domain.Entities.ViewModels
{
    /// <summary>
    /// One entry in a member's appointment and position history.
    /// </summary>
    /// <remarks>Requirement 65. Read only - nothing posts a history entry.</remarks>
    public record CouncilMembershipChangeViewModel
    {
        /// <summary>Gets or sets the change's identifier.</summary>
        public Guid Id { get; set; }

        /// <summary>Gets or sets what changed.</summary>
        public eCouncilMembershipChangeType ChangeType { get; set; }

        /// <summary>Gets or sets what the change is called, for display.</summary>
        public string ChangeTypeName { get; set; }

        /// <summary>Gets or sets the value before the change.</summary>
        public string PreviousValue { get; set; }

        /// <summary>Gets or sets the value after the change.</summary>
        public string NewValue { get; set; }

        /// <summary>Gets or sets why the change was made.</summary>
        public string Reason { get; set; }

        /// <summary>Gets or sets the authority the change was made on.</summary>
        public string Authority { get; set; }

        /// <summary>Gets or sets the date the change took effect.</summary>
        public DateTime EffectiveOn { get; set; }

        /// <summary>Gets or sets who recorded the change.</summary>
        public string RecordedBy { get; set; }

        /// <summary>Gets or sets when the change was recorded.</summary>
        public DateTime RecordedOn { get; set; }
    }

    /// <summary>
    /// A single-occupant council position with nobody currently holding it.
    /// </summary>
    /// <remarks>
    /// Requirements 41 and 42. A vacancy is not a stored fact and is deliberately not a
    /// table: it is the absence of an active member in a position only one person may hold,
    /// so it is derived. A stored vacancy would be a second account of the same thing and
    /// would drift the moment a membership ended by any other route.
    /// </remarks>
    public record VacantCouncilPositionViewModel
    {
        /// <summary>Gets or sets the council the position belongs to.</summary>
        public Guid TraditionalCouncilId { get; set; }

        /// <summary>Gets or sets the council's name.</summary>
        public string TraditionalCouncilName { get; set; }

        /// <summary>Gets or sets the vacant position.</summary>
        public eTraditionalCouncilMemberPosition Position { get; set; }

        /// <summary>Gets or sets the position's name, for display.</summary>
        public string PositionName { get; set; }

        /// <summary>Gets or sets the name of the member who last held it, if any.</summary>
        public string PreviousHolder { get; set; }

        /// <summary>Gets or sets how the previous holder's membership ended, if any.</summary>
        public string EndedBecause { get; set; }

        /// <summary>Gets or sets when the position fell vacant, if that is known.</summary>
        public DateTime? VacantSince { get; set; }
    }

    /// <summary>
    /// The composition of one council's membership, for the register screen.
    /// </summary>
    /// <remarks>
    /// The figures requirement 66 asks for that can be answered from this module alone.
    /// Representation and demographics need the community member link to be filled in across
    /// the board, and the invented "stability" figure the council detail page used to draw is
    /// deliberately not reproduced here.
    /// </remarks>
    public record CouncilCompositionViewModel
    {
        /// <summary>Gets or sets the council.</summary>
        public Guid TraditionalCouncilId { get; set; }

        /// <summary>Gets or sets the council's name.</summary>
        public string TraditionalCouncilName { get; set; }

        /// <summary>Gets or sets how many members are currently serving.</summary>
        public int ActiveMembers { get; set; }

        /// <summary>Gets or sets how many memberships have ended.</summary>
        public int FormerMembers { get; set; }

        /// <summary>Gets or sets how many serving members are suspended.</summary>
        public int SuspendedMembers { get; set; }

        /// <summary>Gets or sets how many serving members have a term that has run out.</summary>
        public int ExpiredTerms { get; set; }

        /// <summary>Gets or sets how many serving members are registered residents.</summary>
        public int RegisteredResidents { get; set; }

        /// <summary>Gets or sets the single-occupant positions nobody holds.</summary>
        public IReadOnlyList<VacantCouncilPositionViewModel> Vacancies { get; set; }
            = new List<VacantCouncilPositionViewModel>();

        /// <summary>Gets or sets how many serving members hold each position.</summary>
        public IReadOnlyList<CouncilPositionCountViewModel> ByPosition { get; set; }
            = new List<CouncilPositionCountViewModel>();

        /// <summary>
        /// Gets or sets how many serving members hold their seat by each appointment route.
        /// </summary>
        /// <remarks>Requirements 10 and 66.</remarks>
        public IReadOnlyList<CouncilAppointmentTypeCountViewModel> ByAppointmentType { get; set; }
            = new List<CouncilAppointmentTypeCountViewModel>();

        /// <summary>
        /// Gets or sets how many serving members are traditional leaders.
        /// </summary>
        /// <remarks>Requirement 28 counted, which requirement 67 will want.</remarks>
        public int TraditionalLeaders { get; set; }

        /// <summary>
        /// Gets or sets how the council's villages are represented among its members.
        /// </summary>
        /// <remarks>
        /// Requirement 66's "representation", which could not be answered before Phase D gave
        /// a membership a village. Every village under the council appears, including the ones
        /// with no member, because a village with nobody speaking for it is the finding worth
        /// having - a list of only the represented villages answers the easy half of the
        /// question.
        /// </remarks>
        public IReadOnlyList<CouncilVillageRepresentationViewModel> ByVillage { get; set; }
            = new List<CouncilVillageRepresentationViewModel>();

        /// <summary>
        /// Gets or sets how many serving members are associated with no village at all.
        /// </summary>
        public int WithoutVillage { get; set; }

        /// <summary>Gets or sets the demographics of the serving members.</summary>
        /// <remarks>Requirement 66's "demographics".</remarks>
        public CouncilDemographicsViewModel Demographics { get; set; }
            = new CouncilDemographicsViewModel();
    }

    /// <summary>How many serving members came to hold their seat by one route.</summary>
    public record CouncilAppointmentTypeCountViewModel
    {
        /// <summary>Gets or sets the appointment route.</summary>
        public eCouncilAppointmentType AppointmentType { get; set; }

        /// <summary>Gets or sets the route's name, for display.</summary>
        public string AppointmentTypeName { get; set; }

        /// <summary>Gets or sets how many serving members hold their seat this way.</summary>
        public int Count { get; set; }
    }

    /// <summary>How one village of a council is represented among its members.</summary>
    public record CouncilVillageRepresentationViewModel
    {
        /// <summary>Gets or sets the village.</summary>
        public Guid VillageId { get; set; }

        /// <summary>Gets or sets the village's name.</summary>
        public string VillageName { get; set; }

        /// <summary>Gets or sets how many serving members answer for it.</summary>
        public int Members { get; set; }

        /// <summary>Gets or sets whether nobody answers for it.</summary>
        public bool IsUnrepresented => Members == 0;
    }

    /// <summary>
    /// The demographics of a council's serving members, as far as the records actually say.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Requirement 66. These are not known for every member, and the counts say so rather
    /// than quietly treating "not recorded" as a category or dividing by a smaller
    /// denominator than the reader expects. Gender is held on a registered resident's record
    /// and on a chief's; race, disability, age and years of dwellership are held only on a
    /// resident's. A member who is on no register and holds no leadership has none of it, and
    /// nothing is inferred from their identification number - a South African ID does encode
    /// sex and a birth date, but reading them would turn a validation rule into a source of
    /// demographic fact, and the century digit makes the birth date a guess.
    /// </para>
    /// <para>
    /// <see cref="Known"/> is therefore the denominator for every breakdown below it, and
    /// <see cref="NotRecorded"/> is what the council has still to capture.
    /// </para>
    /// </remarks>
    public record CouncilDemographicsViewModel
    {
        /// <summary>Gets or sets how many serving members have demographics on record.</summary>
        public int Known { get; set; }

        /// <summary>Gets or sets how many serving members have none.</summary>
        public int NotRecorded { get; set; }

        /// <summary>Gets or sets how many of the known members are women.</summary>
        public int Women { get; set; }

        /// <summary>Gets or sets how many of the known members are men.</summary>
        public int Men { get; set; }

        /// <summary>Gets or sets how many have a gender recorded as neither.</summary>
        public int OtherGender { get; set; }

        /// <summary>
        /// Gets or sets how many serving members are recorded as living with a disability.
        /// </summary>
        /// <remarks>
        /// Residents only, so <see cref="OnResidentsRegister"/> is its denominator.
        /// </remarks>
        public int LivingWithDisability { get; set; }

        /// <summary>
        /// Gets or sets how many serving members are on the residents' register.
        /// </summary>
        /// <remarks>
        /// The denominator for disability and population group, which only a resident record
        /// holds. Named for what it is rather than for one of the figures it divides, because
        /// a screen that reports a disability count "of 4 with a disability answer" is saying
        /// something different from "of 4 on the register" and only one of them is true.
        /// </remarks>
        public int OnResidentsRegister { get; set; }

        /// <summary>Gets or sets how many members have an age on record.</summary>
        public int AgeKnown { get; set; }

        /// <summary>Gets or sets the age bands of the members whose age is known.</summary>
        public IReadOnlyList<CouncilAgeBandViewModel> ByAgeBand { get; set; }
            = new List<CouncilAgeBandViewModel>();

        /// <summary>Gets or sets the races of the members whose race is known.</summary>
        public IReadOnlyList<CouncilRaceCountViewModel> ByRace { get; set; }
            = new List<CouncilRaceCountViewModel>();

        /// <summary>
        /// Gets or sets the median number of years the members have lived in the area.
        /// </summary>
        /// <remarks>
        /// Median rather than mean: one member who has been there sixty years would drag an
        /// average away from anything descriptive. Null when no member has it recorded.
        /// </remarks>
        public int? MedianYearsOfDwellership { get; set; }
    }

    /// <summary>How many members fall in one age band.</summary>
    public record CouncilAgeBandViewModel
    {
        /// <summary>Gets or sets the band's label.</summary>
        public string Band { get; set; }

        /// <summary>Gets or sets how many members fall in it.</summary>
        public int Count { get; set; }
    }

    /// <summary>How many members are of one race.</summary>
    public record CouncilRaceCountViewModel
    {
        /// <summary>Gets or sets the race.</summary>
        public eSouthAfricanRace Race { get; set; }

        /// <summary>Gets or sets the race's name, for display.</summary>
        public string RaceName { get; set; }

        /// <summary>Gets or sets how many members are of it.</summary>
        public int Count { get; set; }
    }

    /// <summary>How many serving members hold one position.</summary>
    public record CouncilPositionCountViewModel
    {
        /// <summary>Gets or sets the position.</summary>
        public eTraditionalCouncilMemberPosition Position { get; set; }

        /// <summary>Gets or sets the position's name, for display.</summary>
        public string PositionName { get; set; }

        /// <summary>Gets or sets how many serving members hold it.</summary>
        public int Count { get; set; }

        /// <summary>Gets or sets whether only one member may hold it.</summary>
        public bool IsSingleOccupant { get; set; }
    }
}
