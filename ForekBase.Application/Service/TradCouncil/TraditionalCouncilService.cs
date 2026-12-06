// <copyright file="TraditionalCouncilService.cs" company="Forek ICT Services">
//     Copyright © Forek ICT Services.
// </copyright>
// Created By:      Itumeleng Oliphant - (on DESKTOP-72504AI)
// Created Date:    20/04/2025 19:47 PM
// Purpose:         Defines the TraditionalCouncilService class

#region Usings
using AutoMapper;
using ForekBase.Application.Common.GuardClauses;
using ForekBase.Application.Common.Interfaces;
using ForekBase.Application.Service.Fam;
using ForekBase.Domain.Entities;
using ForekBase.Domain.Entities.Common;
using ForekBase.Domain.Entities.Enums;
using ForekBase.Domain.Entities.ViewModels;
using ForekBase.Domain.Entities.ViewModels.TradCouncil;
using ForekBase.Domain.Entities.ViewModels.Village;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
#endregion

namespace ForekBase.Application.Service.TradCouncil
{
    /// <summary>
    /// Service responsible for managing Traditional Council operations.
    /// </summary>
    public class TraditionalCouncilService : ITraditionalCouncilService
    {
        #region Private Fields

        /// <summary>
        /// The unit of work used for accessing repositories and committing changes.
        /// </summary>
        private readonly IUnitOfWork _context;

        /// <summary>
        /// Logger instance for logging service operations and errors.
        /// </summary
        private readonly ILogger<TraditionalCouncilService> _logger;

        /// <summary>
        /// Auto-Mapper instance for for mapping.
        /// </summary
        private readonly IMapper _mapper;

        /// <summary>
        /// The signed-in user, used for the audit columns.
        /// </summary>
        private readonly ICurrentUserContext _currentUser;

        /// <summary>
        /// Recorded as the actor when no user is signed in - seeding, migrations, background work.
        /// </summary>
        private const string SystemActor = "System";

        /// <summary>
        /// Prefix of a generated reference number.
        /// </summary>
        private const string ReferencePrefix = "TC";

        #endregion

        /// <summary>
        /// Initializes a new instance of the <see cref="TraditionalCouncilService"/> class.
        /// </summary>
        /// <param name="context">The unit of work for data access and persistence.</param>
        /// <param name="logger">The logger used for logging operations.</param>
        /// <param name="mapper">The mapper used to project entities onto view models.</param>
        /// <param name="currentUser">The signed-in user, for the audit columns.</param>
        public TraditionalCouncilService(IUnitOfWork context, ILogger<TraditionalCouncilService> logger, IMapper mapper, ICurrentUserContext currentUser)
        {
            _context = context;
            _logger = logger;
            _mapper = mapper ?? throw new ArgumentNullException(nameof(mapper));
            _currentUser = currentUser ?? throw new ArgumentNullException(nameof(currentUser));
        }

