// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Purpose:         Defines the PlotViewModel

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
    /// Carries a plot to and from the plot screens.
    /// </summary>
    /// <remarks>
    /// <para>
    /// This exposed six entity members as settable properties — <c>Village</c>, <c>Ward</c>,
    /// <c>CommunityMember</c> and the three child collections — and <c>PlotService</c> mapped the
    /// whole view model onto a new <c>Plot</c>, so a crafted post could hand the change tracker
    /// its own village, ward, member, transactions, documents and history to insert.
    /// </para>
    /// <para>
    /// The collections the plot list reads are kept and marked BindNever; the single entity
    /// references are replaced by the flat names the screens actually display.
    /// </para>
    /// </remarks>
    public record PlotViewModel
    {
        public Guid Id { get; set; }

        /// <summary>
        /// The plot number. Left blank on the registration form, one is derived from the village
        /// code and the next free sequence.
        /// </summary>
        [StringLength(40, ErrorMessage = "A plot number cannot be longer than 40 characters.")]
        [Display(Name = "Plot Number")]
        public string PlotNumber { get; set; }

        [StringLength(600, ErrorMessage = "A description cannot be longer than 600 characters.")]
        public string? Description { get; set; }

        [Range(1, 10000000, ErrorMessage = "A plot size must be between 1 and 10 000 000 square metres.")]
        [Display(Name = "Size (square metres)")]
        public double? Size { get; set; }

        [Display(Name = "Plot Type")]
        public ePlotType Type { get; set; }

        [Display(Name = "Status")]
        public ePlotStatus Status { get; set; } = ePlotStatus.Vacant;

        [Required(ErrorMessage = "A village is required.")]
        [Display(Name = "Village")]
        public Guid VillageId { get; set; }

        [Display(Name = "Allocated To")]
        public Guid? CommunityMemberId { get; set; }

        [Display(Name = "Ward")]
        public Guid? WardId { get; set; }

        #region Display only

        /// <summary>The village the plot sits in.</summary>
        [Display(Name = "Village")]
        public string VillageName { get; set; }

        /// <summary>The ward number, where one is captured.</summary>
        [Display(Name = "Ward")]
        public int? WardNumber { get; set; }

        /// <summary>The member the plot is allocated to, titled and in full.</summary>
        [Display(Name = "Allocated To")]
        public string AllocatedToName { get; set; }

        /// <summary>The identity number of the member the plot is allocated to.</summary>
        [Display(Name = "ID Number")]
        public string AllocatedToIdNumber { get; set; }

        /// <summary>How many people are recorded as occupying the plot.</summary>
        [Display(Name = "Occupants")]
        public int OccupantCount { get; set; }

        [BindNever]
        public ICollection<PlotTransaction> Transactions { get; set; } = new List<PlotTransaction>();

        [BindNever]
        public ICollection<PlotDocument> Documents { get; set; } = new List<PlotDocument>();

        [BindNever]
        public ICollection<PlotHistory> History { get; set; } = new List<PlotHistory>();

        #endregion
    }
}
