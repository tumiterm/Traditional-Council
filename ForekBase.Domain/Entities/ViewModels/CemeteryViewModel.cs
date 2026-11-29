// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Purpose:         Defines the CemeteryViewModel

#region Usings
using ForekBase.Domain.Entities.Enums;
using System;
using System.ComponentModel.DataAnnotations;
#endregion

namespace ForekBase.Domain.Entities.ViewModels
{
    /// <summary>
    /// Carries a cemetery to and from the burial configuration screen.
    /// </summary>
    /// <remarks>
    /// The Village entity and the BurialSites collection used to be exposed here, which made
    /// them bindable from a posted form and so writable by a crafted request. Nothing read
    /// them, so they are replaced by the flat, read-only figures the screen actually shows.
    /// </remarks>
    public record CemeteryViewModel
    {
        public Guid Id { get; set; }

        [Required(ErrorMessage = "A cemetery name is required.")]
        [StringLength(200, ErrorMessage = "A cemetery name cannot be longer than 200 characters.")]
        [Display(Name = "Cemetery Name")]
        public string Name { get; set; }

        public bool IsActive { get; set; } = true;

        [StringLength(500, ErrorMessage = "The location description cannot be longer than 500 characters.")]
        [Display(Name = "Location")]
        public string LocationDescription { get; set; }

        [Range(0, 999999999, ErrorMessage = "The size must be zero or more.")]
        [Display(Name = "Size (square metres)")]
        public decimal SizeSqMeters { get; set; }

        [Range(0, int.MaxValue, ErrorMessage = "Plots allocated must be zero or more.")]
        [Display(Name = "Plots Allocated")]
        public int PlotsAllocated { get; set; }

        [Display(Name = "Cemetery Type")]
        public eCemeteryType CemeteryType { get; set; }

        [DataType(DataType.Date)]
        [Display(Name = "Established Date")]
        public DateTime EstablishedDate { get; set; }

        [Display(Name = "Registered With Municipality")]
        public bool IsRegisteredWithMunicipality { get; set; }

        [StringLength(150, ErrorMessage = "The contact person cannot be longer than 150 characters.")]
        [Display(Name = "Contact Person")]
        public string ContactPerson { get; set; }

        [StringLength(20, ErrorMessage = "A contact number cannot be longer than 20 characters.")]
        [Display(Name = "Contact Number")]
        public string ContactNumber { get; set; }

        [Range(0, 9999999, ErrorMessage = "The burial fee must be zero or more.")]
        [Display(Name = "Burial Fee")]
        public decimal? BurialFee { get; set; }

        [StringLength(800, ErrorMessage = "Remarks cannot be longer than 800 characters.")]
        public string Remarks { get; set; }

        [Range(0, int.MaxValue, ErrorMessage = "Total capacity must be zero or more.")]
        [Display(Name = "Total Capacity")]
        public int TotalCapacity { get; set; }

        [Required(ErrorMessage = "A village is required.")]
        [Display(Name = "Village")]
        public Guid VillageId { get; set; }

        /// <summary>The village this cemetery serves, for display only.</summary>
        [Display(Name = "Village")]
        public string VillageName { get; set; }

        /// <summary>How many plots have actually been created, for display only.</summary>
        [Display(Name = "Plots Created")]
        public int PlotsCreated { get; set; }

        /// <summary>How many of those plots are still available, for display only.</summary>
        [Display(Name = "Plots Available")]
        public int PlotsAvailable { get; set; }
    }
}
