// <copyright file="IEventBus.cs" company="Forek ICT Services">
//     Copyright © Forek ICT Services.
// </copyright>
// Created By:      Itumeleng Oliphant - (on DESKTOP-72504AI)
// Created Date:    01/Sept/2025 09:51 AM
// Purpose:         Defines the IEventBus.

#region Usings
using ForekBase.Domain.Entities;
using System;
using System.Threading.Tasks;
#endregion

namespace ForekBase.Application.Service.Alerts
{
    /// <summary>
    /// Defines the contract for an event bus that supports publishing and subscribing to domain events.
    /// </summary>
    public interface IEventBus
    {
        /// <summary>
        /// Publishes a domain event to all subscribed handlers asynchronously.
        /// </summary>
        /// <typeparam name="T">The type of the domain event.</typeparam>
        /// <param name="event">The domain event to publish.</param>
        Task PublishAsync<T>(T @event) where T : DomainEvent;

        /// <summary>
        /// Subscribes a synchronous handler to a specific domain event type.
        /// </summary>
        /// <typeparam name="T">The type of the domain event.</typeparam>
        /// <param name="handler">The handler to invoke when the event is published.</param>
        void Subscribe<T>(Action<T> handler) where T : DomainEvent;

        /// <summary>
        /// Subscribes an asynchronous handler to a specific domain event type.
        /// </summary>
        /// <typeparam name="T">The type of the domain event.</typeparam>
        /// <param name="handler">The asynchronous handler to invoke when the event is published.</param>
        void Subscribe<T>(Func<T, Task> handler) where T : DomainEvent;

        /// <summary>
        /// Unsubscribes a synchronous handler from a specific domain event type.
        /// </summary>
        /// <typeparam name="T">The type of the domain event.</typeparam>
        /// <param name="handler">The handler to unsubscribe.</param>
        /// <returns>True if the handler was unsubscribed; otherwise, false.</returns>
        bool Unsubscribe<T>(Action<T> handler) where T : DomainEvent;

        /// <summary>
        /// Unsubscribes an asynchronous handler from a specific domain event type.
        /// </summary>
        /// <typeparam name="T">The type of the domain event.</typeparam>
        /// <param name="handler">The asynchronous handler to unsubscribe.</param>
        /// <returns>True if the handler was unsubscribed; otherwise, false.</returns>
        bool Unsubscribe<T>(Func<T, Task> handler) where T : DomainEvent;
    }
}
