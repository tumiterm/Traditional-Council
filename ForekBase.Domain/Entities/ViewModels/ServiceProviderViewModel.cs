// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Created By:      IF Oliphant (on IFOliphantPC)
// Created Date:    06/Jun/2025 10:37 AM
// Purpose:         Defines the ServiceProviders.

#region Usings
using ForekBase.Domain.Entities.Enums;
using Microsoft.AspNetCore.Http;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
#endregion

namespace ForekBase.Domain.Entities.ViewModels
{
    /// <summary>
    /// Represents a company or organization providing services for a project (e.g., subcontractor, training provider).
    /// </summary>
    public record ServiceProviderViewModel
    {
        /// <summary>
        /// Gets or sets the unique identifier for the service provider.
        /// </summary>
        public Guid Id { get; set; }

        /// <summary>
        /// Gets or sets the name of the service provider organization or company.
        /// </summary>
        public string Name { get; set; }

        /// <summary>
        /// Gets or sets a brief description of the service provider's role or services.
        /// </summary>
        public string Description { get; set; }

        /// <summary>
        /// Gets or sets a services provided by the service provider.
        /// </summary>
        public eServiceProviderType ServiceProviderType { get; set; }

        /// <summary>
        /// Gets or sets the business type provided by the service provider.
        /// </summary>
        public eBusinessType BusinessType { get; set; }

        /// <summary>
        /// Gets or sets the business registration number provided by the service provider.
        /// </summary>
        public string RegistrationNumber { get; set; }

        /// <summary>
        /// Gets or sets the years of experience by the service provider.
        /// </summary>
        public int YearsOfExperience { get; set; }

        /// <summary>
        /// Gets or sets the contact person's name at the service provider.
        /// </summary>
        public string ContactPerson { get; set; }

        /// <summary>
        /// Gets or sets the contact information of the service provider.
        /// </summary>
        public Guid ContactDetailsId { get; set; }

        /// <summary>
        /// Gets or sets the associated contact details.
        /// </summary>
        public ContactDetails ContactDetails { get; set; }

        /// <summary>
        /// Gets or sets the primary cellphone number of the service provider.
        /// </summary>
        public string PrimaryCellphoneNumber { get; set; }

        /// <summary>
        /// Gets or sets the alternative cellphone number of the service provider.
        /// </summary>
        public string? SecondaryCellphoneNumber { get; set; }

        /// <summary>
        /// Gets or sets the email of the service provider.
        /// </summary>
        public string? Email { get; set; }

        /// <summary>
        /// Gets or sets the village this provider is registered in, if any.
        /// </summary>
        /// <remarks>
        /// Null is a deliberate answer and not a missing one: a provider with no village -
        /// an undertaker, a contractor from out of town - is shared across every traditional
        /// council of the tenant. A provider with a village belongs to that village's council
        /// and is seen only by it.
        /// </remarks>
        public Guid? VillageId { get; set; }

        /// <summary>
        /// Gets or sets the name of the village, for display on the register and the detail screen.
        /// </summary>
        public string? VillageName { get; set; }

        /// <summary>
        /// Gets or sets the resident who owns this business, if the register holds one.
        /// </summary>
        /// <remarks>
        /// A trader in a village is usually a person already registered as a community member.
        /// A company engaged on a project usually is not, so this stays optional.
        /// </remarks>
        public Guid? CommunityMemberId { get; set; }

        /// <summary>
        /// Gets or sets the owner's name, for display on the register and the detail screen.
        /// </summary>
        public string? CommunityMemberName { get; set; }

        /// <summary>
        /// Gets or sets the operational status of the service provider.
        /// </summary>
        public eServiceProviderOperationStatus OperationalStatus { get; set; } = eServiceProviderOperationStatus.Submitted;

        /// <summary>
        /// Gets or sets the admin remark pertaining to the upload or validity of the permit.
        /// </summary>
        public string? AdminRemark { get; set; }

        /// <summary>
        /// Gets or sets the operating license.
        /// </summary>
        public string? OperatingLicense { get; set; }

        /// <summary>
        /// Gets or sets the opportunities created by this service provider under a specific project.
        /// </summary>
        public List<Opportunity> Opportunities { get; set; } = new List<Opportunity>();
        public IFormFile? PermitFile { get; set; }
    }
}
