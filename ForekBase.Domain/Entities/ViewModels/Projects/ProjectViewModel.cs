// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Created By:      IF Oliphant (on IFOliphantPC)
// Created Date:    03/Jun/2025 23:57 PM
// Purpose:         Defines the ProjectViewModel.

#region Usings
using ForekBase.Domain.Entities.Enums;
using System;
using System.Collections.Generic;
#endregion

namespace ForekBase.Domain.Entities.ViewModels.Projects
{
    /// <summary>
    /// Represents a development project taking place within the village.
    /// </summary>
    public record ProjectViewModel
    {
        /// <summary>
        /// Gets or sets the unique identifier for the project.
        /// </summary>
        public Guid Id { get; set; }

        /// <summary>
        /// Gets or sets the name/title of the project.
        /// </summary>
        public string Name { get; set; }

        /// <summary>
        /// Gets or sets a detailed description of the project.
        /// </summary>
        public string Description { get; set; }

        /// <summary>
        /// Gets or sets the name of the implementing organization or department.
        /// </summary>
        public string ImplementingAgency { get; set; }

        /// <summary>
        /// Gets or sets the name of the village where the project is being implemented.
        /// </summary>
        public Guid VillageId { get; set; }
        public Entities.Village Village { get; set; }

        /// <summary>
        /// Gets or sets the total budget allocated for the project.
        /// </summary>
        public decimal Budget { get; set; }

        /// <summary>
        /// Gets or sets the list of opportunities created by the project.
        /// </summary>
        public List<Opportunity> Opportunities { get; set; } = new List<Opportunity>();

        /// <summary>
        /// Gets or sets the date the project is scheduled to start.
        /// </summary>
        public DateTime StartDate { get; set; }

        /// <summary>
        /// Gets or sets the expected completion date of the project.
        /// </summary>
        public DateTime EndDate { get; set; }

        /// <summary>
        /// Gets or sets the current status of the project (e.g. Planned, In Progress, Completed, Cancelled).
        /// </summary>
        public eProjectStatus Status { get; set; }

        /// <summary>
        /// Gets or sets the number of employment opportunities created by the project.
        /// </summary>
        public int OpportunitiesCreated { get; set; }
        public string ProjectManager { get; set; }
        public string ProjectManagerCellphone { get; set; }

        /// <summary>
        /// Indicates whether the project is employing a subcontractor.
        /// </summary>
        public bool IsSubContracting { get; set; }

        /// <summary>
        /// Indicates whether the project is directly employing people.
        /// </summary>
        public bool IsDirectlyEmploying { get; set; }

        /// <summary>
        /// Gets or sets the list of service providers (subcontractors or partners) involved in the project.
        /// </summary>
        public List<ServiceProviders> ServiceProviders { get; set; } = new List<ServiceProviders>();

    }
}
