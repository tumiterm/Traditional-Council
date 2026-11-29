// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Purpose:         Defines the BurialRecordViewModel

#region Usings
using ForekBase.Domain.Entities.Enums;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using System;
using System.ComponentModel.DataAnnotations;
#endregion

namespace ForekBase.Domain.Entities.ViewModels
{
    /// <summary>
    /// Carries a burial record for display.
    /// </summary>
    /// <remarks>
    /// Burial records are only ever read through this view model - they are created as part of
    /// the death report aggregate - so the entity navigations are marked BindNever rather than
    /// left bindable.
    /// </remarks>
    public record BurialRecordViewModel
    {
        public Guid Id { get; set; }

        [Required]
        public Guid DeathReportId { get; set; }

        [BindNever]
        public DeathReport DeathReport { get; set; }

        public Guid? BurialSiteId { get; set; }

        [BindNever]
        public BurialSite BurialSite { get; set; }

        [DataType(DataType.Date)]
        [Display(Name = "Burial Date")]
        public DateTime BurialDate { get; set; }

        [StringLength(1000)]
        [Display(Name = "Ceremony Details")]
        public string CeremonyDetails { get; set; }

        [Display(Name = "Burial Type")]
        public eBurialType BurialType { get; set; }

        public Guid? ServiceProvidersId { get; set; }

        [BindNever]
        public ServiceProviders ServiceProviders { get; set; }

        [Display(Name = "Burial Preference")]
        public eBurialPreference BurialPreference { get; set; }
    }
}
