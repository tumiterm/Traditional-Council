// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Created By:      IF Oliphant (on IFOliphantPC)
// Created Date:    04/Jun/2025 16:41 PM
// Purpose:         Defines the ServiceProviders.

#region Usings
using ForekBase.Domain.Entities.Common;
using ForekBase.Domain.Entities.Enums;
using System;
using System.Collections.Generic;
#endregion

namespace ForekBase.Domain.Entities
{
    /// <summary>
    /// Represents a company or organization providing services for a project (e.g., subcontractor, training provider).
    /// </summary>
    public class ServiceProviders : IEntity
    {
        /// <summary>
        /// Gets or sets the unique identifier for the service provider.
        /// </summary>
        public Guid Id { get; set; } = Guid.NewGuid();

        /// <summary>
        /// Gets or sets the name of the service provider organization or company.
        /// </summary>
        public string Name { get; set; }

        /// <summary>
        /// Gets or sets a brief description of the service provider's role or services.
        /// </summary>
        public string Description { get; set; }

        /// <summary>
        /// Gets or sets the contact person's name at the service provider.
        /// </summary>
        public string ContactPerson { get; set; }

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
        /// Gets or sets the contact information of the service provider.
        /// </summary>
        public Guid ContactDetailsId { get; set; }

        /// <summary>
        /// Gets or sets the operational status of the service provider.
        /// </summary>
        public eServiceProviderOperationStatus OperationalStatus { get; set; } = eServiceProviderOperationStatus.Submitted;

        /// <summary>
        /// Gets or sets the admin remark pertaining to the upload or validity of the permit.
        /// </summary>
        public string? AdminRemark { get; set; }

        /// <summary>
        /// Gets or sets the associated contact details.
        /// </summary>
        public ContactDetails ContactDetails { get; set; }

        /// <summary>
        /// Gets or sets the opportunities created by this service provider under a specific project.
        /// </summary>
        public List<Opportunity> Opportunities { get; set; } = new List<Opportunity>();

        /// <summary>
        /// Gets or sets the operating license.
        /// </summary>
        public string? OperatingLicense { get; set; }

        #region IEntity

        /// <summary>
        /// The username or identifier of the user who created the village record.
        /// </summary>
        public string CreatedBy { get; set; } = "System";

        /// <summary>
        /// The date and time when the village record was created.
        /// </summary>
        public DateTime CreatedOn { get; set; } = DateTime.UtcNow;

        /// <summary>
        /// The username or identifier of the user who last modified the village record.
        /// </summary>
        public string ModifiedBy { get; set; } = "System";

        /// <summary>
        /// The date and time when the village record was last modified.
        /// </summary>

        public DateTime ModifiedOn { get; set; } = DateTime.UtcNow;

        /// <summary>
        /// Indicates whether the village record is currently active.
        /// </summary>
        public bool IsActive { get; set; } = true;

        /// <summary>
        /// The version identifier for tracking changes or updates to the village record.
        /// </summary>
        public string Version { get; set; } = "1.0.0";
        #endregion
    }
}

