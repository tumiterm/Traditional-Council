// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Created By:      IF Oliphant (on IFOliphantPC)
// Created Date:    19/Jul/2025 03:21 AM
// Purpose:         Defines the EventPartialViewModel Class

#region Usings
using ForekBase.Domain.Entities.Enums;
using System;
#endregion

namespace ForekBase.Domain.Entities.ViewModels.Events
{
    /// <summary>
    /// Represents a simplified view model for an event, used for partial displays such as summaries or lists.
    /// </summary>
    public record EventPartialViewModel
    {
        /// <summary>
        /// Gets or sets the Primary Key
        /// </summary>
        public Guid Id { get; set; }

        /// <summary>
        /// Gets or sets the current status of the event (e.g., Scheduled, Cancelled, Postponed).
        /// </summary>
        public eEventStatus Status { get; set; }

        /// <summary>
        /// Gets or sets the name or title of the event.
        /// </summary>
        public string Name { get; set; }

        /// <summary>
        /// Gets or sets a brief description providing details about the event.
        /// </summary>
        public string Description { get; set; }

        /// <summary>
        /// Gets or sets a link to a resource related to the event, such as a registration page or external site.
        /// </summary>
        public string ResourceLink { get; set; }

        /// <summary>
        /// Gets or sets the start date and time of the event.
        /// </summary>
        public DateTime StartDate { get; set; }

        /// <summary>
        /// Gets or sets the end date and time of the event, if applicable. Null if the event duration is unknown or not applicable.
        /// </summary>
        public DateTime? EndDate { get; set; }
        public DateTime ModifiedOn { get; set; } = DateTime.UtcNow;
        public string Modifiedby { get; } = "System";
    }

}
