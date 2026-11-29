// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Purpose:         Defines the BurialSiteViewModel

#region Usings
using ForekBase.Domain.Entities.Enums;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using System;
using System.ComponentModel.DataAnnotations;
#endregion

namespace ForekBase.Domain.Entities.ViewModels
{
    /// <summary>
    /// Carries a burial plot to and from the burial screens.
    /// </summary>
    /// <remarks>
    /// Cemetery and BurialRecord are filled by the mapper for the plot list to read, and are
    /// marked BindNever so a crafted post cannot send an entity graph through them. Without
    /// that, a request could reach the change tracker with its own Cemetery or BurialRecord.
    /// </remarks>
    public record BurialSiteViewModel
    {
        [Key]
        public Guid Id { get; set; }

        [Required(ErrorMessage = "A cemetery is required.")]
        [Display(Name = "Cemetery")]
        public Guid CemeteryId { get; set; }

        [BindNever]
        public Cemetery Cemetery { get; set; }

        [Required(ErrorMessage = "A plot number is required.")]
        [StringLength(40, ErrorMessage = "A plot number cannot be longer than 40 characters.")]
        [Display(Name = "Plot Number")]
        public string PlotNumber { get; set; }

        [Display(Name = "Status")]
        public eBurialPlotStatus BurialPlotStatus { get; set; } = eBurialPlotStatus.Available;

        [Range(0, 9999999, ErrorMessage = "A plot price must be zero or more.")]
        public decimal? Price { get; set; }

        public eBurialSection Section { get; set; }

        [BindNever]
        public BurialRecord BurialRecord { get; set; }

        /// <summary>The cemetery this plot belongs to, for display only.</summary>
        [Display(Name = "Cemetery")]
        public string CemeteryName { get; set; }
    }
}
