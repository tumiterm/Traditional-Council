// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Created By:      IF Oliphant (on IFOliphantPC)
// Created Date:    03/12/2025 09:13 PM
// Purpose:         Defines the ChiefViewModel Class


#region Usings
using ForekBase.Domain.Entities.Enums;
using System;
using System.Collections.Generic;
using System.Linq;
#endregion

namespace ForekBase.Domain.Entities.ViewModels
{
    /// <summary>
    /// Represents a village senior traditional leader.
    /// </summary>
    public record ChiefViewModel
    {
        /// <summary>
        /// Gets or sets the Primary Key.
        /// </summary>
        public Guid Id { get; set; }

        /// <summary>
        /// Gets or sets the Title of the Chief.
        /// </summary>
        public eTitle Title { get; set; }

        /// <summary>
        /// Gets or sets the name of the Chief.
        /// </summary>
        public string Name { get; set; }

        /// <summary>
        /// Gets or sets the LastName of the Chief.
        /// </summary>
        public string LastName { get; set; }

        /// <summary>
        /// Gets or sets the IDNumber of the Chief.
        /// </summary>
        public string IDNumber { get; set; }

        /// <summary>
        /// Gets or sets the Gender of the Chief.
        /// </summary>
        public eGender Gender { get; set; }

        /// <summary>
        /// Gets or sets the Tribe of the Chief.
        /// </summary>
        public eTribes Tribe { get; set; }

        public DateTime InstalledDate { get; set; }
        public bool IsGovernmentRecognized { get; set; }
        public DateTime? RecognitionDate { get; set; }
        public string ClanName { get; set; }
        public string Lineage { get; set; }
        public eAppointmentStatus AppointmentStatus { get; set; }

        public Guid TribalAuthorityId { get; set; }
        public TraditionalCouncil TraditionalCouncil { get; set; }
        public List<Headsman> Headmen { get; set; } = new();

        /// <summary>
        /// Gets the biography of the Traditional Leader.
        /// </summary>
        public string Biography { get; set; }
    }
}
