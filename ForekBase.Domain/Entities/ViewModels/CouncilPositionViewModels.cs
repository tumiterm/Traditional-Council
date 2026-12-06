// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Purpose:         Positions, holdings and responsibilities, as the screens see them.

#region Usings
using ForekBase.Domain.Entities.Enums;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
#endregion

namespace ForekBase.Domain.Entities.ViewModels
{
    /// <summary>
    /// A configurable council position, for the screen that maintains them.
    /// </summary>
    /// <remarks>
    /// Requirement 9. The whole point of the table is that somebody can add a position
    /// without a deployment, so this is bound from a form - which is why the properties the
    /// server owns are marked <c>[BindNever]</c>.
    /// </remarks>
    public class CouncilPositionViewModel
    {
        /// <summary>Gets or sets the position identifier. Empty when creating.</summary>
        public Guid Id { get; set; }

        /// <summary>Gets or sets the position's name.</summary>
        [Required(ErrorMessage = "A position needs a name.")]
        [StringLength(120, MinimumLength = 2)]
        public string Name { get; set; }

        /// <summary>
        /// Gets or sets whether only one member of a council may hold it at a time.
        /// </summary>
        /// <remarks>Requirement 20. The property the enum could not express.</remarks>
        [Display(Name = "Only one member may hold this at a time")]
        public bool IsSingleOccupant { get; set; }

        /// <summary>Gets or sets where the position sorts in a council's composition.</summary>
        [Range(0, 999)]
        [Display(Name = "Display order")]
        public int DisplayOrder { get; set; }

        /// <summary>Gets or sets whether the position is offered for new appointments.</summary>
        [Display(Name = "Available for appointment")]
        public bool IsActive { get; set; } = true;

        /// <summary>Gets a value indicating whether this position was seeded.</summary>
        /// <remarks>A seeded position cannot be deleted; the screen hides the button.</remarks>
        [BindNever]
        public bool IsSystem { get; set; }

        /// <summary>Gets how many members currently hold the position.</summary>
        [BindNever]
        public int CurrentHolders { get; set; }

        /// <summary>Gets the responsibilities that come with the position.</summary>
        /// <remarks>Requirement 24.</remarks>
        [BindNever]
        public IReadOnlyList<CouncilResponsibilityViewModel> Responsibilities { get; set; }
            = new List<CouncilResponsibilityViewModel>();
    }

    /// <summary>
    /// One position held by one member, including an acting appointment.
    /// </summary>
    /// <remarks>Requirements 19, 39 and 40. Read-only.</remarks>
    public class CouncilMemberPositionViewModel
    {
        /// <summary>Gets or sets the holding identifier.</summary>
        public Guid Id { get; set; }

        /// <summary>Gets or sets the membership.</summary>
        public Guid TraditionalCouncilMemberId { get; set; }

        /// <summary>Gets or sets the member's display name.</summary>
        public string MemberName { get; set; }

        /// <summary>Gets or sets the position identifier.</summary>
        public Guid CouncilPositionId { get; set; }

        /// <summary>Gets or sets the position's name.</summary>
        public string PositionName { get; set; }

        /// <summary>Gets or sets whether this is the member's substantive position.</summary>
        public bool IsSubstantive { get; set; }

        /// <summary>Gets or sets whether the member holds it in an acting capacity.</summary>
        public bool IsActing { get; set; }

        /// <summary>Gets or sets when the member took it.</summary>
        public DateTime HeldFrom { get; set; }

        /// <summary>Gets or sets when they gave it up, or are due to.</summary>
        public DateTime? HeldUntil { get; set; }

        /// <summary>Gets or sets why they gave it up.</summary>
        public string EndReason { get; set; }

        /// <summary>Gets a value indicating whether the holding is still open.</summary>
        public bool IsCurrent => HeldUntil == null || HeldUntil.Value.Date >= DateTime.UtcNow.Date;

