// <copyright file="ICulturalEventService.cs" company="Forek ICT Services">
//     Copyright © Forek ICT Services.
// </copyright>
// Created By:      Itumeleng Oliphant - (on DESKTOP-72504AI)
// Created Date:    16/Jul/2025 15:40 PM
// Purpose:         Defines the ICulturalEventService.

#region Usings
using ForekBase.Domain.Entities.Common;
using ForekBase.Domain.Entities.Enums;
using ForekBase.Domain.Entities.ViewModels;
using ForekBase.Domain.Entities.ViewModels.Events;
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
#endregion

namespace ForekBase.Application.Service.Events
{
    /// <summary>
    /// The register of cultural and traditional events a village holds.
    /// </summary>
    public interface ICulturalEventService
    {
        /// <summary>
        /// Registers a new cultural event.
        /// </summary>
        /// <param name="culturalEventViewModel">The event to register.</param>
        /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
        /// <returns>A response saying whether the event was registered.</returns>
        Task<ValidationResponse> AddCulturalEventAsync(
            CulturalEventViewModel culturalEventViewModel,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Corrects the details of an event that is already registered.
        /// </summary>
        /// <param name="culturalEventViewModel">The event, with its corrections.</param>
        /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
        /// <returns>A response saying whether the event was updated.</returns>
        /// <remarks>
        /// The event's status is not among the fields this writes. It took a second view model
        /// bound off the same form and copied a status out of it, which meant an edit moved an
        /// event between scheduled and cancelled as a side effect of correcting its notes.
        /// </remarks>
        Task<ValidationResponse> UpdateCulturalEventAsync(
            CulturalEventViewModel culturalEventViewModel,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Moves an event to another status.
        /// </summary>
        /// <param name="id">The event.</param>
        /// <param name="status">Where the event now stands.</param>
        /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
        /// <returns>A response saying whether the status was changed.</returns>
        /// <remarks>
        /// Its own operation, for the same reason the service provider's is: postponing a
        /// ceremony and correcting its description are different acts, and a screen that does
        /// them together either blanks the fields it was not given or refuses a change it
        /// should have accepted.
        /// </remarks>
        Task<ValidationResponse> SetEventStatusAsync(
            Guid id,
            eEventStatus status,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Withdraws an event from the register, and cancels it.
        /// </summary>
        /// <param name="culturalEventViewModel">The event to withdraw.</param>
        /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
        /// <returns>A response saying whether the event was withdrawn.</returns>
        Task<ValidationResponse> DeleteCulturalEventAsync(
            CulturalEventViewModel culturalEventViewModel,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Lists the events this user may see.
        /// </summary>
        /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
        /// <returns>The events, or an empty collection.</returns>
        Task<IEnumerable<CulturalEventViewModel>> GetAllCulturalEventsAsync(
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Reads one event.
        /// </summary>
        /// <param name="id">The event.</param>
        /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
        /// <returns>The event, or <see langword="null"/> when it is not one this user may see.</returns>
        Task<CulturalEventViewModel> GetCulturalEventByIdAsync(
            Guid id,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Lists the events for a selection control.
        /// </summary>
        /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
        /// <returns>The events a user may choose from.</returns>
        Task<IEnumerable<SelectViewModel>> GetCulturalEventsForSelectAsync(
            CancellationToken cancellationToken = default);
    }
}
