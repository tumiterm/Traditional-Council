// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Purpose:         Defines the PlotBoundaryPointViewModel

#region Usings
using System.ComponentModel.DataAnnotations;
#endregion

namespace ForekBase.Domain.Entities.ViewModels
{
    /// <summary>
    /// One beacon on a plot boundary, as captured or displayed.
    /// </summary>
    /// <remarks>
    /// The sequence is not carried: <c>PlotService</c> renumbers the beacons from one in the
    /// order they arrive, so a caller cannot leave a gap or two beacons on the same number.
    /// </remarks>
    public record PlotBoundaryPointViewModel
    {
        [Range(-90, 90, ErrorMessage = "A beacon latitude must be between -90 and 90.")]
        public double Latitude { get; set; }

        [Range(-180, 180, ErrorMessage = "A beacon longitude must be between -180 and 180.")]
        public double Longitude { get; set; }

        [StringLength(40, ErrorMessage = "A beacon reference cannot be longer than 40 characters.")]
        [Display(Name = "Beacon")]
        public string? BeaconReference { get; set; }
    }
}
