// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Created By:      IF Oliphant (on IFOliphantPC)
// Created Date:    28/05/2025 13:01 PM
// Purpose:         Defines the Ward Class

#region Usings
using ForekBase.Domain.Entities.Common;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations.Schema;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
#endregion

namespace ForekBase.Domain.Entities
{
    /// <summary>
    /// Defines the Ward Class
    /// </summary>
    [Table("Ward", Schema = "Location")]
    public class Ward : IEntity
    {
        /// <summary>
        /// Gets or sets the unique identifier for the Ward.
        /// </summary>
        public Guid Id { get; set; }

        /// <summary>
        /// Gets or sets the ward number.
        /// </summary>
        public int Number { get; set; }

        /// <summary>
        /// Gets or sets the description of the ward.
        /// </summary>
        public string Description { get; set; }

        /// <summary>
        /// Gets or sets the unique identifier of the municipality to which this ward belongs.
        /// </summary>
        public Guid MunicipalityId { get; set; }

        /// <summary>
        /// Gets or sets the municipality entity associated with this ward.
        /// </summary>
        public Municipality Municipality { get; set; }

        #region IEntity

        /// <summary>
        /// Gets or sets the username or identifier of the user who created this ward record.
        /// </summary>
        public string CreatedBy { get; set; }

        /// <summary>
        /// Gets or sets the date and time when this ward record was created.
        /// </summary>
        public DateTime CreatedOn { get; set; }

        /// <summary>
        /// Gets or sets the username or identifier of the user who last modified this ward record.
        /// </summary>
        public string ModifiedBy { get; set; }

        /// <summary>
        /// Gets or sets the date and time when this ward record was last modified.
        /// </summary>
        public DateTime ModifiedOn { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether this ward is active.
        /// </summary>
        public bool IsActive { get; set; }

        /// <summary>
        /// Gets or sets the version identifier for concurrency control or versioning of the ward entity.
        /// </summary>
        public string Version { get; set; }

        #endregion

    }
}
