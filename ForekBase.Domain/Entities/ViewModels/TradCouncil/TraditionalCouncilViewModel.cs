// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Created By:      IF Oliphant (on IFOliphantPC)
// Created Date:    20/04/2025 20:04 PM
// Purpose:         Defines the TraditionalCouncilViewModel

#region Usings
using ForekBase.Domain.Entities.Enums;
using Microsoft.AspNetCore.Http;
using System;
using System.Collections.Generic;
#endregion

namespace ForekBase.Domain.Entities.ViewModels.TradCouncil
{
    public record TraditionalCouncilViewModel
    {
        public Guid Id { get; set; }
        public string Name { get; set; }
        public string Region { get; set; }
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

        public string? District { get; set; }
        public Guid MunicipalityId { get; set; }
        public Guid ChiefId { get; set; }
        public Chief Chief { get; set; }
        public ICollection<Entities.Village> Villages { get; set; }
        public Municipality Municipality { get; set; }
        public string? Logo { get; set; }
        public IFormFile? LogoFile { get; set; }
        public string PhoneNumber { get; set; }
        public string Email { get; set; }
        public Guid? ContactId { get; set; }

        /// <summary>
        /// Gets or sets the office associated with the Traditional Council.
        /// </summary>
        public TraditionalCouncilOffice Office { get; set; }

        /// <summary>
        /// Gets or sets the collection of council members belonging to the Traditional Council.
        /// </summary>
        public ICollection<TraditionalCouncilMembers> CouncilMembers { get; set; }
    }
}
