// <copyright file="DomainEvent.cs" company="Forek ICT Services">
//     Copyright © Forek ICT Services.
// </copyright>
// Created By:      Itumeleng Oliphant - (on DESKTOP-72504AI)
// Created Date:    01/Sep/2025 10:02 AM
// Purpose:         Defines the DomainEvent.

using System;
namespace ForekBase.Domain.Entities
{
    /// <summary>
    /// Define the DomainEvent base class (as in the refactored InMemoryEventBus)
    /// </summary>
    public class DomainEvent
    {
        public DateTime OccurredOn { get; private set; } = DateTime.UtcNow;
    }
}
