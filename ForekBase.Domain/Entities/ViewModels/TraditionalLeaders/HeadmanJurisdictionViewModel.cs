// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Purpose:         Defines the HeadmanJurisdictionViewModel

#region Usings
using System;
using System.ComponentModel.DataAnnotations;
#endregion

namespace ForekBase.Domain.Entities.ViewModels.TraditionalLeaders
{
    /// <summary>
    /// Carries one area a headman is responsible for.
    /// </summary>
    public record HeadmanJurisdictionViewModel
    {
        public Guid Id { get; set; }

        [Required(ErrorMessage = "A headman is required.")]
        [Display(Name = "Headman")]
        public Guid HeadsmanId { get; set; }

        [Required(ErrorMessage = "A village is required.")]
        [Display(Name = "Village")]
        public Guid VillageId { get; set; }

        /// <summary>
        /// The section, or null for the whole village. Deliberately optional: a village small
        /// enough to be governed as one has no sections, and the specification asks that a
        /// section never be required.
        /// </summary>
        [Display(Name = "Section (optional)")]
        public Guid? VillageSectionId { get; set; }

        [DataType(DataType.Date)]
        [Display(Name = "Assigned On")]
        public DateTime AssignedOn { get; set; } = DateTime.UtcNow.Date;

        [StringLength(400, ErrorMessage = "Notes cannot be longer than 400 characters.")]
        public string? Notes { get; set; }

        #region Display only

        /// <summary>The headman, titled and in full.</summary>
        [Display(Name = "Headman")]
        public string HeadmanName { get; set; }

        /// <summary>The headman identity number.</summary>
        [Display(Name = "ID Number")]
        public string IDNumber { get; set; }

        /// <summary>The village the jurisdiction falls in.</summary>
        [Display(Name = "Village")]
        public string VillageName { get; set; }

        /// <summary>The section name, or null when the jurisdiction is the whole village.</summary>
        [Display(Name = "Section")]
        public string? SectionName { get; set; }

        /// <summary>What the council calls the subdivision, where there is one.</summary>
        public string? SectionTypeName { get; set; }

        /// <summary>
        /// How the jurisdiction reads on screen: the village, or the section within it.
        /// </summary>
        public string Scope => string.IsNullOrWhiteSpace(SectionName)
            ? $"{VillageName} (whole village)"
            : $"{SectionName}, {VillageName}";

        #endregion
    }
}
