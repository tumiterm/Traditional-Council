// <copyright file="CouncillorService.cs" company="Forek ICT Services">
//     Copyright © Forek ICT Services.
// </copyright>
// Created By:      Itumeleng Oliphant - (on DESKTOP-72504AI)
// Created Date:    30/05/2025 15:20 PM
// Purpose:         Defines the CouncillorService implementation

#region Usings
using AutoMapper;
using ForekBase.Application.Common.Interfaces;
using ForekBase.Application.Common.Utility;
using ForekBase.Domain.Entities;
using ForekBase.Domain.Entities.Common;
using ForekBase.Domain.Entities.Enums;
using ForekBase.Domain.Entities.ViewModels;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
#endregion

namespace ForekBase.Application.Service.Municipal
{
    /// <summary>
    /// Service responsible for managing municipal councillor records.
    /// </summary>
    /// <remarks>
    /// Module 04 Phase A: the councillor record itself. What this service could do before was
    /// add a councillor and read one by id. <c>GetAllCouncillorsAsync</c> was
    /// <c>throw new NotImplementedException()</c>, so once a councillor was registered there
    /// was no way to see them, and there was no update at all.
    /// </remarks>
    public class CouncillorService : ICouncillorService
    {
        #region Private Fields
        private readonly IUnitOfWork _context;
        private readonly ILogger<CouncillorService> _logger;
        private readonly IMapper _mapper;
        private readonly ICurrentUserContext _currentUser;

        /// <summary>Recorded as the actor when no user is signed in.</summary>
        private const string SystemActor = "System";
        #endregion

        /// <summary>
        /// Initializes a new instance of the <see cref="CouncillorService"/> class.
        /// </summary>
        /// <param name="context">The database context.</param>
        /// <param name="logger">The logger instance.</param>
        /// <param name="mapper">The auto mapper instance.</param>
        /// <param name="currentUser">The signed-in user, for the audit columns.</param>
        public CouncillorService(IUnitOfWork context, ILogger<CouncillorService> logger, IMapper mapper, ICurrentUserContext currentUser)
        {
            _context = context;
            _logger = logger;
            _mapper = mapper;
            _currentUser = currentUser ?? throw new ArgumentNullException(nameof(currentUser));
        }

