// <copyright file="InMemoryEventBus.cs" company="Forek ICT Services">
//     Copyright © Forek ICT Services.
// </copyright>
// Created By:      Itumeleng Oliphant - (on DESKTOP-72504AI)
// Created Date:    01/Sept/2025 09:44 AM
// Purpose:         Defines the InMemoryEventBus.

#region Usings
using ForekBase.Domain.Entities;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
#endregion

namespace ForekBase.Application.Service.Alerts
{
    /// <summary>
    /// An in-memory implementation of the event bus for publishing and subscribing to domain events.
    /// This class is thread-safe and supports both synchronous and asynchronous event handlers.
    /// </summary>
    public class InMemoryEventBus : IEventBus
    {
        private readonly ConcurrentDictionary<Type, List<object>> _handlers = new();
        private readonly ILogger<InMemoryEventBus>? _logger;

        /// <summary>
        /// Initializes a new instance of the <see cref="InMemoryEventBus"/> class.
        /// </summary>
        /// <param name="logger">Optional logger for error and diagnostic logging.</param>
        public InMemoryEventBus(ILogger<InMemoryEventBus>? logger = null)
        {
            _logger = logger;
        }
        /// <summary>
        /// Publishes a domain event to all subscribed handlers asynchronously.
        /// </summary>
        /// <typeparam name="T">The type of the domain event, which must inherit from <see cref="DomainEvent"/>.</typeparam>
        /// <param name="event">The domain event to publish. Must not be null.</param>
        /// <returns>A task that represents the asynchronous operation.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="event"/> is null.</exception>
        public async Task PublishAsync<T>(T @event) where T : DomainEvent
        {
            if (@event == null)
            {
                throw new ArgumentNullException(nameof(@event));
            }

            var eventType = typeof(T);
            if (_handlers.TryGetValue(eventType, out var handlers))
            {
                foreach (var handler in handlers)
                {
                    try
                    {
                        switch (handler)
                        {
                            case Action<T> syncHandler:
                                syncHandler(@event);
                                break;
                            case Func<T, Task> asyncHandler:
                                await asyncHandler(@event).ConfigureAwait(false);
                                break;
                        }
                    }
                    catch (Exception ex)
                    {
                        _logger?.LogError(ex, "Error executing handler for event type {EventType}.", eventType.Name);
                    }
                }
            }
        }

        /// <summary>
        /// Subscribes a handler to a specific domain event type.
        /// </summary>
        /// <typeparam name="T">The type of the domain event, which must inherit from <see cref="DomainEvent"/>.</typeparam>
        /// <param name="handler">The synchronous handler to invoke when the event is published. Must not be null.</param>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="handler"/> is null.</exception>
        public void Subscribe<T>(Action<T> handler) where T : DomainEvent
        {
            if (handler == null)
            {
                throw new ArgumentNullException(nameof(handler));
            }

            var eventType = typeof(T);
            _handlers.AddOrUpdate(
                eventType,
                new List<object> { handler },
                (key, list) =>
                {
                    list.Add(handler);
                    return list;
                });
        }

        /// <summary>
        /// Subscribes an asynchronous handler to a specific domain event type.
        /// </summary>
        /// <typeparam name="T">The type of the domain event, which must inherit from <see cref="DomainEvent"/>.</typeparam>
        /// <param name="handler">The asynchronous handler to invoke when the event is published. Must not be null.</param>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="handler"/> is null.</exception>
        public void Subscribe<T>(Func<T, Task> handler) where T : DomainEvent
        {
            if (handler == null)
            {
                throw new ArgumentNullException(nameof(handler));
            }

            var eventType = typeof(T);
            _handlers.AddOrUpdate(
                eventType,
                new List<object> { handler },
                (key, list) =>
                {
                    list.Add(handler);
                    return list;
                });
        }

        /// <summary>
        /// Unsubscribes a handler from a specific domain event type.
        /// </summary>
        /// <typeparam name="T">The type of the domain event, which must inherit from <see cref="DomainEvent"/>.</typeparam>
        /// <param name="handler">The synchronous handler to unsubscribe. Must not be null.</param>
        /// <returns>True if the handler was successfully unsubscribed; otherwise, false.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="handler"/> is null.</exception>
        public bool Unsubscribe<T>(Action<T> handler) where T : DomainEvent
        {
            if (handler == null)
            {
                throw new ArgumentNullException(nameof(handler));
            }

            var eventType = typeof(T);
            if (_handlers.TryGetValue(eventType, out var handlers))
            {
                var result = handlers.Remove(handler);
                if (handlers.Count == 0)
                {
                    _handlers.TryRemove(eventType, out _);
                }
                return result;
            }
            return false;
        }

        /// <summary>
        /// Unsubscribes an asynchronous handler from a specific domain event type.
        /// </summary>
        /// <typeparam name="T">The type of the domain event, which must inherit from <see cref="DomainEvent"/>.</typeparam>
        /// <param name="handler">The asynchronous handler to unsubscribe. Must not be null.</param>
        /// <returns>True if the handler was successfully unsubscribed; otherwise, false.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="handler"/> is null.</exception>
        public bool Unsubscribe<T>(Func<T, Task> handler) where T : DomainEvent
        {
            if (handler == null)
            {
                throw new ArgumentNullException(nameof(handler));
            }

            var eventType = typeof(T);
            if (_handlers.TryGetValue(eventType, out var handlers))
            {
                var result = handlers.Remove(handler);
                if (handlers.Count == 0)
                {
                    _handlers.TryRemove(eventType, out _);
                }
                return result;
            }
            return false;
        }
    }
}

