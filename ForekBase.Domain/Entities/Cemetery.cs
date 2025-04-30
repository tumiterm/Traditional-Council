using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ForekBase.Domain.Entities
{
    public class Cemetery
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
        /// Coordinates or GPS location for mapping.
        /// </summary>
        public string GpsCoordinates { get; set; }

        /// <summary>
        /// Size of the cemetery in square meters.
        /// </summary>
        public decimal SizeSqMeters { get; set; }

        /// <summary>
        /// Total number of burial plots available.
        /// </summary>
        public int TotalPlots { get; set; }

        /// <summary>
        /// Number of plots currently allocated or occupied.
        /// </summary>
        public int PlotsAllocated { get; set; }

        /// <summary>
        /// Type of cemetery: Public, Private, Tribal, Faith-based, etc.
        /// </summary>
        public string CemeteryType { get; set; }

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
        /// Traditional Council ID (if under tribal jurisdiction).
        /// </summary>
        public Guid? TraditionalCouncilId { get; set; }

        /// <summary>
        /// Navigation property (optional).
        /// </summary>
        public TraditionalCouncil? TraditionalCouncil { get; set; }
    }
}
