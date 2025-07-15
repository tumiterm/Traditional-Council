// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Created By:      IF Oliphant (on IFOliphantPC)
// Created Date:    09/Jun/2025 13:04 PM
// Purpose:         Defines the ProjectSubcontractorViewModel.

#region Usings
using System;
using System.Collections.Generic;
#endregion

namespace ForekBase.Domain.Entities.ViewModels.Projects
{
    /// <summary>
    /// Represents a subcontractor assigned to a specific project.
    /// </summary>
    public record ProjectSubcontractorViewModel
    {
        /// <summary>
        /// Gets or sets the unique identifier for the subcontractor entry.
        /// </summary>
        public Guid Id { get; set; }

        /// <summary>
        /// Gets or sets the identifier of the associated project.
        /// </summary>
        public Guid ProjectId { get; set; }

        /// <summary>
        /// Gets or sets the project associated with this subcontractor.
        /// </summary>
        public Project Project { get; set; }

        /// <summary>
        /// Gets or sets the identifier of the service provider assigned as a subcontractor.
        /// </summary>
        public Guid ServiceProviderId { get; set; }

        /// <summary>
        /// Gets or sets the service provider entity linked to this subcontractor record.
        /// </summary>
        public ServiceProviders ServiceProvider { get; set; }

        /// <summary>
        /// Gets or sets the type of work the subcontractor will be performing.
        /// </summary>
        public string TypeOfWork { get; set; }

        /// <summary>
        /// Gets or sets the number of people required for the subcontracted work.
        /// </summary>
        public int NumberOfPeopleToHire { get; set; }

        /// <summary>
        /// Gets or sets the collection of opportunities associated with this subcontractor.
        /// </summary>
        public ICollection<Opportunity> Opportunity { get; set; }
    }
}
