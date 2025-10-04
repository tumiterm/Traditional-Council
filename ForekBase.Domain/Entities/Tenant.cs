// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Created By:      IF Oliphant (on IFOliphantPC)
// Created Date:    27/Sep/2025 13:10 PM
// Purpose:         Defines the Tenant Class

#region Usings
using ForekBase.Domain.Entities.Common;
using ForekBase.Domain.Entities.Enums;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
#endregion

namespace ForekBase.Domain.Entities
{
    [Table("Tenant", Schema = "Authentication")]
    [Index(nameof(Name), IsUnique = true)]
    /// <summary>
    /// Represents a tenant within the system. 
    /// Each tenant is uniquely identified by its <see cref="Name"/> 
    /// and contains information such as contact details, status, 
    /// configuration settings, and associated product keys.
    /// </summary>
    public class Tenant : IEntity
    {
        /// <summary>
        /// Gets or sets the unique name of the tenant.
        /// </summary>
        [Required, MaxLength(128)]
        public string Name { get; set; }

        /// <summary>
        /// Gets or sets the contact email address for the tenant.
        /// </summary>
        [EmailAddress, MaxLength(256)]
        public string ContactEmail { get; set; }

        /// <summary>
        /// Gets or sets the current status of the tenant.
        /// Defaults to <see cref="eTenantStatus.Active"/>.
        /// </summary>
        public eTenantStatus Status { get; set; } = eTenantStatus.Active;

        /// <summary>
        /// Gets or sets the tenant's configuration settings 
        /// in JSON format (branding, limits, etc.).
        /// </summary>
        public string Settings { get; set; }

        /// <summary>
        /// Gets or sets the collection of product keys associated with the tenant.
        /// </summary>
        public ICollection<ProductKey> ProductKeys { get; set; } = new List<ProductKey>();

        /// <summary>
        /// Gets or sets the concurrency token used by Entity Framework 
        /// to handle optimistic concurrency checks.
        /// </summary>
        [Timestamp]
        public byte[] RowVersion { get; set; }

        #region IEntity

        /// <summary>
        /// Gets or sets the unique identifier for the entity.
        /// </summary>
        public Guid Id { get; set; } = Guid.NewGuid();

        /// <summary>
        /// Gets or sets the username or system name that created the entity.
        /// Defaults to "System".
        /// </summary>
        public string CreatedBy { get; set; } = "System";

        /// <summary>
        /// Gets or sets the UTC timestamp when the entity was created.
        /// </summary>
        public DateTime CreatedOn { get; set; } = DateTime.UtcNow;

        /// <summary>
        /// Gets or sets the username or system name that last modified the entity.
        /// Defaults to "System".
        /// </summary>
        public string ModifiedBy { get; set; } = "System";

        /// <summary>
        /// Gets or sets the UTC timestamp when the entity was last modified.
        /// </summary>
        public DateTime ModifiedOn { get; set; } = DateTime.UtcNow;

        /// <summary>
        /// Gets or sets a value indicating whether the entity is active.
        /// Defaults to <c>true</c>.
        /// </summary>
        public bool IsActive { get; set; } = true;

        /// <summary>
        /// Gets or sets the version of the entity record.
        /// Defaults to "1.0.0".
        /// </summary>
        public string Version { get; set; } = "1.0.0";

        #endregion
    }

}
