// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Created By:      IF Oliphant (on IFOliphantPC)
// Created Date:    05/02/2025 20:42 PM
// Purpose:         Defines the Municipality Class

#region Usings
using ForekBase.Domain.Entities.Common;
using ForekBase.Domain.Entities.Enums;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Text;
using System.Threading.Tasks;
#endregion

namespace ForekBase.Domain.Entities
{
    /// <summary>
    /// Represents a municipality in South Africa.
    /// </summary>
    public class Municipality : IEntity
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
        /// Gets or sets the address of the municipality.
        /// </summary>
        public Address Address { get; set; } = new Address();

        /// <summary>
        /// Gets or sets the province where the municipality is located.
        /// </summary>
        public string Province { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the unique municipal code.
        /// </summary>
        public string Code { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the estimated population of the municipality.
        /// </summary>
        public int Population { get; set; }

        /// <summary>
        /// Gets or sets the number of wards in the municipality.
        /// </summary>
        public int Wards { get; set; }

        /// <summary>
        /// Gets or sets the official website URL of the municipality.
        /// </summary>
        public string? Website { get; set; }

        /// <summary>
        /// Gets or sets the contact details for the municipality.
        /// </summary>
        public Contact ContactDetails { get; set; } = new();

        /// <summary>
        /// Gets or sets the type of governance system used in the municipality.
        /// </summary>
        public string GovernanceType { get; set; } = string.Empty;

        #region IEntity
        public string CreatedBy { get; set; }
        public DateTime CreatedOn { get; set; }
        public string ModifiedBy { get; set; }
        public DateTime ModifiedOn { get; set; }
        public bool IsActive { get; set; }
        public string Version { get; set; }
        #endregion
    }
}
