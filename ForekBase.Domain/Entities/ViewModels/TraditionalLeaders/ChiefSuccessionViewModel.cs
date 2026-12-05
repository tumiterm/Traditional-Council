// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Purpose:         Defines the ChiefSuccession and ChiefHistoryEntry view models

#region Usings
using ForekBase.Domain.Entities.Enums;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using System;
using System.ComponentModel.DataAnnotations;
#endregion

namespace ForekBase.Domain.Entities.ViewModels
{
    /// <summary>
    /// A named successor to a traditional leadership position.
    /// </summary>
    public record ChiefSuccessionViewModel
    {
        public Guid Id { get; set; }

        /// <summary>The leadership position - the traditional council.</summary>
        [Required(ErrorMessage = "A traditional council must be selected.")]
        public Guid TraditionalCouncilId { get; set; }

        /// <summary>The council's name, for display.</summary>
        [BindNever]
        public string? TraditionalCouncilName { get; set; }

        /// <summary>The leader being succeeded, where there is one.</summary>
        public Guid? OutgoingChiefId { get; set; }

        /// <summary>The outgoing leader's name, for display.</summary>
        [BindNever]
        public string? OutgoingChiefName { get; set; }

        /// <summary>The successor's own chief record, once they have one.</summary>
        public Guid? SuccessorChiefId { get; set; }

        /// <summary>The successor's name as put forward.</summary>
        [Required(ErrorMessage = "A successor's name is required.")]
        [StringLength(200, ErrorMessage = "A name may be at most 200 characters.")]
        public string SuccessorName { get; set; }

        /// <summary>The customary ground on which this person succeeds. Optional.</summary>
        [StringLength(512, ErrorMessage = "A basis of claim may be at most 512 characters.")]
        public string? BasisOfClaim { get; set; }

        /// <summary>
        /// Where the succession stands. Read-only on the way in: a successor is Proposed
        /// when first recorded, and only a deliberate decision moves them on.
        /// </summary>
        [BindNever]
        public eSuccessionStatus Status { get; set; } = eSuccessionStatus.Proposed;

        /// <summary>When the successor was put forward.</summary>
        [DataType(DataType.Date)]
        public DateTime? ProposedOn { get; set; }

        /// <summary>When recognition was granted, where it has been.</summary>
        [BindNever]
        public DateTime? RecognisedOn { get; set; }

        /// <summary>The authority that decided.</summary>
        [StringLength(150, ErrorMessage = "A recognising authority may be at most 150 characters.")]
        public string? RecognisedBy { get; set; }

        /// <summary>Any further detail. Optional.</summary>
        [StringLength(1000, ErrorMessage = "Notes may be at most 1000 characters.")]
        public string? Notes { get; set; }
    }

    /// <summary>
    /// One line of a traditional leader's history.
    /// </summary>
    public record ChiefHistoryEntryViewModel
    {
        /// <summary>When it took effect.</summary>
        public DateTime On { get; set; }

        /// <summary>What kind of entry it is.</summary>
        public string What { get; set; }

        /// <summary>What changed.</summary>
        public string Detail { get; set; }

        /// <summary>Why, where a reason was recorded.</summary>
        public string? Reason { get; set; }

        /// <summary>Who recorded it.</summary>
        public string? RecordedBy { get; set; }
    }
}
