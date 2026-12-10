// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Created By:      IF Oliphant (on IFOliphantPC)
// Created Date:    15/Jul/2025 22:42 PM
// Purpose:         Defines the CulturalEvent Class

#region Usings
using ForekBase.Domain.Entities.Common;
using ForekBase.Domain.Entities.Enums;
using System;
using System.ComponentModel.DataAnnotations.Schema;
#endregion

namespace ForekBase.Domain.Entities.Events
{
    /// <summary>
    /// Represents a cultural or traditional event organized within a village or tribe.
    /// </summary>
    [Table("CulturalEvents", Schema = "Events")]
    public class CulturalEvent : IEntity
    {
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
        /// The kind of ceremony this is.
        /// </summary>
        /// <remarks>
        /// This was <c>eCulturalCeremonyType</c>, an enum of sixteen members that could only be
        /// added to by deploying a new build - and whose ordinals the stored rows held, so it
        /// could not be reordered either. It is a row in <see cref="CulturalCeremonyType"/> now,
        /// seeded from a standard list and extended or retired by each council, because the
        /// ceremonies a council in QwaQwa holds are not the ceremonies one in Venda holds.
        /// </remarks>
        public Guid CeremonyTypeId { get; set; }

        /// <summary>
        /// Target audience for this event (e.g., Elders, Youth, Women, Whole Village).
        /// </summary>
        public eTargetAudience Audience { get; set; }

        /// <summary>
        /// The current status of the event (e.g., Scheduled, Completed, Cancelled).
        /// </summary>
        public eEventStatus Status { get; set; }

        /// <summary>
        /// Optional URL or path to related resources (e.g., event poster, dress code document).
        /// </summary>
        public string? ResourceLink { get; set; }

        /// <summary>
        /// The headsman organising the event and answerable for it.
        /// </summary>
        public Guid HeadsmanId { get; set; }

        /// <summary>
        /// The municipal ward the event falls in, where one is recorded. Municipal wards cross
        /// council boundaries, so this is a locating detail and never the event's council.
        /// </summary>
        public Guid? WardId { get; set; }

        /// <summary>
        /// The village the event is held in. Required.
        /// </summary>
        /// <remarks>
        /// This was optional, and an event with no village had no council either, so every
        /// council saw every other council's ceremonies. It is required now because an event
        /// is held somewhere: a ceremony is announced to the people of a place, and a row that
        /// names no place cannot be announced to anyone. The council below is derived from it.
        /// </remarks>
        public Guid VillageId { get; set; }

        /// <summary>
        /// The traditional council the event belongs to, derived from <see cref="VillageId"/>.
        /// </summary>
        /// <remarks>
        /// Denormalised so that the council query filter has something on the row itself to
        /// read, and stamped centrally by <c>ApplicationDbContext.StampCouncilFromOwner</c> -
        /// never by a caller. A form that could assert this could put one council's ceremony
        /// in another council's register.
        /// </remarks>
        public Guid TraditionalCouncilId { get; set; }

        /// <summary>
        /// Gets or sets any additional notes or comments about the event.
        /// </summary>
        public string Notes { get; set; }

        /// <summary>
        /// Gets or sets the cultural significance level of the event (e.g., High, Medium, Low).
        /// </summary>
        public eCulturalSignificance Significance { get; set; }

        #region Nav Properties
        public Headsman Headsman { get; set; }
        public Ward Ward { get; set; }
        public Village Village { get; set; }

        /// <summary>The kind of ceremony this is.</summary>
        public CulturalCeremonyType CeremonyType { get; set; }
        #endregion

        #region IEntity

        /// <summary>
        /// The unique identifier (PK)
        /// </summary>
        public Guid Id { get; set;} = Guid.NewGuid();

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
