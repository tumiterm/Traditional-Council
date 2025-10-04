// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Created By:      IF Oliphant (on IFOliphantPC)
// Created Date:    27/Sep/2025 13:13 PM
// Purpose:         Defines the ProductKey Class

#region Usings
using ForekBase.Domain.Entities.Common;
using ForekBase.Domain.Entities.Enums;
using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;
#endregion

namespace ForekBase.Domain.Entities
{
    [Table("ProductKey", Schema = "Authentication")]
    [Index(nameof(Key), IsUnique = true)]
    /// <summary>
    /// Represents a license or product key assigned to a tenant.
    /// Each product key is unique and contains metadata such as duration, price, 
    /// activation state, and its relationship to a <see cref="Tenant"/>.
    /// </summary>
    public class ProductKey : IEntity
    {
        /// <summary>
        /// Gets or sets the unique product key string.
        /// Example: "AB12C-DE34F-GH56I-JK78L".
        /// </summary>
        [Required, MaxLength(64)]
        public string Key { get; set; }

        /// <summary>
        /// Gets or sets the foreign key referencing the owning tenant.
        /// </summary>
        [Required]
        public Guid TenantId { get; set; }

        /// <summary>
        /// Gets or sets the tenant associated with this product key.
        /// </summary>
        public Tenant Tenant { get; set; }

        /// <summary>
        /// Gets or sets the license duration in days.
        /// Minimum is 1 day, maximum is 1825 days (5 years).
        /// </summary>
        [Range(1, 1825)]
        public int DurationInDays { get; set; }

        /// <summary>
        /// Gets or sets the price of the product key in decimal format.
        /// Limited to a maximum of 999,999 with 2 decimal places.
        /// </summary>
        [Column(TypeName = "decimal(18,2)")]
        [Range(0, 999999)]
        public decimal Price { get; set; }

        /// <summary>
        /// Gets or sets the date when the product key was activated, if applicable.
        /// </summary>
        public DateTime? ActivationDate { get; set; }

        /// <summary>
        /// Gets the expiration date of the product key, 
        /// calculated from <see cref="ActivationDate"/> + <see cref="DurationInDays"/>.
        /// Returns <c>null</c> if not activated.
        /// </summary>
        [NotMapped]
        public DateTime? ExpirationDate => ActivationDate?.AddDays(DurationInDays);

        /// <summary>
        /// Gets or sets the current status of the product key.
        /// Defaults to <see cref="eProductKeyStatus.Unused"/>.
        /// </summary>
        public eProductKeyStatus Status { get; set; } = eProductKeyStatus.Unused;

        /// <summary>
        /// Gets or sets the concurrency token used by Entity Framework 
        /// to handle optimistic concurrency checks.
        /// </summary>
        [Timestamp]
        public byte[] RowVersion { get; set; }

        /// <summary>
        /// Gets a value indicating whether the product key has expired.
        /// </summary>
        [NotMapped]
        public bool IsExpired => ExpirationDate != null && ExpirationDate <= DateTime.UtcNow;

        /// <summary>
        /// Gets a value indicating whether the product key is in use.
        /// A product key is considered in use if it has been activated 
        /// and its <see cref="Status"/> is <see cref="eProductKeyStatus.Active"/>.
        /// </summary>
        [NotMapped]
        public bool IsInUse => ActivationDate.HasValue && Status == eProductKeyStatus.Active;

        /// <summary>
        /// Gets a value indicating whether the product key is valid.
        /// A key is valid if it is active and not expired.
        /// </summary>
        [NotMapped]
        public bool IsValid => Status == eProductKeyStatus.Active && !IsExpired;

        /// <summary>
        /// Gets or sets the maximum number of allowed users for this product key.
        /// Defaults to 10.
        /// </summary>
        public int MaxAllowedUsers { get; set; } = 10;

        // Optional: Uncomment if needed
        // public int? MaxConcurrentUsers { get; set; }

        #region IEntity

        /// <summary>
        /// Gets or sets the unique identifier for the entity.
        /// </summary>
        public Guid Id { get; set; } = Guid.NewGuid();

        /// <summary>
        /// Gets or sets an optional display label or friendly name for the product key.
        /// </summary>
        public string Name { get; set; }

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
