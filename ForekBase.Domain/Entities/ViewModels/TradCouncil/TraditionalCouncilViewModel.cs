// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Created By:      IF Oliphant (on IFOliphantPC)
// Created Date:    20/04/2025 20:04 PM
// Purpose:         Defines the TraditionalCouncilViewModel

using ForekBase.Domain.Entities.Enums;
using System;

namespace ForekBase.Domain.Entities.ViewModels.TradCouncil
{
    public record TraditionalCouncilViewModel
    {
        public Guid Id { get; set; }
        public string Name { get; set; }
        public Guid VillageId { get; set; }
        public string Region { get; set; }
        public DateTime EstablishedDate { get; set; }

        /// <summary>
        /// Gets or sets the unique identifier for the address.
        /// </summary>
        public Guid AddressId { get; set; }

        /// <summary>
        /// Gets or sets the postal code of the address.
        /// </summary>
        public int PostalCode { get; set; }

        /// <summary>
        /// Gets or sets the province where the address is located.
        /// </summary>
        public eProvince Province { get; set; }

        /// <summary>
        /// Gets or sets the type of address (e.g., Residential, Business).
        /// </summary>
        public eAddressType AddressType { get; set; }

        /// <summary>
        /// Gets or sets the street line of the address.
        /// </summary>
        public string StreetLine { get; set; }

        /// <summary>
        /// Gets or sets the city of the address. This field is optional.
        /// </summary>
        public string? city { get; set; }

    }
}
