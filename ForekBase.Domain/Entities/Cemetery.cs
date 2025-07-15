// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Created By:      IF Oliphant (on IFOliphantPC)
// Created Date:    15/12/2025 14:13 PM
// Purpose:         Defines the Cemetery Class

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
    [Table("Cemetery", Schema = "VillageBurial")]
    public class Cemetery : IEntity
    {
        public Guid Id { get; set; }

        /// <summary>
        /// Name of the cemetery.
        /// </summary>
        public string Name { get; set; }

        /// <summary>
        /// Location or physical address description of the cemetery.
        /// </summary>
        public string LocationDescription { get; set; }

        /// <summary>
        /// Size of the cemetery in square meters.
        /// </summary>
        public decimal SizeSqMeters { get; set; }

        /// <summary>
        /// Number of plots currently allocated or occupied.
        /// </summary>
        public int PlotsAllocated { get; set; }

        /// <summary>
        /// Type of cemetery: Public, Private, Tribal, Faith-based, etc.
        /// </summary>
        public eCemeteryType CemeteryType { get; set; }

        /// <summary>
        /// Date the cemetery was established or registered.
        /// </summary>
        public DateTime EstablishedDate { get; set; }

        /// <summary>
        /// Indicates if cemetery has been registered with the local authority.
        /// </summary>
        public bool IsRegisteredWithMunicipality { get; set; }

        /// <summary>
        /// Contact person or manager responsible for the cemetery.
        /// </summary>
        public string ContactPerson { get; set; }

        /// <summary>
        /// Contact number for the cemetery.
        /// </summary>
        public string ContactNumber { get; set; }

        /// <summary>
        /// Any fees required for burial allocation.
        /// </summary>
        public decimal? BurialFee { get; set; }

        /// <summary>
        /// Remarks or additional notes.
        /// </summary>
        public string Remarks { get; set; }

        /// <summary>
        /// Indicates whether the cemetery is currently active and accepting burials.
        /// </summary>
        public bool IsActive { get; set; }

        /// <summary>
        /// Total capacity of burial plots.
        /// </summary>
        public int TotalCapacity { get; set; }

        /// <summary>
        /// Village Id.
        /// </summary>
        public Guid VillageId { get; set; }

        /// <summary>
        /// Navigation property.
        /// </summary>
        public Village Village { get; set; }
        public ICollection<BurialSite> BurialSites { get; set; }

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
        /// The version identifier for tracking changes or updates to the village record.
        /// </summary>
        public string Version { get; set; } = "1.0.0";
        #endregion
    }
}
