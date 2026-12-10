// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Created By:      IF Oliphant (on IFOliphantPC)
// Created Date:    16/Jul/2025 15:33 PM
// Purpose:         Defines the CulturalEventViewModel Class

#region Usings
using ForekBase.Domain.Entities.Enums;
using System;
#endregion

namespace ForekBase.Domain.Entities.ViewModels.Events
{
    /// <summary>
    /// What the cultural events register shows, and what its form posts.
    /// </summary>
    /// <remarks>
    /// The headsman, village and ward used to be carried here as whole entities. A record that
    /// holds an entity is a record a form can post an entity into, and with a two-way AutoMapper
    /// profile behind it that graph is written: a crafted post could reach a headsman or a
    /// village and change it while registering a ceremony. What a screen needs is the name, so
    /// the name is what it gets, and the service assigns the entity's own columns by hand.
    /// </remarks>
    public record CulturalEventViewModel
    {
        /// <summary>The event. Assigned by the service on registration.</summary>
        public Guid Id { get; set; } = Guid.NewGuid();

        /// <summary>The title of the event. Example: "Mkhehlo Ceremony", "Memelo".</summary>
        public string Name { get; set; }

        /// <summary>The purpose, customs or traditional significance of the event.</summary>
        public string Description { get; set; }

        /// <summary>When the event starts.</summary>
        public DateTime StartDate { get; set; }

        /// <summary>When the event ends, where that is known.</summary>
        public DateTime? EndDate { get; set; }

        /// <summary>The tribe the event belongs to.</summary>
        public eTribes TribeName { get; set; }

        /// <summary>The kind of ceremony, chosen from the council's own list.</summary>
        public Guid CeremonyTypeId { get; set; }

        /// <summary>
        /// The ceremony's name, for reading. Never posted back.
        /// </summary>
        /// <remarks>
        /// The register shows the ceremony's name and filters on it, and this is where it comes
        /// from. The form posts <see cref="CeremonyTypeId"/>; the service reads the name from
        /// the ceremony row itself, so a posted name cannot disagree with the row it names.
        /// </remarks>
        public string CeremonyTypeName { get; set; }

        /// <summary>Who the event is for.</summary>
        public eTargetAudience Audience { get; set; }

        /// <summary>
        /// Where the event stands. Read-only on the register's form: it is changed through its
        /// own operation, so that an edit cannot move an event's status as a side effect and a
        /// status change cannot blank the rest of the row.
        /// </summary>
        public eEventStatus Status { get; set; }

        /// <summary>A link to related material - a poster, a dress-code note.</summary>
        public string? ResourceLink { get; set; }

        /// <summary>The headsman organising the event.</summary>
        public Guid HeadsmanId { get; set; }

        /// <summary>Any additional notes about the event.</summary>
        public string Notes { get; set; }

        /// <summary>How significant the event is.</summary>
        public eCulturalSignificance Significance { get; set; }

        /// <summary>The municipal ward the event falls in, where one is recorded.</summary>
        public Guid? WardId { get; set; }

        /// <summary>
        /// The village the event is held in. Required: the council the event belongs to is
        /// derived from it, so an event with no village would belong to no council and be
        /// invisible to every confined user.
        /// </summary>
        public Guid VillageId { get; set; }

        /// <summary>The organising headsman's name, for display only.</summary>
        public string? HeadsmanName { get; set; }

        /// <summary>The village's name, for display only.</summary>
        public string? VillageName { get; set; }

        /// <summary>The municipal ward's description, for display only.</summary>
        public string? WardName { get; set; }
    }
}