        /// <summary>
        /// Registers a new councillor.
        /// </summary>
        /// <param name="councillorViewModel">The councillor's details.</param>
        /// <param name="cancellationToken">A token to observe while waiting.</param>
        /// <returns>A <see cref="ValidationResponse"/> indicating the result.</returns>
        public async Task<ValidationResponse> AddCouncillorAsync(CouncillorViewModel councillorViewModel, CancellationToken cancellationToken = default)
        {
            if (councillorViewModel == null)
            {
                return new ValidationResponse("Input data is null");
            }

            // The same name and identity rules every other person record is held to -
            // including the South African ID structural check, which a councillor escaped
            // entirely while chiefs and headmen did not.
            PersonValidation.Normalize(councillorViewModel);

            var personCheck = PersonValidation.Validate(
                councillorViewModel,
                isForeignNational: councillorViewModel.IsForeignNational,
                requireIdNumber: true);

            if (personCheck.IsError)
            {
                return personCheck;
            }

            var municipalityCheck = await ValidateMunicipalityAsync(councillorViewModel.MunicipalityId, cancellationToken);

            if (municipalityCheck.IsError)
            {
                return municipalityCheck;
            }

            var termCheck = ValidateTerm(councillorViewModel);

            if (termCheck.IsError)
            {
                return termCheck;
            }

            // Was queried through _context.Ward - the ward repository, for a councillor. It
            // worked only because the generic member takes the entity type, which is how the
            // mistake survived. The duplicate rule covers ACTIVE councillors, matching the
            // filtered unique index behind it: the same person may appear again for a later
            // term.
            var duplicate = await _context.Councillor.DoesEntityExistAsync<Councillor>(
                c => c.IdNumber == councillorViewModel.IdNumber && c.IsActive, cancellationToken);

            if (duplicate)
            {
                return new ValidationResponse(
                    $"An active councillor with ID number '{councillorViewModel.IdNumber}' is already registered.");
            }

            try
            {
                var actor = GetActor();

                var councillor = new Councillor
                {
                    Id = Guid.NewGuid(),
                    Title = councillorViewModel.Title,
                    FullName = councillorViewModel.FullName,
                    LastName = councillorViewModel.LastName,
                    IdNumber = councillorViewModel.IdNumber,
                    Gender = councillorViewModel.Gender,
                    Race = councillorViewModel.Race,
                    CouncillorType = councillorViewModel.CouncillorType,
                    PartyAffiliation = Trimmed(councillorViewModel.PartyAffiliation),
                    ContactNumber = Trimmed(councillorViewModel.ContactNumber),
                    Email = Trimmed(councillorViewModel.Email),
                    MunicipalityId = councillorViewModel.MunicipalityId,

                    // Municipality is NOT assigned from the view model. It used to be, which
                    // let a posted form carry an entity graph into a table every council in
                    // the system shares.
                    TermStartDate = councillorViewModel.TermStartDate,
                    TermEndDate = councillorViewModel.TermEndDate,
                    AppointmentStatus = councillorViewModel.AppointmentStatus,
                    ForcedWardFK = councillorViewModel.ForcedWardFK,
                    CreatedBy = actor,
                    ModifiedBy = actor,
                    IsActive = true,
                };

                var result = await _context.Councillor.CreateEntityAsync(councillor, cancellationToken: cancellationToken);

                if (result == null)
                {
                    return new ValidationResponse("Something went wrong while creating the councillor");
                }

                await _context.SaveChangesAsync(cancellationToken);

                _logger.LogInformation(
                    "Councillor {Name} ({IdNumber}) registered by {Actor}.",
                    PersonValidation.ToDisplayName(councillor),
                    councillor.IdNumber,
                    actor);

                return new ValidationResponse();
            }
            catch (DbUpdateException ex)
            {
                _logger.LogWarning(ex, "Councillor was refused by the database on insert.");
                return new ValidationResponse(
                    "That councillor could not be registered - an active councillor with that ID number already exists.");
            }
            catch (Exception ex)
            {
                // Was `throw new Exception(ex.Message)`, which discarded the type and stack
                // and escaped the service, so the controller's error handling never ran.
                _logger.LogError(ex, "Failed to add councillor.");
                return new ValidationResponse("An unexpected error occurred while adding the councillor.");
            }
        }

