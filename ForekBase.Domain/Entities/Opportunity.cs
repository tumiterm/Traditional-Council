// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Created By:      IF Oliphant (on IFOliphantPC)
// Created Date:    06/12/2024 21:33 PM
// Purpose:         Defines the Opportunity Class

#region Usings
using ForekBase.Domain.Entities.Common;
using ForekBase.Domain.Entities.Enums;
using System;
#endregion

namespace ForekBase.Domain.Entities
{
    /// <summary>
    /// Represents an opportunity (e.g., internship, bursary, job) created as part of a village project.
    /// </summary>
    public class Opportunity : IEntity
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
        /// Indicates whether the village record is currently active.
        /// </summary>
        public bool IsActive { get; set; } = true;

        /// <summary>
        /// The version identifier for tracking changes or updates to the village record.
        /// </summary>
        public string Version { get; set; } = "1.0.0";
        #endregion
    }
}
