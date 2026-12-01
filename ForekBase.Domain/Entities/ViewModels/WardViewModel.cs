// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Created By:      IF Oliphant (on IFOliphantPC)
// Created Date:    30/05/2025 12:24 PM
// Purpose:         Defines the WardViewModel Class

#region Usings
using Microsoft.AspNetCore.Mvc.ModelBinding;
using System;
using System.ComponentModel.DataAnnotations;
#endregion

namespace ForekBase.Domain.Entities.ViewModels
{
    /// <summary>
    /// A municipal electoral ward.
    /// </summary>
    public record WardViewModel
    {
        public Guid Id { get; set; }

        /// <summary>
        /// Gets or sets the ward number, which is what identifies it within a municipality.
        /// </summary>
        [Range(1, 1000, ErrorMessage = "A ward number must be between 1 and 1000.")]
        public int Number { get; set; }

        /// <summary>
        /// Gets or sets the ward's name or description.
        /// </summary>
        [StringLength(250, ErrorMessage = "A ward description may be at most 250 characters.")]
        public string? Description { get; set; }

        [Required(ErrorMessage = "A municipality must be selected.")]
        public Guid MunicipalityId { get; set; }

        /// <summary>
        /// The municipality this ward belongs to. Filled on the way out; never bound.
        /// </summary>
        /// <remarks>
        /// The service used to assign this straight onto the new ward
        /// (<c>Municipality = wardViewModel.Municipality</c>) from a posted form. With the
        /// profile's bare <c>ReverseMap</c> that let a crafted post create or alter a
        /// municipality through a ward - and municipalities are shared across every council.
        /// </remarks>
        [BindNever]
        public Municipality? Municipality { get; set; }

        /// <summary>
        /// The municipality's name, for display, without exposing the entity.
        /// </summary>
        [BindNever]
        public string? MunicipalityName { get; set; }

        /// <summary>
        /// Whether the ward is in use.
        /// </summary>
        [BindNever]
        public bool IsActive { get; set; } = true;
    }
}