        /// <summary>
        /// Updates a councillor's personal, contact and office details.
        /// </summary>
        /// <param name="councillorViewModel">The updated details.</param>
        /// <param name="cancellationToken">A token to observe while waiting.</param>
        /// <returns>A <see cref="ValidationResponse"/> indicating the result.</returns>
        /// <remarks>
        /// New. A councillor could not be corrected after registration - there was no update
        /// method, and the view model carried no identifier to address one to.
        /// <para>
        /// The appointment status is not among the fields. Resigning, suspending or retiring
        /// a councillor is a recorded event with a reason and a date, not a dropdown on an
        /// edit form; that is Phase C.
        /// </para>
        /// </remarks>
        public async Task<ValidationResponse> UpdateCouncillorAsync(CouncillorViewModel councillorViewModel, CancellationToken cancellationToken = default)
        {
            if (councillorViewModel == null)
            {
                return new ValidationResponse("Input data is null");
            }

            if (councillorViewModel.Id == Guid.Empty)
            {
                return new ValidationResponse("No councillor was identified.");
            }

            PersonValidation.Normalize(councillorViewModel);

            var personCheck = PersonValidation.Validate(
                councillorViewModel,
                isForeignNational: councillorViewModel.IsForeignNational,
                requireIdNumber: true);

            if (personCheck.IsError)
            {
                return personCheck;
            }

            var municipalityCheck = await ValidateMunicipalityAsync(councillorViewModel.MunicipalityId, cancellationToken);

            if (municipalityCheck.IsError)
            {
                return municipalityCheck;
            }

            var termCheck = ValidateTerm(councillorViewModel);

            if (termCheck.IsError)
            {
                return termCheck;
            }

            try
            {
                var councillor = await _context.Councillor.GetEntityAsync<Councillor>(
                    c => c.Id == councillorViewModel.Id, asNoTracking: false, cancellationToken: cancellationToken);

                if (councillor == null)
                {
                    return new ValidationResponse("Councillor not found.");
                }

                if (!string.Equals(councillor.IdNumber, councillorViewModel.IdNumber, StringComparison.OrdinalIgnoreCase)
                    && await _context.Councillor.DoesEntityExistAsync<Councillor>(
                        c => c.IdNumber == councillorViewModel.IdNumber && c.IsActive && c.Id != councillor.Id,
                        cancellationToken))
                {
                    return new ValidationResponse(
                        $"An active councillor with ID number '{councillorViewModel.IdNumber}' is already registered.");
                }

                councillor.Title = councillorViewModel.Title;
                councillor.FullName = councillorViewModel.FullName;
                councillor.LastName = councillorViewModel.LastName;
                councillor.IdNumber = councillorViewModel.IdNumber;
                councillor.Gender = councillorViewModel.Gender;
                councillor.Race = councillorViewModel.Race;
                councillor.CouncillorType = councillorViewModel.CouncillorType;
                councillor.PartyAffiliation = Trimmed(councillorViewModel.PartyAffiliation);
                councillor.ContactNumber = Trimmed(councillorViewModel.ContactNumber);
                councillor.Email = Trimmed(councillorViewModel.Email);
                councillor.MunicipalityId = councillorViewModel.MunicipalityId;
                councillor.TermStartDate = councillorViewModel.TermStartDate;
                councillor.TermEndDate = councillorViewModel.TermEndDate;
                councillor.ModifiedBy = GetActor();
                councillor.ModifiedOn = DateTime.UtcNow;

                await _context.Councillor.UpdateEntityAsync(councillor, cancellationToken: cancellationToken);

                _logger.LogInformation("Updated councillor {CouncillorId}.", councillor.Id);

                return new ValidationResponse();
            }
            catch (DbUpdateException ex)
            {
                _logger.LogWarning(ex, "Councillor {CouncillorId} was refused by the database on update.", councillorViewModel.Id);
                return new ValidationResponse(
                    "That councillor could not be saved - an active councillor with that ID number already exists.");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "An error occurred while updating councillor {CouncillorId}.", councillorViewModel.Id);
                return new ValidationResponse("An error occurred while updating the councillor.");
            }
        }

