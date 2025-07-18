// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Created By:      IF Oliphant (on IFOliphantPC)
// Created Date:    16/Jul/2025 15:36 PM
// Purpose:         Defines the CulturalEventViewModel DTO

#region Usings
using ForekBase.Domain.Entities.Enums;
using System;
using System.Collections.Generic;
#endregion

namespace ForekBase.Domain.Entities.ViewModels.Events
{
    public record CulturalEventViewModel
    {
        /// <summary>
        /// The unique identifier (PK)
        /// </summary>
        public Guid Id { get; set; } = Guid.NewGuid();

        /// <summary>
        /// The title or name of the cultural event. Example: "Mkhehlo Ceremony", "Memelo".
        /// </summary>
        public string Name { get; set; }

        /// <summary>
        /// A detailed description of the event, including purpose, customs, or traditional significance.
        /// </summary>
        public string Description { get; set; }

        /// <summary>
        /// The scheduled date and time when the event is expected to start.
        /// </summary>
        public DateTime StartDate { get; set; }

        /// <summary>
        /// The expected end date and time for the event.
        /// </summary>
        public DateTime? EndDate { get; set; }

        /// <summary>
        /// The name of the tribe associated with this cultural event.
        /// </summary>
        public eTribes TribeName { get; set; }

        /// <summary>
        /// The type/category of the cultural ceremony (e.g., Initiation, Wedding, Ancestral Ritual).
        /// </summary>
        public eCulturalCeremonyType CeremonyType { get; set; }

        /// <summary>
        /// Target audience for this event (e.g., Elders, Youth, Women, Whole Village).
        /// </summary>
        public eTargetAudience Audience { get; set; }

        /// <summary>
        /// Indicates if notifications should be sent to registered members or the community.
        /// </summary>
        public bool NotifyParticipants { get; set; }

        /// <summary>
        /// The current status of the event (e.g., Scheduled, Completed, Cancelled).
        /// </summary>
        public eEventStatus Status { get; set; }

        /// <summary>
        /// Indicates if attendance should be recorded for this event.
        /// </summary>
        public bool RequiresAttendanceTracking { get; set; }

        /// <summary>
        /// Optional URL or path to related resources (e.g., event poster, dress code document).
        /// </summary>
        public string? ResourceLink { get; set; }

        ///// <summary>
        ///// Gets or sets the contact person or organizer for the event.
        ///// </summary>
        public Guid HeadsmanId { get; set; }

        /// <summary>
        /// Gets or sets any additional notes or comments about the event.
        /// </summary>
        public string Notes { get; set; }

        /// <summary>
        /// Gets or sets the cultural significance level of the event (e.g., High, Medium, Low).
        /// </summary>
        public eCulturalSignificance Significance { get; set; }
        public Guid? WardId { get; set; }
        public Guid? VillageId { get; set; }

        #region Nav Properties
        public Headsman Headsman { get; set; }
        public Ward Ward { get; set; }
        public Entities.Village Village { get; set; }
        #endregion
    }
}
