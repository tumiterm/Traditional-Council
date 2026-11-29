// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Created By:      IF Oliphant (on IFOliphantPC)
// Created Date:    18/Jun/2025 20:18 PM
// Purpose:         Defines the BurialCertificateViewModel DTO.

using System;

namespace ForekBase.Domain.Entities.ViewModels
{
    /// <summary>
    /// Represents the data required for generating a burial certificate.
    /// </summary>
    public record BurialCertificateViewModel
    {
        /// <summary>
        /// Gets or sets the full name of the deceased person.
        /// </summary>
        public string DeceasedName { get; set; }

        /// <summary>
        /// Gets or sets the identification number of the deceased.
        /// </summary>
        public string IDNumber { get; set; }

        /// <summary>
        /// Gets or sets the date on which the person passed away.
        /// </summary>
        public DateTime DateOfDeath { get; set; }

        /// <summary>
        /// Gets or sets the date on which the burial is scheduled or occurred.
        /// </summary>
        public DateTime BurialDate { get; set; }

        /// <summary>
        /// Gets or sets the name of the cemetery where the burial takes place.
        /// </summary>
        public string CemeteryName { get; set; }

        /// <summary>
        /// Gets or sets the plot number within the cemetery.
        /// </summary>
        public string PlotNumber { get; set; }

        /// <summary>
        /// Gets or sets the type of burial (e.g., traditional, cremation, etc.).
        /// </summary>
        public string BurialType { get; set; }

        /// <summary>
        /// Where the burial took place - cemetery, home, private farm or other. Shown in place
        /// of the cemetery and plot lines for a burial that did not use a cemetery plot.
        /// </summary>
        public string BurialPreference { get; set; }

        /// <summary>
        /// Gets or sets the name of the funeral service provider handling the burial.
        /// </summary>
        public string FuneralServiceProvider { get; set; }

        /// <summary>
        /// Gets or sets the name of the tribal authority associated with the burial.
        /// </summary>
        public string TribalAuthority { get; set; }

        /// <summary>
        /// Gets or sets the file path or URL of the tribal authority's logo.
        /// </summary>
        public string TribalLogo { get; set; }

        /// <summary>
        /// Gets or sets the file path or URL of the municipality's logo.
        /// </summary>
        public string MunicipalityLogo { get; set; }

        /// <summary>
        /// Gets or sets the village name.
        /// </summary>
        public string VillageName { get; set; }
    }

}