        /// <summary>
        /// Gets a value indicating whether an acting appointment has run past its end date.
        /// </summary>
        /// <remarks>
        /// Requirement 40. An acting appointment with no end date is not acting, it is
        /// holding the position, so the screens say so rather than letting it run on unnoticed.
        /// </remarks>
        public bool HasLapsed
            => IsActing && HeldUntil != null && HeldUntil.Value.Date < DateTime.UtcNow.Date;

        /// <summary>Gets or sets how the holding reads on screen.</summary>
        public string What { get; set; }
    }

    /// <summary>
    /// One responsibility, of a position or of a member.
    /// </summary>
    /// <remarks>Requirements 18 and 24.</remarks>
    public class CouncilResponsibilityViewModel
    {
        /// <summary>Gets or sets the responsibility identifier.</summary>
        public Guid Id { get; set; }

        /// <summary>Gets or sets what is to be done.</summary>
        [Required(ErrorMessage = "Describe the responsibility.")]
        [StringLength(300, MinimumLength = 3)]
        public string Description { get; set; }

        /// <summary>Gets or sets further detail.</summary>
        [StringLength(1000)]
        public string Detail { get; set; }

        /// <summary>Gets or sets when it was taken on.</summary>
        [DataType(DataType.Date)]
        public DateTime AssignedOn { get; set; } = DateTime.UtcNow.Date;

        /// <summary>Gets or sets when it ended, where it has.</summary>
        [BindNever]
        public DateTime? EndedOn { get; set; }

        /// <summary>
        /// Gets or sets where the responsibility comes from - the position, or the person.
        /// </summary>
        /// <remarks>
        /// A member's effective responsibilities are the union of the two, and the screen has
        /// to say which is which: one can be ended for this member, the other belongs to
        /// whoever holds the position.
        /// </remarks>
        [BindNever]
        public string Source { get; set; }

        /// <summary>Gets or sets the position it belongs to, where it belongs to one.</summary>
        [BindNever]
        public Guid? CouncilPositionId { get; set; }

        /// <summary>Gets or sets the member it belongs to, where it belongs to one.</summary>
        [BindNever]
        public Guid? TraditionalCouncilMemberId { get; set; }

        /// <summary>Gets a value indicating whether the responsibility still stands.</summary>
        public bool IsCurrent => EndedOn == null;
    }

    /// <summary>
    /// What a member is answerable for: their position's responsibilities and their own.
    /// </summary>
    /// <remarks>
    /// Requirements 18 and 24 are only useful together. Nobody asks "what does the secretary
    /// do" and "what has this person been given" separately; they ask what this member is
    /// responsible for, which is both.
    /// </remarks>
    public class CouncilMemberResponsibilitiesViewModel
    {
        /// <summary>Gets or sets the membership.</summary>
        public Guid TraditionalCouncilMemberId { get; set; }

        /// <summary>Gets or sets the member's display name.</summary>
        public string MemberName { get; set; }

        /// <summary>Gets or sets every position the member currently holds.</summary>
        public IReadOnlyList<CouncilMemberPositionViewModel> Positions { get; set; }
            = new List<CouncilMemberPositionViewModel>();

        /// <summary>Gets or sets the responsibilities, from the positions and the person.</summary>
        public IReadOnlyList<CouncilResponsibilityViewModel> Responsibilities { get; set; }
            = new List<CouncilResponsibilityViewModel>();
    }

    /// <summary>What the appointment detail screen needs to offer.</summary>
    public class CouncilAppointmentDetailViewModel
    {
        /// <summary>Gets or sets the membership.</summary>
        public Guid Id { get; set; }

        /// <summary>Gets or sets how the member came to hold the seat.</summary>
        /// <remarks>Requirement 10.</remarks>
        [Display(Name = "Appointment type")]
        public eCouncilAppointmentType AppointmentType { get; set; }

        /// <summary>Gets or sets how it was actually done.</summary>
        /// <remarks>Requirement 11.</remarks>
        [StringLength(256)]
        [Display(Name = "Method")]
        public string AppointmentMethod { get; set; }
    }
}