        /// <summary>
        /// Retrieves councillors, optionally searched and filtered.
        /// </summary>
        /// <param name="search">Free text matched against name, surname, ID number and party.</param>
        /// <param name="municipalityId">Limit to one municipality.</param>
        /// <param name="councillorType">Limit to Ward or PR councillors.</param>
        /// <param name="appointmentStatus">Limit to one appointment status.</param>
        /// <param name="includeFormer">Include councillors no longer active.</param>
        /// <param name="cancellationToken">A token to observe while waiting.</param>
        /// <returns>The matching councillors.</returns>
        /// <remarks>
        /// This was <c>throw new NotImplementedException()</c>. Requirements 49, 50 and 51
        /// all rest on it, and so does being able to see a councillor at all.
        /// <para>
        /// The search runs in the database rather than over a materialised list: the filter
        /// is composed into the query and only matching rows come back.
        /// </para>
        /// </remarks>
        public async Task<IEnumerable<CouncillorViewModel>> GetAllCouncillorsAsync(
            string search = null,
            Guid? municipalityId = null,
            eCouncillorType? councillorType = null,
            eAppointmentStatus? appointmentStatus = null,
            bool includeFormer = false,
            CancellationToken cancellationToken = default)
        {
            try
            {
                var term = Trimmed(search);

                var councillors = await _context.Councillor.GetAllAsync<Councillor>(
                    filter: c => (includeFormer || c.IsActive)
                        && (municipalityId == null || c.MunicipalityId == municipalityId)
                        && (councillorType == null || c.CouncillorType == councillorType)
                        && (appointmentStatus == null || c.AppointmentStatus == appointmentStatus)
                        && (term == null
                            || c.FullName.Contains(term)
                            || c.LastName.Contains(term)
                            || c.IdNumber.Contains(term)
                            || c.PartyAffiliation.Contains(term)),
                    sort: q => q.OrderBy(c => c.LastName).ThenBy(c => c.FullName),
                    includes: "Municipality",
                    cancellationToken: cancellationToken);

                if (councillors == null || councillors.Count == 0)
                {
                    return Enumerable.Empty<CouncillorViewModel>();
                }

                return councillors.Select(ToViewModel).ToList();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "An error occurred while retrieving councillors.");
                throw;
            }
        }

        /// <summary>
        /// Retrieves a councillor by identifier.
        /// </summary>
        /// <param name="id">The councillor's unique identifier.</param>
        /// <param name="cancellationToken">A token to observe while waiting.</param>
        /// <returns>The councillor, or null when there is no such record.</returns>
        /// <remarks>
        /// Returns null rather than throwing. It threw <c>ArgumentNullException</c> for an
        /// empty id and a bare <c>Exception("Error: councillor not found")</c> for a missing
        /// record, so asking for one that is not there produced a 500. It also included
        /// nothing, so the municipality came back null.
        /// </remarks>
        public async Task<CouncillorViewModel> GetCouncillorByIdAsync(Guid id, CancellationToken cancellationToken = default)
        {
            if (id == Guid.Empty)
            {
                return null;
            }

            var councillor = await _context.Councillor.GetEntityAsync<Councillor>(
                c => c.Id == id, includes: "Municipality", cancellationToken: cancellationToken);

            return councillor == null ? null : ToViewModel(councillor);
        }

        #region Private Helpers

        /// <summary>
        /// Checks that a municipality is named and exists.
        /// </summary>
        private async Task<ValidationResponse> ValidateMunicipalityAsync(Guid municipalityId, CancellationToken cancellationToken)
        {
            if (municipalityId == Guid.Empty)
            {
                return new ValidationResponse("A municipality must be selected.");
            }

            var exists = await _context.Municipality.DoesEntityExistAsync<Municipality>(
                m => m.Id == municipalityId, cancellationToken);

            return exists
                ? new ValidationResponse()
                : new ValidationResponse("That municipality could not be found.");
        }

        /// <summary>
        /// Checks the term dates against each other.
        /// </summary>
        /// <remarks>
        /// Nothing checked these, so a term could end before it began.
        /// </remarks>
        private static ValidationResponse ValidateTerm(CouncillorViewModel model)
        {
            if (model.TermStartDate == default)
            {
                return new ValidationResponse("A term start date is required.");
            }

            if (model.TermEndDate.HasValue && model.TermEndDate.Value.Date < model.TermStartDate.Date)
            {
                return new ValidationResponse("A term cannot end before it starts.");
            }

            return new ValidationResponse();
        }

        /// <summary>
        /// Projects a councillor onto its view model, in one place.
        /// </summary>
        /// <remarks>
        /// The by-id read had its own hand-written copy that omitted <c>ForcedWardFK</c> and
        /// <c>IsActive</c> and exposed the municipality entity.
        /// </remarks>
        private static CouncillorViewModel ToViewModel(Councillor councillor) => new()
        {
            Id = councillor.Id,
            Title = councillor.Title,
            FullName = councillor.FullName,
            LastName = councillor.LastName,
            IdNumber = councillor.IdNumber,
            Gender = councillor.Gender,
            Race = councillor.Race,
            CouncillorType = councillor.CouncillorType,
            PartyAffiliation = councillor.PartyAffiliation,
            ContactNumber = councillor.ContactNumber,
            Email = councillor.Email,
            MunicipalityId = councillor.MunicipalityId,
            MunicipalityName = councillor.Municipality?.Name,
            TermStartDate = councillor.TermStartDate,
            TermEndDate = councillor.TermEndDate,
            AppointmentStatus = councillor.AppointmentStatus,
            ForcedWardFK = councillor.ForcedWardFK,
            IsActive = councillor.IsActive,
        };

        /// <summary>Returns the acting user for the audit columns, or the system actor.</summary>
        private string GetActor()
        {
            var name = _currentUser.Principal?.Identity?.Name;
            return string.IsNullOrWhiteSpace(name) ? SystemActor : name;
        }

        /// <summary>Returns <paramref name="value"/> trimmed, or null when it holds nothing.</summary>
        private static string Trimmed(string value)
            => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

        #endregion
    }
}
