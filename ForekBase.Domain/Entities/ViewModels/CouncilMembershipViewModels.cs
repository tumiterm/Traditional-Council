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