        /// <summary>
        /// Creates a new Traditional Council.
        /// </summary>
        /// <param name="model">The data required to create a new Traditional Council.</param>
        /// <returns>A task that represents the asynchronous operation. The task result contains a <see cref="ValidationResponse"/> indicating the result of the creation.</returns>
        public async Task<ValidationResponse> AddTraditionalCouncilAsync(TraditionalCouncilViewModel model)
        {
            if (model == null)
            {
                return new ValidationResponse("Input data is null");
            }

            if (string.IsNullOrWhiteSpace(model.Name))
            {
                return new ValidationResponse("A council name is required");
            }

            // A council is established WITH a leader, even though the seat may fall vacant
            // later. Written against null as well as Guid.Empty: ChiefId became nullable in
            // Chief Phase C, and `== Guid.Empty` alone silently lets a null through.
            if (model.ChiefId == null || model.ChiefId == Guid.Empty)
            {
                return new ValidationResponse("A traditional leader must be selected");
            }

            var chiefId = model.ChiefId.Value;

            var name = model.Name.Trim();

            // Both of these are also unique indexes, so the database refuses the duplicate
            // that two concurrent registrations can slip past the checks below. The checks
            // stay because they produce a message a clerk can act on.
            if (await _context.TraditionalCouncil.DoesEntityExistAsync<Domain.Entities.TraditionalCouncil>(c => c.Name == name))
            {
                return new ValidationResponse($"A Traditional Council named '{name}' already exists");
            }

            if (await _context.TraditionalCouncil.DoesEntityExistAsync<Domain.Entities.TraditionalCouncil>(c => c.ChiefId == chiefId))
            {
                return new ValidationResponse("That traditional leader already leads another Traditional Council");
            }

            try
            {
                var actor = GetActor();
                var reference = await ResolveReferenceAsync(model.ReferenceNumber);

                if (reference.IsError)
                {
                    return reference.Response;
                }

                Domain.Entities.TraditionalCouncil traditionalCouncil = new()
                {
                    Name = name,
                    AlternativeName = Trimmed(model.AlternativeName),
                    ReferenceNumber = reference.Value,
                    RecognitionReference = Trimmed(model.RecognitionReference),
                    RecognitionDate = model.RecognitionDate,

                    // Was DateTime.UtcNow regardless of what the form posted, so every
                    // council was recorded as established on the day it was captured.
                    EstablishedDate = model.EstablishedDate == default ? DateTime.UtcNow : model.EstablishedDate,

                    Status = eCouncilStatus.Active,
                    IsActive = true,
                    Region = model.Region,
                    ChiefId = chiefId,
                    MunicipalityId = model.MunicipalityId,
                    Province = model.Province,
                    District = model.District,
                    Logo = model.Logo,
                    CreatedBy = actor,
                    ModifiedBy = actor,
                    ContactId = Guid.NewGuid(),
                    Contact = new()
                    {
                        Name = "Contact",
                        PhoneNumber = model.PhoneNumber,
                        Email = model.Email,
                    },
                };

                traditionalCouncil.ContactId = traditionalCouncil.Contact.Id;

                var result = await _context.TraditionalCouncil.CreateEntityAsync(traditionalCouncil);

                if (result == null)
                {
                    return new ValidationResponse("Something went wrong while creating the Traditional Council");
                }

                await _context.SaveChangesAsync();

                _logger.LogInformation(
                    "Traditional Council {Reference} ({Name}) registered by {Actor}.",
                    traditionalCouncil.ReferenceNumber,
                    traditionalCouncil.Name,
                    actor);

                return new ValidationResponse();
            }
            catch (DbUpdateException ex)
            {
                _logger.LogWarning(ex, "Traditional Council was refused by the database on insert.");

                // A unique violation here means the duplicate got past the reads above
                // because another request inserted between the check and the save. Anything
                // else is not a duplicate, and saying it was would send the clerk looking in
                // the wrong place.
                return new ValidationResponse(IsUniqueViolation(ex)
                    ? "That council could not be registered - its name, reference number or traditional leader is already in use."
                    : "That council could not be registered. Check the municipality and traditional leader selected.");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to add Traditional Council");
                return new ValidationResponse("An unexpected error occurred.");
            }
        }

        /// <summary>
        /// Deactivates a Traditional Council, retaining every historical record.
        /// </summary>
        /// <param name="id">The unique identifier of the Traditional Council.</param>
        /// <param name="reason">Why the council is being taken out of operation.</param>
        /// <returns>A <see cref="ValidationResponse"/> indicating the result.</returns>
        /// <remarks>
        /// This used to call the generic repository's soft delete, whose only mutation is
        /// commented out: it reported success and changed nothing at all. A council is never
        /// removed - villages, plots, members, levies and burials all hang off it - so the
        /// operation it was reaching for is a status change, which is what it does now.
        /// </remarks>
        public Task<ValidationResponse> DeleteTraditionalCouncilAsync(Guid id, string reason)
            => SetStatusAsync(id, eCouncilStatus.Deactivated, reason);

        /// <summary>
        /// Sets a council's administrative standing: active, suspended or deactivated.
        /// </summary>
        /// <param name="id">The unique identifier of the Traditional Council.</param>
        /// <param name="status">The standing to move the council to.</param>
        /// <param name="reason">
        /// Why the change is being made. Required for <see cref="eCouncilStatus.Suspended"/>
        /// and <see cref="eCouncilStatus.Deactivated"/>; optional when reactivating.
        /// </param>
        /// <returns>A <see cref="ValidationResponse"/> indicating the result.</returns>
        public async Task<ValidationResponse> SetStatusAsync(Guid id, eCouncilStatus status, string reason)
        {
            if (id == Guid.Empty)
            {
                return new ValidationResponse("No council was identified");
            }

            // A council put out of operation without a recorded reason cannot be answered
            // for afterwards, so the reason is part of the operation, not a nicety.
            if (status != eCouncilStatus.Active && string.IsNullOrWhiteSpace(reason))
            {
                return new ValidationResponse(
                    status == eCouncilStatus.Suspended
                        ? "A reason is required to suspend a council"
                        : "A reason is required to deactivate a council");
            }

            try
            {
                var council = await _context.TraditionalCouncil.GetEntityAsync<Domain.Entities.TraditionalCouncil>(
                    c => c.Id == id,
                    asNoTracking: false);

                if (council == null)
                {
                    return new ValidationResponse("Traditional Council not found");
                }

                if (council.Status == status)
                {
                    return new ValidationResponse($"{council.Name} is already {status.ToString().ToLowerInvariant()}");
                }

                var previous = council.Status;

                council.Status = status;

                // Kept in step deliberately: IsActive is what the generic repository and any
                // IsActive filter read, and the three states cannot be held in a flag.
                council.IsActive = status == eCouncilStatus.Active;
                council.StatusChangedOn = DateTime.UtcNow;
                council.StatusReason = Trimmed(reason);
                council.ModifiedBy = GetActor();
                council.ModifiedOn = DateTime.UtcNow;

                await _context.TraditionalCouncil.UpdateEntityAsync(council);

                _logger.LogInformation(
                    "Traditional Council {Reference} moved from {Previous} to {Status} by {Actor}. Reason: {Reason}",
                    council.ReferenceNumber,
                    previous,
                    status,
                    council.ModifiedBy,
                    council.StatusReason ?? "(none given)");

                return new ValidationResponse();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to set the status of Traditional Council {CouncilId}", id);
                return new ValidationResponse("An unexpected error occurred.");
            }
        }

