// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Purpose:         Defines the YardBurialApprovalViewModel

#region Usings
using ForekBase.Domain.Entities.Enums;
using System;
using System.ComponentModel.DataAnnotations;
#endregion

namespace ForekBase.Domain.Entities.ViewModels
{
    /// <summary>
    /// Carries a request to bury outside a council cemetery, and the decision on it.
    /// </summary>
    /// <remarks>
    /// Flat throughout. The entity navigations are not exposed at all, so there is nothing for
    /// a posted form to reach the change tracker through — the mistake the rest of the burial
    /// view models had to be corrected for.
    /// </remarks>
    public record YardBurialApprovalViewModel
    {
        public Guid Id { get; set; }

        [Required]
        public Guid DeathReportId { get; set; }

        [Display(Name = "Status")]
        public eYardBurialApprovalStatus ApprovalStatus { get; set; } = eYardBurialApprovalStatus.Pending;

        [StringLength(800, ErrorMessage = "A reason cannot be longer than 800 characters.")]
        [Display(Name = "Reason for the request")]
        public string RequestReason { get; set; }

        [StringLength(800, ErrorMessage = "A comment cannot be longer than 800 characters.")]
        [Display(Name = "Decision note")]
        public string Comments { get; set; }

        [Display(Name = "Decided by")]
        public string ProcessedBy { get; set; }

        [Display(Name = "Decided on")]
        public DateTime? ProcessedDate { get; set; }

        [Display(Name = "Requested on")]
        public DateTime CreatedOn { get; set; }

        #region From the death report, for display

        /// <summary>The community member the request is about.</summary>
        public Guid CommunityMemberId { get; set; }

        /// <summary>The deceased, titled and in full.</summary>
        [Display(Name = "Deceased")]
        public string DeceasedName { get; set; }

        /// <summary>The deceased identity number.</summary>
        [Display(Name = "ID Number")]
        public string IDNumber { get; set; }

        /// <summary>The village the deceased belonged to.</summary>
        [Display(Name = "Village")]
        public string VillageName { get; set; }

        /// <summary>Date of death.</summary>
        [Display(Name = "Date of Death")]
        public DateTime DateOfDeath { get; set; }

        /// <summary>The planned burial date, which is what makes a pending request urgent.</summary>
        [Display(Name = "Burial Date")]
        public DateTime BurialDate { get; set; }

        /// <summary>Where the family asked to bury - home, private farm or other.</summary>
        [Display(Name = "Requested Place")]
        public eBurialPreference BurialPreference { get; set; }

        #endregion
    }
}
