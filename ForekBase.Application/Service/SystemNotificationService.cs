// <copyright file="NotificationService.cs" company="Forek ICT Services">
//     Copyright © Forek ICT Services.
// </copyright>
// Created By:      Itumeleng Oliphant - (on DESKTOP-72504AI)
// Created Date:    30/06/2025 01:43 AM
// Purpose:         Defines the NotificationService.

#region Usings
using ForekBase.Application.Common.Interfaces;
using ForekBase.Application.Events;
using ForekBase.Application.Service.Alerts;
using ForekBase.Domain.Entities.Alerts;
using Microsoft.Extensions.Logging;
using System;
using System.Globalization;
using System.Threading.Tasks;
#endregion

namespace ForekBase.Application.Service
{
    /// <summary>
    /// A service responsible for creating system notifications in response to domain events.
    /// </summary>
    public class SystemNotificationService : IDisposable
    {
        #region Usings
        private readonly IUnitOfWork _unitOfWork;
        private readonly IEventBus _eventBus;
        private readonly ILogger<SystemNotificationService>? _logger;
        private bool _disposed;
        #endregion

        /// <summary>
        /// Initializes a new instance of the <see cref="SystemNotificationService"/> class.
        /// </summary>
        /// <param name="unitOfWork">The unit of work for database operations. Must not be null.</param>
        /// <param name="eventBus">The event bus for subscribing to domain events. Must not be null.</param>
        /// <param name="logger">Optional logger for error and diagnostic logging.</param>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="unitOfWork"/> or <paramref name="eventBus"/> is null.</exception>
        public SystemNotificationService(IUnitOfWork unitOfWork, IEventBus eventBus, ILogger<SystemNotificationService>? logger = null)
        {
            _unitOfWork = unitOfWork ?? throw new ArgumentNullException(nameof(unitOfWork));
            _eventBus = eventBus ?? throw new ArgumentNullException(nameof(eventBus));
            _logger = logger;

            _eventBus.Subscribe<LevyPaidEvent>(OnLevyPaidAsync);
            _eventBus.Subscribe<LandAssignedEvent>(OnPlotAssignedAsync);
        }

        /// <summary>
        /// Handles the <see cref="LevyPaidEvent"/> by creating a notification asynchronously.
        /// </summary>
        /// <param name="event">The levy paid event. Must not be null.</param>
        /// <returns>A task that represents the asynchronous operation.</returns>
        private async Task OnLevyPaidAsync(LevyPaidEvent @event)
        {
            try
            {
                var message = string.Format(CultureInfo.InvariantCulture,
                    "A levy payment of {0:C2} has been recorded.", @event.Amount);
                await CreateNotificationAsync(@event.MemberId, "Levy Payment", message).ConfigureAwait(false);

                _logger?.LogInformation("Notification created for MemberId={MemberId}, Amount={Amount}",
                    @event.MemberId, @event.Amount);
            }
            catch (Exception ex)
            {
                _logger?.LogError(ex, "Failed to create notification for LevyPaidEvent, MemberId={MemberId}",
                    @event.MemberId);
                throw;
            }
        }

        /// <summary>
        /// Handles the <see cref="LandAssignedEvent"/> by creating a notification asynchronously.
        /// </summary>
        /// <param name="event">The Plot Transaction event. Must not be null.</param>
        /// <returns>A task that represents the asynchronous operation.</returns>
        private async Task OnPlotAssignedAsync(LandAssignedEvent @event)
        {
            try
            {
                var message = string.Format(CultureInfo.InvariantCulture,
                    "A plot assignment has been recorded.", @event.PlotNumber);
                await CreateNotificationAsync(@event.MemberId, "Levy Payment", message).ConfigureAwait(false);

                _logger?.LogInformation("Plot asignment created for MemberId={MemberId}, Plot={PlotNumber}",
                    @event.MemberId, @event.PlotNumber);
            }
            catch (Exception ex)
            {
                _logger?.LogError(ex, "Failed to create notification for LandAssignedEvent, MemberId={MemberId}",
                    @event.MemberId);
                throw;
            }
        }


        //private void OnJobAssigned(JobAssignedEvent e)
        //{
        //    CreateNotification(e.MemberId, "Job Assignment",
        //        $"You have been assigned the job opportunity: {e.JobTitle}.");
        //}

        /// <summary>
        /// Creates a notification and saves it using the unit of work.
        /// </summary>
        /// <param name="memberId">The ID of the member to notify.</param>
        /// <param name="title">The title of the notification.</param>
        /// <param name="message">The message content of the notification.</param>
        /// <returns>A task that represents the asynchronous operation.</returns>
        /// <exception cref="ArgumentException">Thrown when <paramref name="memberId"/> is empty or <paramref name="title"/> or <paramref name="message"/> is null or empty.</exception>
        private async Task CreateNotificationAsync(Guid memberId, string title, string message)
        {
            if (memberId == Guid.Empty)
            {
                throw new ArgumentException("MemberId cannot be empty.", nameof(memberId));
            }
            if (string.IsNullOrWhiteSpace(title))
            {
                throw new ArgumentException("Title cannot be null or empty.", nameof(title));
            }
            if (string.IsNullOrWhiteSpace(message))
            {
                throw new ArgumentException("Message cannot be null or empty.", nameof(message));
            }

            var notification = new SystemNotification
            {
                MemberId = memberId,
                Title = title,
                Message = message,
                CreatedAt = DateTime.UtcNow,
                Id = Guid.NewGuid(), //not sure
                IsRead = true //not sure
            };

            //await _unitOfWork.Notifications.AddAsync(notification).ConfigureAwait(false);
            //await _unitOfWork.CommitAsync().ConfigureAwait(false);
        }

        /// <summary>
        /// Disposes the service, unsubscribing from events and cleaning up resources.
        /// </summary>
        public void Dispose()
        {
            if (!_disposed)
            {
                _eventBus.Unsubscribe<LevyPaidEvent>(OnLevyPaidAsync);
                _eventBus.Unsubscribe<LandAssignedEvent>(OnPlotAssignedAsync);

                (_unitOfWork as IDisposable)?.Dispose();
                _disposed = true;
            }
        }
    }
}
