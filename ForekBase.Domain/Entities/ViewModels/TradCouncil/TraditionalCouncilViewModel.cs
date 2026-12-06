// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Created By:      IF Oliphant (on IFOliphantPC)
// Created Date:    20/04/2025 20:04 PM
// Purpose:         Defines the TraditionalCouncilViewModel

#region Usings
using ForekBase.Domain.Entities.Enums;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
#endregion

namespace ForekBase.Domain.Entities.ViewModels.TradCouncil
{
    /// <summary>
    /// The view model for a traditional council.
    /// </summary>
    /// <remarks>
    /// The entity navigations below are filled on the way out, for the detail and list
    /// screens, and marked <see cref="BindNeverAttribute"/> so a posted form cannot fill
    /// them on the way in. They used to be bindable while the mapping profile carried a bare
    /// <c>ReverseMap</c>, which made the whole graph - chief, municipality, villages, office,
    /// council members - writable from a form post.
    /// </remarks>
    public record TraditionalCouncilViewModel
    {
        public Guid Id { get; set; }

        /// <summary>
        /// Gets or sets the official name of the council.
        /// </summary>
        [Required(ErrorMessage = "A council name is required.")]
        [StringLength(200, ErrorMessage = "A council name may be at most 200 characters.")]
        public string Name { get; set; }

        /// <summary>
        /// Gets or sets a further name the council is known by. Optional.
        /// </summary>
        [StringLength(200, ErrorMessage = "An alternative name may be at most 200 characters.")]
        public string? AlternativeName { get; set; }

        /// <summary>
        /// Gets or sets the council's unique reference number.
        /// </summary>
        /// <remarks>
        /// Left blank on registration to have one generated. Fixed once assigned, so the
        /// edit screen shows it without letting it be changed.
        /// </remarks>
        [StringLength(32, ErrorMessage = "A reference number may be at most 32 characters.")]
        public string? ReferenceNumber { get; set; }

        /// <summary>
        /// Gets or sets the reference of the proclamation, gazette or notice that recognised
        /// the council. Optional.
        /// </summary>
        [StringLength(128, ErrorMessage = "A recognition reference may be at most 128 characters.")]
        public string? RecognitionReference { get; set; }

        /// <summary>
        /// Gets or sets the date the council was officially recognised. Optional.
        /// </summary>
        [DataType(DataType.Date)]
        public DateTime? RecognitionDate { get; set; }

        /// <summary>
        /// Gets or sets the council's administrative standing. Read-only on this model:
        /// it changes only through the status actions.
        /// </summary>
        [BindNever]
        public eCouncilStatus Status { get; set; }

        /// <summary>
        /// Gets or sets when the standing was last changed.
        /// </summary>
        [BindNever]
        public DateTime? StatusChangedOn { get; set; }

        /// <summary>
        /// Gets or sets why the standing was last changed.
        /// </summary>
        [BindNever]
        public string? StatusReason { get; set; }

        [StringLength(128, ErrorMessage = "A region may be at most 128 characters.")]
        public string Region { get; set; }

        /// <summary>
        /// Gets or sets the area the council covers. Optional.
        /// </summary>
        [StringLength(200, ErrorMessage = "An area may be at most 200 characters.")]
        public string? Area { get; set; }

        [DataType(DataType.Date)]
        public DateTime EstablishedDate { get; set; }

        /// <summary>
        /// Gets or sets the postal code of the address.
        /// </summary>
        public int PostalCode { get; set; }

        /// <summary>
        /// Gets or sets the province where the address is located.
        /// </summary>
        public eProvince Province { get; set; }

        /// <summary>
        /// Gets or sets the street line of the address.
        /// </summary>
        public string StreetLine { get; set; }

        [StringLength(128, ErrorMessage = "A district may be at most 128 characters.")]
        public string? District { get; set; }
        public Guid MunicipalityId { get; set; }

        /// <summary>
        /// Gets or sets the chief holding this council's leadership position, or null while
        /// the position is vacant.
        /// </summary>
        /// <remarks>
        /// Required when establishing a council and nullable thereafter: ending a leader's
        /// term vacates the seat. The seat changes hands only through
        /// <c>IChiefService.InstallLeaderAsync</c>, never through the council edit form,
        /// which has never touched this field.
        /// </remarks>
        public Guid? ChiefId { get; set; }

        [BindNever]
        public Chief Chief { get; set; }

        [BindNever]
        public ICollection<Entities.Village> Villages { get; set; }

        [BindNever]
        public Municipality Municipality { get; set; }

        /// <summary>
        /// Gets or sets the stored logo file name. Set by the upload, not by the form.
        /// </summary>
        [BindNever]
        public string? Logo { get; set; }
        public IFormFile? LogoFile { get; set; }
        public string PhoneNumber { get; set; }
        public string Email { get; set; }
        public Guid? ContactId { get; set; }

        /// <summary>
        /// Gets or sets the office associated with the Traditional Council.
        /// </summary>
        [BindNever]
        public TraditionalCouncilOffice Office { get; set; }

        /// <summary>
        /// Gets or sets the collection of council members belonging to the Traditional Council.
        /// </summary>
        [BindNever]
        public ICollection<TraditionalCouncilMembers> CouncilMembers { get; set; }
    }
}
