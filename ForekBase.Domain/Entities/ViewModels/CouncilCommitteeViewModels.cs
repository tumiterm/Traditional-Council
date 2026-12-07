// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Purpose:         What the screens need about a council's committees. Requirements 22, 23.

#region Usings
using ForekBase.Domain.Entities.Enums;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
#endregion

namespace ForekBase.Domain.Entities.ViewModels
{
    /// <summary>
    /// A committee of a traditional council, as captured and as shown.
    /// </summary>
    /// <remarks>
    /// Requirement 22. One record serves the create form, the edit form and the list, which is
    /// the shape the rest of this module uses: a separate create model would mean two places
    /// where the validation attributes have to agree.
    /// </remarks>
    public record CouncilCommitteeViewModel
    {
        /// <summary>Gets or sets the committee's identifier. Empty when being created.</summary>
        public Guid Id { get; set; }

        /// <summary>Gets or sets the council the committee belongs to.</summary>
        [Required]
        [Display(Name = "Traditional Council")]
        public Guid TraditionalCouncilId { get; set; }

        /// <summary>Gets or sets the council's name, for display.</summary>
        public string TraditionalCouncilName { get; set; }

        /// <summary>
        /// Gets or sets the committee this one sits under, where it is a subcommittee.
        /// </summary>
        [Display(Name = "Subcommittee of")]
        public Guid? ParentCommitteeId { get; set; }

        /// <summary>Gets or sets the parent committee's name, for display.</summary>
        public string ParentCommitteeName { get; set; }

        /// <summary>Gets or sets the committee's name.</summary>
        [Required(ErrorMessage = "Give the committee a name.")]
        [MaxLength(200)]
        [Display(Name = "Committee Name")]
        public string Name { get; set; }

        /// <summary>Gets or sets what the committee is for.</summary>
        [MaxLength(2000)]
        [Display(Name = "Terms of Reference")]
        public string TermsOfReference { get; set; }

        /// <summary>Gets or sets the date the council established it.</summary>
        [Required]
        [DataType(DataType.Date)]
        [Display(Name = "Established On")]
        public DateTime EstablishedOn { get; set; }

        /// <summary>Gets or sets the date it was disbanded, where it has been.</summary>
        [DataType(DataType.Date)]
        [Display(Name = "Disbanded On")]
        public DateTime? DisbandedOn { get; set; }

        /// <summary>Gets or sets why it was disbanded.</summary>
        [MaxLength(512)]
        [Display(Name = "Reason")]
        public string DisbandReason { get; set; }

        /// <summary>Gets a value indicating whether the committee still exists.</summary>
        public bool IsDisbanded => DisbandedOn != null;

        /// <summary>Gets or sets how many members are currently serving on it.</summary>
        public int ServingMembers { get; set; }

        /// <summary>Gets or sets the committee's subcommittees.</summary>
        public IReadOnlyList<CouncilCommitteeViewModel> Subcommittees { get; set; }
            = new List<CouncilCommitteeViewModel>();

        /// <summary>Gets or sets the seats on the committee, current and past.</summary>
        public IReadOnlyList<CouncilCommitteeSeatViewModel> Seats { get; set; }
            = new List<CouncilCommitteeSeatViewModel>();
    }

    /// <summary>
    /// One seat on a committee: who holds it, in what position, for how long.
    /// </summary>
    /// <remarks>Requirements 22 and 23.</remarks>
    public record CouncilCommitteeSeatViewModel
    {
        /// <summary>Gets or sets the seat's identifier. Empty when being created.</summary>
        public Guid Id { get; set; }

        /// <summary>Gets or sets the committee.</summary>
        [Required]
        public Guid CouncilCommitteeId { get; set; }

        /// <summary>Gets or sets the committee's name, for display.</summary>
        public string CommitteeName { get; set; }

        /// <summary>Gets or sets the membership holding the seat.</summary>
        [Required(ErrorMessage = "Name the council member taking the seat.")]
        [Display(Name = "Council Member")]
        public Guid TraditionalCouncilMemberId { get; set; }

        /// <summary>Gets or sets the member's name, for display.</summary>
        public string MemberName { get; set; }

        /// <summary>Gets or sets the member's position on the council, for display.</summary>
        /// <remarks>
        /// Shown beside the committee position because the two are different and a screen that
        /// shows only one of them invites the reader to assume they are the same: the council's
        /// treasurer may well sit as an ordinary member of a committee.
        /// </remarks>
        public string CouncilPositionName { get; set; }

        /// <summary>Gets or sets the position held on the committee.</summary>
        /// <remarks>Requirement 23.</remarks>
        [Display(Name = "Committee Position")]
        public eCommitteePosition Position { get; set; }

        /// <summary>Gets or sets the committee position's name, for display.</summary>
        public string PositionName { get; set; }

        /// <summary>Gets or sets the date the member took the seat.</summary>
        [Required]
        [DataType(DataType.Date)]
        [Display(Name = "Served From")]
        public DateTime ServedFrom { get; set; }

        /// <summary>Gets or sets the date they left it, where they have.</summary>
        [DataType(DataType.Date)]
        [Display(Name = "Served Until")]
        public DateTime? ServedUntil { get; set; }

        /// <summary>Gets or sets why they left.</summary>
        [MaxLength(512)]
        [Display(Name = "Reason")]
        public string EndReason { get; set; }

        /// <summary>Gets a value indicating whether the seat is still held.</summary>
        public bool IsServing => ServedUntil == null;
    }

    /// <summary>
    /// A committee a member sits on, for the member's own profile.
    /// </summary>
    /// <remarks>
    /// Requirement 70's remaining committee half. The profile answers "what does this person do
    /// on this council", and sitting on the finance committee is part of that answer.
    /// </remarks>
    public record CouncilMemberCommitteeViewModel
    {
        /// <summary>Gets or sets the seat's identifier.</summary>
        public Guid Id { get; set; }

        /// <summary>Gets or sets the committee's identifier.</summary>
        public Guid CouncilCommitteeId { get; set; }

        /// <summary>Gets or sets the committee's name.</summary>
        public string CommitteeName { get; set; }

        /// <summary>Gets or sets the parent committee's name, where there is one.</summary>
        /// <remarks>Null for a committee of the council itself.</remarks>
        public string ParentCommitteeName { get; set; }

        /// <summary>Gets or sets the position held on the committee.</summary>
        public eCommitteePosition Position { get; set; }

        /// <summary>Gets or sets the position's name, for display.</summary>
        public string PositionName { get; set; }

        /// <summary>Gets or sets the date the member took the seat.</summary>
        public DateTime ServedFrom { get; set; }

        /// <summary>Gets or sets the date they left it, where they have.</summary>
        public DateTime? ServedUntil { get; set; }

        /// <summary>Gets or sets why they left.</summary>
        public string EndReason { get; set; }

        /// <summary>Gets a value indicating whether the seat is still held.</summary>
        public bool IsServing => ServedUntil == null;

        /// <summary>Gets a value indicating whether the committee has been disbanded.</summary>
        public bool IsCommitteeDisbanded { get; set; }
    }
}
