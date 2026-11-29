// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Purpose:         Defines the PlotOccupantViewModel

#region Usings
using ForekBase.Domain.Entities.Enums;
using System;
using System.ComponentModel.DataAnnotations;
#endregion

namespace ForekBase.Domain.Entities.ViewModels
{
    /// <summary>
    /// Carries a plot occupant to and from the plot screens.
    /// </summary>
    /// <remarks>
    /// The <c>Plot</c> and <c>CommunityMember</c> entities used to be settable here and the
    /// service mapped the view model straight onto a new <c>PlotOccupant</c>, so a posted form
    /// could reach the change tracker through either of them. Both are gone; the flat names the
    /// screens display replace them.
    /// </remarks>
    public record PlotOccupantViewModel
    {
        /// <summary>
        /// The occupant record identifier. It used to default to <c>Guid.NewGuid()</c>, which
        /// meant a posted form with no identifier arrived carrying a random one.
        /// </summary>
        public Guid Id { get; set; }

        [Required(ErrorMessage = "A plot is required.")]
        [Display(Name = "Plot")]
        public Guid PlotId { get; set; }

        [Required(ErrorMessage = "A community member is required.")]
        [Display(Name = "Community Member")]
        public Guid CommunityMemberId { get; set; }

        [Display(Name = "Primary Occupant")]
        public bool IsPrimaryOccupant { get; set; }

        [Display(Name = "Role")]
        public ePlotOccupantRole Role { get; set; }

        [Required(ErrorMessage = "A start date is required.")]
        [DataType(DataType.Date)]
        [Display(Name = "Occupied From")]
        public DateTime StartDate { get; set; }

        [DataType(DataType.Date)]
        [Display(Name = "Occupied Until")]
        public DateTime? EndDate { get; set; }

        [StringLength(400, ErrorMessage = "Notes cannot be longer than 400 characters.")]
        public string? Notes { get; set; }

        #region Display only

        /// <summary>The plot number, for the occupant list.</summary>
        [Display(Name = "Plot")]
        public string PlotNumber { get; set; }

        /// <summary>The occupant, titled and in full.</summary>
        [Display(Name = "Occupant")]
        public string OccupantName { get; set; }

        /// <summary>The occupant identity number.</summary>
        [Display(Name = "ID Number")]
        public string IDNumber { get; set; }

        /// <summary>The village the plot sits in.</summary>
        [Display(Name = "Village")]
        public string VillageName { get; set; }

        #endregion
    }
}
