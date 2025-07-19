// <copyright file="CulturalEventService.cs" company="Forek ICT Services">
//     Copyright © Forek ICT Services.
// </copyright>
// Created By:      Itumeleng Oliphant - (on DESKTOP-72504AI)
// Created Date:    16/Jul/2025 15:48 PM
// Purpose:         Defines the CulturalEventService.

#region Usings
using AutoMapper;
using ForekBase.Application.Common.GuardClauses;
using ForekBase.Application.Common.Interfaces;
using ForekBase.Application.Service.Burial;
using ForekBase.Domain.Entities;
using ForekBase.Domain.Entities.Common;
using ForekBase.Domain.Entities.Enums;
using ForekBase.Domain.Entities.Events;
using ForekBase.Domain.Entities.ViewModels;
using ForekBase.Domain.Entities.ViewModels.Events;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
#endregion

namespace ForekBase.Application.Service.Events
{
    public class CulturalEventService : ICulturalEventService
    {
        #region Private Fields
        private readonly IUnitOfWork _context;
        private readonly ILogger<CulturalEventService> _logger;
        private readonly IMapper _mapper;
        #endregion

        /// <summary>
        /// Initializes a new instance of the <see cref="CulturalEventService"/> class.
        /// </summary>
        /// <param name="context">The database context.</param>
        /// <param name="logger">The logger instance.</param>
        /// <param name="mapper">The auto mapper instance.</param>
        public CulturalEventService(IUnitOfWork context, ILogger<CulturalEventService> logger, IMapper mapper)
        {
            _context = context ?? throw new ArgumentNullException(nameof(context));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
            _mapper = mapper ?? throw new ArgumentNullException(nameof(mapper));
        }

        /// <summary>
        /// Asynchronously adds a new culturalEvent to the database.
        /// </summary>
        /// <param name="culturalEventViewModel">The view model containing the culturalEvent details to add.</param>
        /// <returns>A <see cref="ValidationResponse"/> indicating success or containing an error message if the operation fails.</returns>
        /// <exception cref="Exception">Thrown if an unexpected error occurs during the operation.</exception>
        public async Task<ValidationResponse> AddCulturalEventAsync(CulturalEventViewModel culturalEventViewModel)
        {
            Guard.AgainstNull(culturalEventViewModel, nameof(culturalEventViewModel));

            Guard.AgainstNullOrEmpty(culturalEventViewModel.Name, nameof(culturalEventViewModel.Name));

            var dateValidationResult = ValidateEventDates(culturalEventViewModel.StartDate, culturalEventViewModel.EndDate.Value);
            if (dateValidationResult.IsError)
            {
                return dateValidationResult;
            }

            var exists = await _context.CulturalEvents.DoesEntityExistAsync<CulturalEvent>(ce => ce.Name == culturalEventViewModel.Name);

            if (exists)
            {
                string errorMessage = "cultural-event with this name already exists";
                _logger.LogError(errorMessage);
                return new ValidationResponse(errorMessage);
            }

            try
            {
                var culturalEvent = _mapper.Map<CulturalEvent>(culturalEventViewModel);

                culturalEvent.Status = eEventStatus.Scheduled;

                var results = await _context.CulturalEvents.CreateEntityAsync(culturalEvent);

                var saveResult = await _context.SaveChangesAsync();

                if (!saveResult.IsError)
                {
                    return new ValidationResponse();
                }
                else
                {
                    string errorMessage = "Failed to save the cultural-event";
                    _logger.LogError(errorMessage);
                    return new ValidationResponse(errorMessage);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "An error occurred while adding the cultural-event");
                return new ValidationResponse("An error occurred while adding the cultural-event");
            }
        }

        /// <summary>
        /// Asynchronously deletes a culturalEvent from the database.
        /// </summary>
        /// <param name="culturalEventViewModel">The view model containing the culturalEvent details, including the ID of the provider to delete.</param>
        /// <returns>A <see cref="ValidationResponse"/> indicating success or containing an error message if the operation fails.</returns>
        /// <exception cref="Exception">Thrown if an unexpected error occurs during the operation.</exception>
        public async Task<ValidationResponse> DeleteCulturalEventAsync(CulturalEventViewModel culturalEventViewModel)
        {
            Guard.AgainstNull(culturalEventViewModel, nameof(culturalEventViewModel));
            Guard.AgainstEmptyGuid(culturalEventViewModel.Id, nameof(culturalEventViewModel.Id));

            try
            {
                var culturalEvent = await _context.CulturalEvents.GetEntityAsync<CulturalEvent>(ce => ce.Id == culturalEventViewModel.Id);

                Guard.AgainstNull(culturalEvent, nameof(culturalEvent));

                await _context.CulturalEvents.DeleteEntityAsync(culturalEvent);
                var saveResult = await _context.SaveChangesAsync();

                if (!saveResult.IsError)
                {
                    return new ValidationResponse();
                }
                else
                {
                    string errorMessage = "Failed to delete the cultural-event";
                    _logger.LogError(errorMessage);
                    return new ValidationResponse(errorMessage);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "An error occurred while deleting the cultural-event");
                return new ValidationResponse("An error occurred while deleting the cultural-event");
            }
        }