        /// <summary>
        /// Retrieves all Traditional Councils.
        /// </summary>
        /// <returns>A task that represents the asynchronous operation. The task result contains a collection of <see cref="TraditionalCouncilViewModel"/> instances.</returns>
        public async Task<IEnumerable<TraditionalCouncilViewModel>> GetTraditionalCouncilsAsync()
        {
            _logger.LogInformation("Retrieving all Traditional Council from database...");

            try
            {
                var traditionalCouncils = await _context.TraditionalCouncil.GetAllAsync<Domain.Entities.TraditionalCouncil>(filter:null,includes: "Municipality,Chief,Villages");

                if (traditionalCouncils == null || !traditionalCouncils.Any())
                {
                    _logger.LogWarning("No Traditional Councils were found in the database.");
                    return Enumerable.Empty<TraditionalCouncilViewModel>();
                }

                //var mappedTraditionalCouncil = _mapper.Map<IEnumerable<TraditionalCouncilViewModel>>(traditionalCouncils);

                var mappedTraditionalCouncil = traditionalCouncils.Select(tc => new TraditionalCouncilViewModel
                {
                    EstablishedDate = tc.EstablishedDate,
                    Id = tc.Id,
                    Name = tc.Name,
                    AlternativeName = tc.AlternativeName,
                    ReferenceNumber = tc.ReferenceNumber,
                    RecognitionReference = tc.RecognitionReference,
                    RecognitionDate = tc.RecognitionDate,
                    Status = tc.Status,
                    StatusChangedOn = tc.StatusChangedOn,
                    StatusReason = tc.StatusReason,
                    Province = tc.Province,
                    Region = tc.Region,
                    ChiefId = tc.ChiefId,
                    MunicipalityId = tc.MunicipalityId,
                    Villages = tc.Villages,
                    District = tc.District,
                    Municipality = tc.Municipality,
                    Chief = tc.Chief,
                });
                

                _logger.LogInformation("{Count} traditionalCouncils successfully retrieved.", mappedTraditionalCouncil.Count());

                return mappedTraditionalCouncil;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "An error occurred while retrieving traditionalCouncils.");
                throw;
            }
        }

