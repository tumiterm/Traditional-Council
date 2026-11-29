// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Purpose:         Defines the VillageSectionViewModel

#region Usings
using ForekBase.Domain.Entities.Enums;
using System;
using System.ComponentModel.DataAnnotations;
#endregion

namespace ForekBase.Domain.Entities.ViewModels.TraditionalLeaders
{
    /// <summary>
    /// Carries a village subdivision to and from the council screens.
    /// </summary>
    /// <remarks>
    /// Flat throughout: no entity is exposed, so there is nothing for a posted form to reach
    /// the change tracker through.
    /// </remarks>
    public record VillageSectionViewModel
    {
        public Guid Id { get; set; }

        [Required(ErrorMessage = "A village is required.")]
        [Display(Name = "Village")]
        public Guid VillageId { get; set; }

        [Display(Name = "Type")]
        public eVillageSectionType SectionType { get; set; } = eVillageSectionType.Section;

        [Required(ErrorMessage = "A section name is required.")]
        [StringLength(100, ErrorMessage = "A section name cannot be longer than 100 characters.")]
        [Display(Name = "Section Name")]
        public string SectionName { get; set; }

        [StringLength(20, ErrorMessage = "A code cannot be longer than 20 characters.")]
        public string? Code { get; set; }

        [StringLength(300, ErrorMessage = "A description cannot be longer than 300 characters.")]
        public string? Description { get; set; }

        #region Display only

        /// <summary>The village this section belongs to.</summary>
        [Display(Name = "Village")]
        public string VillageName { get; set; }

        /// <summary>How many headmen are responsible for this section.</summary>
        [Display(Name = "Headmen")]
        public int HeadmanCount { get; set; }

        #endregion
    }
}
