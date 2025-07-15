// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Created By:      IF Oliphant (on IFOliphantPC)
// Created Date:    15/12/2025 14:13 PM
// Purpose:         Defines the Cemetery DTO Class

#region Usings
using ForekBase.Domain.Entities.Enums;
using System;
using System.Collections.Generic;
#endregion

namespace ForekBase.Domain.Entities.ViewModels
{
    /// <summary>
    /// Defines the Cemetery DTO Class
    /// </summary>
    public record CemeteryViewModel
    {
        public Guid Id { get; set; }

        /// <summary>
        /// Name of the cemetery.
        /// </summary>
        public string Name { get; set; }

        public bool IsActive { get; set; } = true;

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
        public Entities.Village Village { get; set; }
        public ICollection<BurialSite> BurialSites { get; set; }
    }
}