        /// <summary>
        /// Asynchronously retrieves all culturalEvents from the database.
        /// </summary>
        /// <returns>An <see cref="IEnumerable{CulturalEventViewModel}"/> containing all culturalEvents, or an empty collection if none are found.</returns>
        /// <exception cref="Exception">Thrown if an unexpected error occurs during the retrieval process.</exception>
        public async Task<IEnumerable<CulturalEventViewModel>> GetAllCulturalEventsAsync()
        {
            try
            {
                var culturalEvents = await _context.CulturalEvents.GetAllAsync<CulturalEvent>(includes: "Headsman,Ward,Village");

                if (culturalEvents == null || !culturalEvents.Any())
                {
                    _logger.LogInformation("No cultural-events");
                    return Enumerable.Empty<CulturalEventViewModel>();
                }

                return _mapper.Map<IEnumerable<CulturalEventViewModel>>(culturalEvents);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "An error occurred while retrieving cultural-events");
                throw;
            }
        }

        /// <summary>
        /// Asynchronously retrieves a culturalEvent by its unique identifier.
        /// </summary>
        /// <param name="Id">The unique identifier of the culturalEvent to retrieve.</param>
        /// <returns>A <see cref="CulturalEventViewModel"/> representing the culturalEvent, or null if not found.</returns>
        /// <exception cref="Exception">Thrown if an unexpected error occurs during the retrieval process.</exception>
        public async Task<CulturalEventViewModel> GetCulturalEventByIdAsync(Guid Id)
        {
            Guard.AgainstEmptyGuid(Id, nameof(Id));

            try
            {
                var culturalEvents = await _context.CulturalEvents.GetEntityAsync<CulturalEvent>(ce => ce.Id == Id);
                Guard.AgainstNull(culturalEvents, nameof(culturalEvents));

                return _mapper.Map<CulturalEventViewModel>(culturalEvents);

            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "An error occurred while retrieving the cultural-event");
                throw;
            }
        }

        /// <summary>
        /// Asynchronously retrieves a collection of culturalEvents formatted for selection controls,
        /// </summary>
        /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
        /// <returns>
        /// A task that represents the asynchronous operation. The task result contains a collection of <see cref="SelectViewModel"/> instances.
        /// </returns>
        public async Task<IEnumerable<SelectViewModel>> GetCulturalEventsForSelectAsync(CancellationToken cancellationToken = default)
        {
            return await _context.CulturalEvents.GetAllByAsync<CulturalEvent, SelectViewModel>(selector: ce => new SelectViewModel
            {
                Id = ce.Id,
                DisplayText = ce.Name
            });
        }

        /// <summary>
        /// Asynchronously updates an existing culturalEvent in the database.
        /// </summary>
        /// <param name="culturalEventViewModel">The view model containing the updated culturalEvent details.</param>
        /// <returns>A <see cref="ValidationResponse"/> indicating success or containing an error message if the operation fails.</returns>
        /// <exception cref="Exception">Thrown if an unexpected error occurs during the operation.</exception>
        public async Task<ValidationResponse> UpdateCulturalEventAsync(CulturalEventViewModel culturalEventViewModel, EventPartialViewModel eventPartial)
        {
            Guard.AgainstNull(culturalEventViewModel, nameof(culturalEventViewModel));
            Guard.AgainstEmptyGuid(culturalEventViewModel.Id, nameof(culturalEventViewModel.Id));

            try
            {
                var existingEvent = await _context.CulturalEvents.GetEntityAsync<CulturalEvent>(ce => ce.Id == culturalEventViewModel.Id);

                Guard.AgainstNull(existingEvent, nameof(existingEvent));

                _mapper.Map(existingEvent,culturalEventViewModel);

                existingEvent.Name = eventPartial.Name;
                existingEvent.EndDate = eventPartial.EndDate;
                existingEvent.StartDate = eventPartial.StartDate;
                existingEvent.Description = eventPartial.Description;
                existingEvent.Status = eventPartial.Status;
                existingEvent.ResourceLink = eventPartial.ResourceLink;

                existingEvent.ModifiedBy = "System";
                existingEvent.ModifiedOn = DateTime.UtcNow;

                var results = await _context.Cemetery.UpdateEntityAsync(existingEvent);

                if (results != null)
                {
                    return new ValidationResponse();
                }
                else
                {
                    string errorMessage = "Failed to update the cultural-event";
                    _logger.LogError(errorMessage);
                    return new ValidationResponse(errorMessage);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "An error occurred while updating the cultural-event");
                return new ValidationResponse("An error occurred while updating the cultural-event");
            }
        }

        /// <summary>
        /// Validates the start and end dates of a cultural event.
        /// </summary>
        /// <param name="startDate">The event's start date.</param>
        /// <param name="endDate">The event's end date.</param>
        /// <returns>A ValidationResponse indicating whether the dates are valid.</returns>
        private ValidationResponse ValidateEventDates(DateTime startDate, DateTime endDate)
        {
            if (startDate == default || endDate == default)
            {
                return new ValidationResponse("Start date and end date must be provided.");
            }

            if (startDate > endDate)
            {
                return new ValidationResponse("Start date cannot be after the end date.");
            }

            if (endDate < DateTime.Today)
            {
                return new ValidationResponse("End date cannot be in the past.");
            }

            if ((endDate - startDate).TotalDays > 30)
            {
                return new ValidationResponse("Cultural events cannot span more than 30 days.");
            }

            return new ValidationResponse(); 
        }

    }
}
