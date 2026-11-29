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

        [StringLength(500, ErrorMessage = "A location cannot be longer than 500 characters.")]
        [Display(Name = "Location")]
        public string? LocationDescription { get; set; }

        [Range(0.1, 100000, ErrorMessage = "A length must be between 0.1 and 100 000 metres.")]
        [Display(Name = "Length (m)")]
        public double? LengthMetres { get; set; }

        [Range(0.1, 100000, ErrorMessage = "A width must be between 0.1 and 100 000 metres.")]
        [Display(Name = "Width (m)")]
        public double? WidthMetres { get; set; }

        [Range(-90, 90, ErrorMessage = "A latitude must be between -90 and 90.")]
        public double? Latitude { get; set; }

        [Range(-180, 180, ErrorMessage = "A longitude must be between -180 and 180.")]
        public double? Longitude { get; set; }

        /// <summary>
        /// The plot boundary, as an ordered list of beacons. Supplying a list replaces the
        /// whole boundary; supplying none leaves it untouched on update.
        /// </summary>
        public List<PlotBoundaryPointViewModel> BoundaryPoints { get; set; } = new List<PlotBoundaryPointViewModel>();


        #region Reservation, display only

        /// <summary>The member a reserved plot is being held for.</summary>
        [Display(Name = "Reserved For")]
        public Guid? ReservedForCommunityMemberId { get; set; }

        /// <summary>That member's name, for the plot list.</summary>
        [Display(Name = "Reserved For")]
        public string ReservedForName { get; set; }

        /// <summary>When the reservation lapses.</summary>
        [DataType(DataType.Date)]
        [Display(Name = "Reserved Until")]
        public DateTime? ReservedUntil { get; set; }

        /// <summary>Whether the reservation has already lapsed.</summary>
        public bool ReservationHasLapsed =>
            Status == ePlotStatus.Reserved
            && ReservedUntil.HasValue
            && ReservedUntil.Value.Date < DateTime.UtcNow.Date;

        #endregion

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

        /// <summary>
        /// The headman or headwoman whose jurisdiction the plot falls under, derived from its
        /// village.
        /// </summary>
        /// <remarks>
        /// A plot has no headman of its own: it falls under a jurisdiction, and the
        /// jurisdiction is structural — the plot sits in a village, and the village has its
        /// headmen. Held as a list because a village may have more than one, by section.
        /// <para>
        /// <b>Blocked:</b> <c>Village.HeadsmenId</c> models one headman per village, so this
        /// can only ever yield one today. Expressing several needs the Village-to-Headsman
        /// relationship turned into a join, which is a change to the Village module and is
        /// recorded in REQUIREMENTS-PLOT.md as the blocker for requirements 3, 85, 88 and 91.
        /// </para>
        /// </remarks>
        [Display(Name = "Headman")]
        public IReadOnlyList<string> HeadmanNames { get; set; } = new List<string>();

        /// <summary>
        /// Whether anyone is actually living on the plot right now.
        /// </summary>
        /// <remarks>
        /// Derived from the occupant rows rather than stored as a status. The specification
        /// asks to view allocated and occupied plots separately, and they are separate: a plot
        /// can be allocated to a rights holder who does not live on it. Holding that as a
        /// second value in <c>Plot.Status</c> would give two fields that can disagree, which is
        /// the drift between Status and CommunityMemberId that slice 8 had to fix.
        /// </remarks>
        public bool IsOccupied { get; set; }

        /// <summary>A map link for the plot's reference point, where it has coordinates.</summary>
        public string MapUrl { get; set; }

        /// <summary>How many boundary beacons have been captured.</summary>
        [Display(Name = "Beacons")]
        public int BoundaryPointCount { get; set; }

        [BindNever]
        public ICollection<PlotTransaction> Transactions { get; set; } = new List<PlotTransaction>();

        [BindNever]
        public ICollection<PlotDocument> Documents { get; set; } = new List<PlotDocument>();

        [BindNever]
        public ICollection<PlotHistory> History { get; set; } = new List<PlotHistory>();

        #endregion
    }
}
