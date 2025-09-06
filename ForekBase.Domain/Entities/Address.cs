// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Created By:      IF Oliphant (on IFOliphantPC)
// Created Date:    05/02/2025 20:57 PM
// Purpose:         Defines the Address Class

#region Usings
using ForekBase.Domain.Entities.Common;
using ForekBase.Domain.Entities.Enums;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations.Schema;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
#endregion

namespace ForekBase.Domain.Entities
{
    [Table("Addresses", Schema = "Location")]

    /// <summary>
    /// Represents an address entity.
    /// </summary>
    public class Address : IEntity
    {
        /// <summary>
        /// Gets or sets the unique identifier for the address.
        /// </summary>
        public Guid Id { get; set; } = Guid.NewGuid();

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
        public string StreetLine {  get; set; }

        /// <summary>
        /// Gets or sets the city of the address. This field is optional.
        /// </summary>
        public string? city { get; set; }

        #region IEntity

        /// <summary>
        /// Gets or sets the user who created the address record.
        /// </summary>
        public string CreatedBy { get; set; } = "System";

        /// <summary>
        /// Gets or sets the date and time when the address record was created.
        /// </summary>
        public DateTime CreatedOn { get; set; } = DateTime.UtcNow;

        /// <summary>
        /// Gets or sets the user who last modified the address record.
        /// </summary>
        public string ModifiedBy { get; set; } = "System";

        /// <summary>
        /// Gets or sets the date and time when the address record was last modified.
        /// </summary>
        public DateTime ModifiedOn { get; set; } = DateTime.UtcNow;

        /// <summary>
        /// Gets or sets a value indicating whether the address record is active.
        /// </summary>
        public bool IsActive { get; set; } = true;

        /// <summary>
        /// Gets or sets the version of the address record.
        /// </summary>
        public string Version { get; set; } = "1.0.0";
        #endregion
    }
}
