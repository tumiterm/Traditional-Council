// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Purpose:         Defines the DeathReportViewModel

#region Usings
using ForekBase.Domain.Entities.Enums;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using System;
using System.ComponentModel.DataAnnotations;
#endregion

namespace ForekBase.Domain.Entities.ViewModels
{
    /// <summary>
    /// Carries a death report and its burial details to and from the burial screens.
    /// </summary>
    /// <remarks>
    /// <para>
    /// This view model used to expose five whole entities as settable properties -
    /// CommunityMember, BurialSite, ServiceProviders, BurialRecord and a self-referencing
    /// DeathReport - and the service assigned four of them straight onto a new entity graph.
    /// A crafted post could therefore hand EF its own CommunityMember to insert or rewrite.
    /// The two the screens genuinely read are kept and marked BindNever; the rest are gone,
    /// along with the unused BurialRecordId and DeathReportId keys.
    /// </para>
    /// </remarks>
    public record DeathReportViewModel
    {
        public Guid Id { get; set; }

        [Required(ErrorMessage = "A community member is required.")]
        [Display(Name = "Community Member")]
        public Guid CommunityMemberId { get; set; }

        [BindNever]
        public CommunityMember CommunityMember { get; set; }

        [Required(ErrorMessage = "A date of death is required.")]
        [DataType(DataType.Date)]
        [Display(Name = "Date of Death")]
        public DateTime DateOfDeath { get; set; }

        [StringLength(600, ErrorMessage = "Notes cannot be longer than 600 characters.")]
        public string Notes { get; set; }

        [BindNever]
        public BurialRecord BurialRecord { get; set; }

        [Display(Name = "Burial Site")]
        public Guid? BurialSiteId { get; set; }

        [Required(ErrorMessage = "A burial date is required.")]
        [DataType(DataType.Date)]
        [Display(Name = "Burial Date")]
        public DateTime BurialDate { get; set; }

        [StringLength(1000, ErrorMessage = "Ceremony details cannot be longer than 1000 characters.")]
        [Display(Name = "Ceremony Details")]
        public string CeremonyDetails { get; set; }

        [Display(Name = "Burial Type")]
        public eBurialType BurialType { get; set; }

        [Display(Name = "Funeral Parlour")]
        public Guid? ServiceProvidersId { get; set; }

        [Display(Name = "Burial Preference")]
        public eBurialPreference BurialPreference { get; set; }

        /// <summary>
        /// Why the family is asking to bury outside a council cemetery. Required when the
        /// preference is anything other than Cemetery, because that raises a request the
        /// council has to rule on.
        /// </summary>
        [StringLength(800, ErrorMessage = "A reason cannot be longer than 800 characters.")]
        [Display(Name = "Reason for burying outside a cemetery")]
        public string YardBurialReason { get; set; }

        #region Display only

        /// <summary>The deceased, titled and in full, for the report list.</summary>
        [Display(Name = "Deceased")]
        public string DeceasedName { get; set; }

        /// <summary>The deceased identity number, for the report list.</summary>
        [Display(Name = "ID Number")]
        public string IDNumber { get; set; }

        /// <summary>The village the deceased belonged to, for the report list.</summary>
        [Display(Name = "Village")]
        public string VillageName { get; set; }

        /// <summary>The plot the burial used, for the report list. Blank for a home burial.</summary>
        [Display(Name = "Plot")]
        public string PlotNumber { get; set; }

        /// <summary>The cemetery the plot belongs to, for the report list.</summary>
        [Display(Name = "Cemetery")]
        public string CemeteryName { get; set; }

        /// <summary>The funeral parlour that handled the burial, for the report list.</summary>
        [Display(Name = "Funeral Parlour")]
        public string FuneralServiceProvider { get; set; }

        /// <summary>
        /// Where the council's decision on a non-cemetery burial stands, for the report list.
        /// Null when the burial is in a cemetery and so needs no decision.
        /// </summary>
        [Display(Name = "Yard Burial")]
        public eYardBurialApprovalStatus? YardBurialStatus { get; set; }

        /// <summary>The identifier of the yard burial request, for linking to the queue.</summary>
        public Guid? YardBurialApprovalId { get; set; }

        #endregion
    }
}
