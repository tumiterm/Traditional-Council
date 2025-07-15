// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Created By:      IF Oliphant (on IFOliphantPC)
// Created Date:    04/Jun/2025 00:09 PM
// Purpose:         Defines the OpportunityViewModel

#region Usings
using ForekBase.Domain.Entities.Enums;
using System;
#endregion

namespace ForekBase.Domain.Entities.ViewModels.Projects
{
    /// <summary>
    /// Represents an opportunity (e.g., internship, bursary, job) created as part of a village project.
    /// </summary>
    public record OpportunityViewModel
    {
        /// <summary>
        /// Gets or sets the unique identifier for the opportunity.
        /// </summary>
        public Guid Id { get; set; }

        /// <summary>
        /// Gets or sets the title or name of the opportunity.
        /// </summary>
        public string Name { get; set; }

        /// <summary>
        /// Gets or sets a detailed description of the opportunity.
        /// </summary>
        public string Description { get; set; }

        /// <summary>
        /// Gets or sets the type of opportunity (e.g., Internship, Bursary, Employment).
        /// </summary>
        public eOpportunityType Type { get; set; }

        /// <summary>
        /// Gets or sets the total number of available slots for this opportunity.
        /// </summary>
        public int AvailableSlots { get; set; }

        /// <summary>
        /// Gets or sets the application deadline for the opportunity.
        /// </summary>
        public DateTime Deadline { get; set; }

        /// <summary>
        /// Gets or sets the ID of the associated project.
        /// </summary>
        public Guid ProjectId { get; set; }

        /// <summary>
        /// Gets or sets the associated project.
        /// </summary>
        public Project Project { get; set; }

        /// <summary>
        /// Gets or sets the start date of the associated project.
        /// </summary>
        public DateTime StartDate { get; set; }

        /// <summary>
        /// Gets or sets the end date of the associated project.
        /// </summary>
        public DateTime EndDate { get; set; }

        /// <summary>
        /// Gets or sets the duration of the associated project.
        /// </summary>
        public int Duration { get; set; }

        /// <summary>
        /// Gets or sets the ID of the associated project subcontractor (optionally).
        /// </summary>
        public Guid? ProjectSubcontractorId { get; set; }

        /// <summary>
        /// Gets or sets the project subcontractor.
        /// </summary>
        public ProjectSubcontractor ProjectSubContractor { get; set; }
    }
}
