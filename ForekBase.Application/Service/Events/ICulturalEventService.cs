// <copyright file="ICulturalEventService.cs" company="Forek ICT Services">
//     Copyright © Forek ICT Services.
// </copyright>
// Created By:      Itumeleng Oliphant - (on DESKTOP-72504AI)
// Created Date:    16/07/2025 15:40 PM
// Purpose:         Defines the ICulturalEventService interface

#region Usings
using ForekBase.Domain.Entities.Common;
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
    /// Defines the contract for cultural-events business logic operations.
    /// </summary>
    public interface ICulturalEventService
    {
        /// <summary>
        /// Adds a new CulturalEvent asynchronously.
        /// </summary>
        /// <param name="culturalEventViewModel">The CulturalEvent view model containing CulturalEvent details to add.</param>
        /// <returns>
        /// A <see cref="ValidationResponse"/> indicating the result of the operation, including any validation errors.
        /// </returns>
        Task<ValidationResponse> AddCulturalEventAsync(CulturalEventViewModel culturalEventViewModel);

        /// <summary>
        /// Updates an existing CulturalEvent asynchronously.
        /// </summary>
        /// <param name="culturalEventViewModel">The CulturalEvent view model containing updated CulturalEvent details.</param>
        /// <returns>
        /// A <see cref="ValidationResponse"/> indicating the result of the operation, including any validation errors.
        /// </returns>
        Task<ValidationResponse> UpdateCulturalEventAsync(CulturalEventViewModel culturalEventViewModel, EventPartialViewModel eventPartial);

        /// <summary>
        /// Deletes an existing CulturalEvent asynchronously.
        /// </summary>
        /// <param name="culturalEventViewModel">The CulturalEvent view model representing the CulturalEvent to delete.</param>
        /// <returns>
        /// A <see cref="ValidationResponse"/> indicating the result of the operation, including any validation errors.
        /// </returns>
        Task<ValidationResponse> DeleteCulturalEventAsync(CulturalEventViewModel culturalEventViewModel);

        /// <summary>
        /// Retrieves all CulturalEvents asynchronously.
        /// </summary>
        /// <returns>
        /// A task that represents the asynchronous operation. The task result contains a collection of <see cref="CulturalEventViewModel"/>.
        /// </returns>
        Task<IEnumerable<CulturalEventViewModel>> GetAllCulturalEventsAsync();

        /// <summary>
        /// Retrieves a specific CulturalEvent by its unique identifier asynchronously.
        /// </summary>
        /// <param name="Id">The unique identifier of the CulturalEvent.</param>
        /// <returns>
        /// A task that represents the asynchronous operation. The task result contains the matching <see cref="CulturalEventViewModel"/>, if found.
        /// </returns>
        Task<CulturalEventViewModel> GetCulturalEventByIdAsync(Guid Id);

        /// <summary>
        /// Retrieves a simplified list of cultural events for dropdown usage.
        /// </summary>
        Task<IEnumerable<SelectViewModel>> GetCulturalEventsForSelectAsync(CancellationToken cancellationToken = default);
    }
}
