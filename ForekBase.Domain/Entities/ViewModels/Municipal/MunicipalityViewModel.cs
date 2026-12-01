// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Created By:      IF Oliphant (on IFOliphantPC)
// Created Date:    28/05/2025 16:57 PM
// Purpose:         Defines the MunicpalityViewModel

#region Usings
using ForekBase.Domain.Entities.Enums;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations.Schema;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
#endregion

namespace ForekBase.Domain.Entities.ViewModels.Municipal
{
    public record MunicipalityViewModel
    {
        /// <summary>
        /// Gets or sets the unique identifier for the municipality.
        /// </summary>
        public Guid Id { get; set; }

        /// <summary>
        /// Gets or sets the name of the municipality.
        /// </summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the category of the municipality (Metropolitan, District, Local).
        /// </summary>
        public eMunicipalityCategory Category { get; set; }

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
        public string Description { get; set; }
        public string Mayor { get; set; }
        public double AreaSquareMeter { get; set; }
        /// <summary>
        /// How many active wards the municipality has. Counted, not entered.
        /// </summary>
        [BindNever]
        public int NumberOfWards { get; set; }
        public string? Logo { get; set; }

        public string DistrictName { get; set; }
        public string Region { get; set; }

        /// <summary>
        /// Gets or sets the unique municipal code.
        /// </summary>
        public string Code { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the primary phone number of the municipality.
        /// </summary>
        public string PhoneNumber { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the email address of the municipality.
        /// </summary>
        public string Email { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the social media handle of the municipality (if applicable).
        /// </summary>
        public string? SocialMediaHandle { get; set; }

        /// <summary>
        /// Gets or sets the official website URL of the municipality.
        /// </summary>
        public string? Website { get; set; }
        /// <summary>
        /// Whether the municipality is in use.
        /// </summary>
        [BindNever]
        public bool IsActive { get; set; } = true;

        // The entity graphs below are filled on the way out for the detail screen. They are
        // BindNever so a posted form cannot send one in: municipalities are shared by every
        // council in the system, and the mapper profiles elsewhere are bare ReverseMaps.
        [BindNever]
        public Address Address { get; set; }

        [BindNever]
        public Contact ContactDetails { get; set; } = new();

        [BindNever]
        public ICollection<Ward> Wards { get; set; } = new List<Ward>();

        [BindNever]
        public ICollection<Councillor> Councillors { get; set; } = new List<Councillor>();

        [NotMapped]
        public IFormFile? LogoFile { get; set; }


    }
}