        /// <summary>
        /// Updates an existing TraditionalCouncil.
        /// </summary>
        /// <param name="model">The updated data for the TraditionalCouncil.</param>
        /// <returns>A task that represents the asynchronous operation. The task result contains a <see cref="ValidationResponse"/> indicating the result of the update.</returns>
        public async Task<ValidationResponse> UpdateTraditionalCouncilAsync(TraditionalCouncilViewModel model)
        {
            _logger.LogInformation("Attempting to update TraditionalCouncil with ID: {Id}", model.Id);

            if (string.IsNullOrWhiteSpace(model.Name))
            {
                return new ValidationResponse("A council name is required");
            }

            try
            {
                var council = await _context.TraditionalCouncil.GetEntityAsync<Domain.Entities.TraditionalCouncil>(
                    v => v.Id == model.Id,
                    asNoTracking: false);

                if (council == null)
                {
                    _logger.LogWarning("TraditionCouncil with ID: {traditionCouncilId} was not found for update.", model.Id);
                    return new ValidationResponse("Tradition Council not found");
                }

                var name = model.Name.Trim();

                if (!string.Equals(council.Name, name, StringComparison.Ordinal)
                    && await _context.TraditionalCouncil.DoesEntityExistAsync<Domain.Entities.TraditionalCouncil>(c => c.Name == name && c.Id != model.Id))
                {
                    return new ValidationResponse($"A Traditional Council named '{name}' already exists");
                }

                // Assigned field by field rather than through the mapper. The profile carried
                // a bare ReverseMap, so a posted form could reach Status, ReferenceNumber,
                // the audit columns and the Chief, Municipality, Villages, Office and
                // CouncilMembers navigations - over-posting straight into the graph. Status
                // changes only through SetStatusAsync, and the reference number is fixed once
                // assigned because it is quoted on correspondence.
                council.Name = name;
                council.AlternativeName = Trimmed(model.AlternativeName);
                council.RecognitionReference = Trimmed(model.RecognitionReference);
                council.RecognitionDate = model.RecognitionDate;
                council.Region = model.Region;
                council.Area = model.Area;
                council.District = model.District;
                council.Province = model.Province;

                // Only moved when a municipality is actually named, and only to one that
                // exists. Assigned unconditionally, a form that omits the field - or a
                // crafted post - would set the column to Guid.Empty and the save would die
                // on the foreign key, or point the council at another council's municipality.
                if (model.MunicipalityId != Guid.Empty && model.MunicipalityId != council.MunicipalityId)
                {
                    var municipalityExists = await _context.TraditionalCouncil.DoesEntityExistAsync<Municipality>(
                        m => m.Id == model.MunicipalityId);

                    if (!municipalityExists)
                    {
                        return new ValidationResponse("The selected municipality could not be found");
                    }

                    council.MunicipalityId = model.MunicipalityId;
                }

                if (model.EstablishedDate != default)
                {
                    council.EstablishedDate = model.EstablishedDate;
                }

                if (!string.IsNullOrWhiteSpace(model.Logo))
                {
                    council.Logo = model.Logo;
                }

                council.ModifiedBy = GetActor();
                council.ModifiedOn = DateTime.UtcNow;

                await _context.TraditionalCouncil.UpdateEntityAsync(council);

                _logger.LogInformation("Successfully updated Tradition Council with ID: {TraditionCouncilId}", model.Id);

                return new ValidationResponse();
            }
            catch (DbUpdateException ex)
            {
                _logger.LogWarning(ex, "Traditional Council {CouncilId} was refused by the database on update.", model.Id);

                return new ValidationResponse(IsUniqueViolation(ex)
                    ? "That council could not be saved - its name is already in use."
                    : "That council could not be saved. Check the municipality and province selected.");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "An error occurred while updating Tradition Council with Id: {TraditionCouncilId}", model.Id);
                return new ValidationResponse($"Exception occurred: {ex.Message}");
            }
        }

        /// <summary>
        /// Asynchronously retrieves a Traditional Council by its unique identifier.
        /// </summary>
        /// <param name="id">The unique identifier of the Traditional Council to retrieve.</param>
        /// <returns>A <see cref="TraditionalCouncilViewModel"/> representing the Traditional Council, or null if not found.</returns>
        /// <exception cref="Exception">Thrown if an unexpected error occurs during the retrieval process.</exception>
        public async Task<TraditionalCouncilViewModel> GetTraditionalCouncilAsync(Guid id)
        {
            Guard.AgainstEmptyGuid(id, nameof(id));

            try
            {
                var council = await _context.TraditionalCouncil.GetEntityAsync<Domain.Entities.TraditionalCouncil?>(c => c.Id == id, includes: "Office.Address,Office.ContactDetails,Chief,Villages,Municipality,CouncilMembers");

                Guard.AgainstNull(council, nameof(council));

                return _mapper.Map<TraditionalCouncilViewModel>(council);

            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "An error occurred while retrieving the Traditional Council");
                throw;
            }
        }

        /// <summary>
        /// Asynchronously retrieves a Traditional Council by its village unique identifier.
        /// </summary>
        /// <param name="villageId">The unique identifier of the village to retrieve.</param>
        /// <returns>A <see cref="TraditionalCouncilViewModel"/> representing the Traditional Council, or null if not found.</returns>
        /// <exception cref="Exception">Thrown if an unexpected error occurs during the retrieval process.</exception>
        public async Task<TraditionalCouncilViewModel> GetTraditionalCouncilByVillageIdAsync(Guid villageId)
        {
            Guard.AgainstEmptyGuid(villageId, nameof(villageId));

            try
            {
                var council = await _context.TraditionalCouncil.GetEntityAsync<Domain.Entities.TraditionalCouncil?>(tc => tc.Villages.Any(v => v.Id == villageId), includes: "Office,Chief,Villages,Municipality");

                Guard.AgainstNull(council, nameof(council));

                return _mapper.Map<TraditionalCouncilViewModel>(council);

            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "An error occurred while retrieving the Traditional Council");
                throw;
            }
        }

        /// <summary>
        /// Asynchronously retrieves a collection of municipalities formatted for selection controls,
        /// </summary>
        /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
        /// <returns>
        /// A task that represents the asynchronous operation. The task result contains a collection of <see cref="SelectViewModel"/> instances.
        /// </returns>
        public async Task<IEnumerable<SelectViewModel>> GetTraditionalCouncilsForSelectAsync(CancellationToken cancellationToken = default)
        {
            return await _context.TraditionalCouncil.GetAllByAsync<Domain.Entities.TraditionalCouncil, SelectViewModel>(selector: tc => new SelectViewModel
            {
                Id = tc.Id,
                DisplayText = tc.Name
            });
        }

        #region Private Helpers

        /// <summary>
        /// Gets the signed-in user for the audit columns, or the system actor.
        /// </summary>
        private string GetActor()
        {
            var name = _currentUser.Principal?.Identity?.Name;
            return string.IsNullOrWhiteSpace(name) ? SystemActor : name;
        }

        /// <summary>
        /// Indicates whether a save failed on a unique index rather than anything else.
        /// </summary>
        /// <param name="exception">The failure reported by the save.</param>
        /// <returns><c>true</c> for SQL Server's duplicate-key errors.</returns>
        /// <remarks>
        /// A foreign key violation or a truncation also arrives as a
        /// <c>DbUpdateException</c>, and reporting one of those as a duplicate sends the
        /// clerk looking for a council that does not exist.
        /// <para>
        /// Read from the message rather than from <c>SqlException.Number</c> (2601 and 2627)
        /// on purpose: this project is in the application layer and has no reference to the
        /// SQL Server provider, and giving it one to read an error code would put the choice
        /// of database engine into the layer that is meant not to know it. Both of those
        /// errors name the constraint in the same words, whatever the collation.
        /// </para>
        /// </remarks>
        private static bool IsUniqueViolation(DbUpdateException exception)
        {
            var message = exception?.InnerException?.Message;

            return message != null
                   && (message.Contains("duplicate key", StringComparison.OrdinalIgnoreCase)
                       || message.Contains("UNIQUE KEY constraint", StringComparison.OrdinalIgnoreCase));
        }

        /// <summary>
        /// Returns <paramref name="value"/> trimmed, or null when it holds nothing.
        /// </summary>
        private static string? Trimmed(string? value)
            => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

        /// <summary>
        /// Takes the reference number the council supplied, or generates the next one.
        /// </summary>
        /// <param name="supplied">
        /// The reference the form posted. A council that already has an official reference
        /// keeps using it; councils without one get a generated reference so that every
        /// council has something to quote.
        /// </param>
        /// <returns>
        /// The reference to store, or a <see cref="ValidationResponse"/> explaining why the
        /// supplied one was refused.
        /// </returns>
        /// <remarks>
        /// The generated form is <c>TC-0001</c>, numbered within the tenant: the global query
        /// filter means the count below only ever sees this tenant's councils. The unique
        /// index is the backstop - if two registrations generate the same number, the second
        /// save is refused rather than quietly duplicating a reference.
        /// </remarks>
        private async Task<(bool IsError, ValidationResponse Response, string Value)> ResolveReferenceAsync(string? supplied)
        {
            var reference = Trimmed(supplied);

            if (reference != null)
            {
                if (reference.Length > 32)
                {
                    return (true, new ValidationResponse("A reference number may be at most 32 characters"), null);
                }

                var taken = await _context.TraditionalCouncil.DoesEntityExistAsync<Domain.Entities.TraditionalCouncil>(
                    c => c.ReferenceNumber == reference);

                return taken
                    ? (true, new ValidationResponse($"Reference number '{reference}' is already in use"), null)
                    : (false, null, reference);
            }

            var existing = await _context.TraditionalCouncil.CountAsync<Domain.Entities.TraditionalCouncil>();

            for (var attempt = 1; attempt <= 25; attempt++)
            {
                var candidate = $"{ReferencePrefix}-{existing + attempt:0000}";

                var taken = await _context.TraditionalCouncil.DoesEntityExistAsync<Domain.Entities.TraditionalCouncil>(
                    c => c.ReferenceNumber == candidate);

                if (!taken)
                {
                    return (false, null, candidate);
                }
            }

            _logger.LogError("Could not generate a free council reference number after 25 attempts.");

            return (true, new ValidationResponse("Could not generate a reference number. Please enter one."), null);
        }

        #endregion
    }
}
