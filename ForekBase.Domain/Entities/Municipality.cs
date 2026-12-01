// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Created By:      IF Oliphant (on IFOliphantPC)
// Created Date:    05/02/2025 20:42 PM
// Purpose:         Defines the Municipality Class

#region Usings
using ForekBase.Domain.Entities.Common;
using ForekBase.Domain.Entities.Enums;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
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
    /// <remarks>
    /// <para>
    /// Public government geography, deliberately exempt from tenant isolation: several
    /// traditional councils sit inside the same municipality and none of this is private.
    /// The consequence is worth stating plainly - <b>a user of any council can change a
    /// municipality every other council depends on</b>, and nothing here constrains that.
    /// Row-level authorisation over shared geography is still open.
    /// </para>
    /// <para>
    /// <see cref="Code"/> is the national municipal code (FS194, NW383). It identifies the
    /// municipality outside this system, so it is unique and required.
    /// </para>
    /// </remarks>
    [Table("Municipality", Schema = "Location")]
    [Index(nameof(Code), IsUnique = true)]
    [Index(nameof(Name), IsUnique = true)]
    public class Municipality : IEntity
    {
        /// <summary>
        /// Gets or sets the unique identifier for the municipality.
        /// </summary>
        public Guid Id { get; set; } = Guid.NewGuid();

        /// <summary>
        /// Gets or sets the name of the municipality.
        /// </summary>
        [Required, MaxLength(150)]
        public string Name { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the category of the municipality (Metropolitan, District, Local).
        /// </summary>
        public eMunicipalityCategory Category { get; set; }

        /// <summary>
        /// Gets or sets the address of the municipality.
        /// </summary>
        public Address Address { get; set; } = new();

        /// <summary>
        /// Gets or sets the province where the municipality is located.
        /// </summary>
        public eProvince Province { get; set; }

        [MaxLength(150)]
        public string? DistrictName { get; set; }

        [MaxLength(150)]
        public string? Region { get; set; }

        [MaxLength(1000)]
        public string? Description { get; set; }

        [MaxLength(150)]
        public string? Mayor { get; set; }

        public double AreaSquareMeter { get; set; }

        /// <summary>
        /// Gets the number of wards recorded against this municipality.
        /// </summary>
        /// <remarks>
        /// Computed from <see cref="Wards"/> rather than stored. It used to be a column the
        /// registration form set by hand, beside the ward rows themselves - two places
        /// holding one fact, which disagree the moment a ward is added.
        /// </remarks>
        [NotMapped]
        public int NumberOfWards => Wards?.Count(w => w.IsActive) ?? 0;

        [MaxLength(256)]
        public string? Logo { get; set; }

        /// <summary>
        /// Gets or sets the national municipal code, such as FS194. Unique and required.
        /// </summary>
        [Required, MaxLength(20)]
        public string Code { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the contact details for the municipality.
        /// </summary>
        public Contact ContactDetails { get; set; } = new();
        public ICollection<Ward> Wards { get; set; } = new List<Ward>();
        public ICollection<Councillor> Councillors { get; set; } = new List<Councillor>();

        #region IEntity

        public string CreatedBy { get; set; } = "System";

        public DateTime CreatedOn { get; set; } = DateTime.UtcNow;

        public string ModifiedBy { get; set; } = "System";

        public DateTime ModifiedOn { get; set; } = DateTime.UtcNow;

        /// <summary>
        /// Gets or sets whether the municipality is in use.
        /// </summary>
        /// <remarks>
        /// Defaults to true, as every other entity's does. Without the default a municipality
        /// created without the service setting it explicitly would be born inactive.
        /// </remarks>
        public bool IsActive { get; set; } = true;

        public string Version { get; set; } = "1.0.0";

        #endregion
    }
}
