// <copyright file="ChiefService.cs" company="Forek ICT Services">
//     Copyright © Forek ICT Services.
// </copyright>
// Purpose:         Defines the ChiefService.

#region Usings
using AutoMapper;
using ForekBase.Application.Common.Interfaces;
using ForekBase.Application.Common.Utility;
using ForekBase.Domain.Entities;
using ForekBase.Domain.Entities.Common;
using ForekBase.Domain.Entities.ViewModels;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
#endregion

namespace ForekBase.Application.Service.TraditionalLeaders
{
    /// <summary>
    /// Provides senior traditional leader (chief) operations.
    /// </summary>
    /// <remarks>
    /// This service existed but was dead: <c>IChiefService</c> was registered in DI and
    /// injected nowhere, because <c>ChiefController</c> went straight to
    /// <c>_unitOfWork.Chief</c> with its own hand-written mapping. So the duplicate ID check
    /// here never ran, and nothing validated a chief's ID number at all.
    /// </remarks>
    public class ChiefService : IChiefService
    {
        #region Fields

        /// <summary>Audit actor used when no user is attached to the request.</summary>
        private const string SystemActor = "System";

        private readonly IUnitOfWork _unitOfWork;
        private readonly ILogger<ChiefService> _logger;
        private readonly IMapper _mapper;
        private readonly ICurrentUserContext _currentUser;

        #endregion

        /// <summary>
        /// Initializes a new instance of the <see cref="ChiefService"/> class.
        /// </summary>
        /// <param name="unitOfWork">The unit of work for data access and persistence.</param>
        /// <param name="logger">The logger used for logging operations.</param>
        /// <param name="mapper">The mapper used to build view models.</param>
        /// <param name="currentUser">Supplies the acting user for audit fields.</param>
        /// <exception cref="ArgumentNullException">Thrown if any argument is null.</exception>
        public ChiefService(
            IUnitOfWork unitOfWork,
            ILogger<ChiefService> logger,
            IMapper mapper,
            ICurrentUserContext currentUser)
        {
            _unitOfWork = unitOfWork ?? throw new ArgumentNullException(nameof(unitOfWork));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
            _mapper = mapper ?? throw new ArgumentNullException(nameof(mapper));
            _currentUser = currentUser ?? throw new ArgumentNullException(nameof(currentUser));
        }

        /// <summary>
        /// Registers a new senior traditional leader.
        /// </summary>
        /// <param name="chiefViewModel">The chief's details.</param>
        /// <returns>A <see cref="ValidationResponse"/> describing the outcome.</returns>
        public async Task<ValidationResponse> AddChiefAsync(ChiefViewModel chiefViewModel)
        {
            if (chiefViewModel == null)
            {
                return new ValidationResponse("No traditional leader details were supplied.");
            }

            // Shared with every other person record, so a chief is now held to the same
            // standard as a community member. Nothing validated this before.
            PersonValidation.Normalize(chiefViewModel);
            var validation = PersonValidation.Validate(chiefViewModel);

            if (validation.IsError)
            {
                _logger.LogInformation(
                    "Rejected traditional leader registration for {IDNumber}: {Reason}",
                    chiefViewModel.IDNumber, validation.ErrorDescription);
                return validation;
            }

            if (chiefViewModel.InstalledDate == default)
            {
                return new ValidationResponse("An installation date is required.");
            }

            if (chiefViewModel.InstalledDate.Date > DateTime.UtcNow.Date)
            {
                return new ValidationResponse("The installation date cannot be in the future.");
            }

            try
            {
                var idNumber = chiefViewModel.IDNumber;

                var exists = await _unitOfWork.Chief
                    .DoesEntityExistAsync<Chief>(c => c.IDNumber == idNumber);

                if (exists)
                {
                    var message = $"A traditional leader with ID number '{idNumber}' already exists.";
                    _logger.LogInformation(message);
                    return new ValidationResponse(message);
                }

                var actor = GetActor();
                var timestamp = DateTime.UtcNow;

                var chief = new Chief
                {
                    Id = Guid.NewGuid(),
                    Title = chiefViewModel.Title,
                    FullName = chiefViewModel.FullName,
                    LastName = chiefViewModel.LastName,
                    IDNumber = idNumber,
                    Gender = chiefViewModel.Gender,
                    Tribe = chiefViewModel.Tribe,
                    InstalledDate = chiefViewModel.InstalledDate,
                    IsGovernmentRecognized = chiefViewModel.IsGovernmentRecognized,
                    RecognitionDate = chiefViewModel.RecognitionDate,
                    ClanName = chiefViewModel.ClanName?.Trim(),
                    Lineage = chiefViewModel.Lineage?.Trim(),
                    AppointmentStatus = chiefViewModel.AppointmentStatus,
                    Biography = chiefViewModel.Biography?.Trim(),

                    // IEntity.Name is the record label every other entity uses for display.
                    // Chief previously stored the given name here, which is why it had no
                    // FullName of its own.
                    Name = PersonValidation.ToDisplayName(chiefViewModel),
                    CreatedBy = actor,
                    CreatedOn = timestamp,
                    ModifiedBy = actor,
                    ModifiedOn = timestamp,
                    IsActive = true,
                };

                // Was created through _unitOfWork.Project -- the project repository -- which
                // only worked because the generic methods resolve the set from their own type
                // parameter.
                await _unitOfWork.Chief.CreateEntityAsync(chief);
                await _unitOfWork.SaveChangesAsync();

                chiefViewModel.Id = chief.Id;

                _logger.LogInformation("Registered traditional leader {ChiefId} ({IDNumber}).", chief.Id, idNumber);

                return new ValidationResponse { Message = "Traditional leader registered successfully." };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to register a traditional leader.");
                return new ValidationResponse("An unexpected error occurred while registering the traditional leader.");
            }
        }

        /// <summary>
        /// Deactivates a senior traditional leader.
        /// </summary>
        /// <param name="chiefViewModel">Identifies the chief to deactivate.</param>
        /// <returns>A <see cref="ValidationResponse"/> describing the outcome.</returns>
        /// <remarks>
        /// A soft delete, because a chief owns headmen and is referenced by a traditional
        /// council; removing the row would break those or orphan them. The previous
        /// implementation called the repository's soft delete, whose only mutation is
        /// commented out, so it reported success and changed nothing.
        /// </remarks>
        public async Task<ValidationResponse> DeleteChiefAsync(ChiefViewModel chiefViewModel)
        {
            if (chiefViewModel == null || chiefViewModel.Id == Guid.Empty)
            {
                return new ValidationResponse("A traditional leader must be identified.");
            }

            try
            {
                var chief = await _unitOfWork.Chief.GetEntityAsync<Chief>(
                    c => c.Id == chiefViewModel.Id, asNoTracking: false);

                if (chief == null)
                {
                    return new ValidationResponse("Traditional leader not found.");
                }

                if (!chief.IsActive)
                {
                    return new ValidationResponse { Message = "That traditional leader is already inactive." };
                }

                chief.IsActive = false;
                chief.ModifiedBy = GetActor();
                chief.ModifiedOn = DateTime.UtcNow;

                await _unitOfWork.SaveChangesAsync();

                _logger.LogInformation("Deactivated traditional leader {ChiefId}.", chief.Id);

                return new ValidationResponse { Message = "Traditional leader deactivated." };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to deactivate traditional leader {ChiefId}.", chiefViewModel.Id);
                return new ValidationResponse("An error occurred while deactivating the traditional leader.");
            }
        }

        /// <summary>
        /// Retrieves every senior traditional leader.
        /// </summary>
        /// <returns>The chiefs, or an empty collection.</returns>
        public async Task<IEnumerable<ChiefViewModel>> GetAllChiefsAsync()
        {
            try
            {
                // "TraditionalCouncil" was included here, but Chief has no such navigation --
                // the relationship is declared on TraditionalCouncil, pointing at Chief. EF
                // throws on an unknown include, so this threw every time it was called. It was
                // never noticed because nothing injected this service.
                var chiefs = await _unitOfWork.Chief.GetAllAsync<Chief>(
                    sort: q => q.OrderBy(c => c.LastName).ThenBy(c => c.FullName),
                    includes: "Headmen");

                return chiefs == null || chiefs.Count == 0
                    ? Enumerable.Empty<ChiefViewModel>()
                    : _mapper.Map<List<ChiefViewModel>>(chiefs);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to retrieve traditional leaders.");
                return Enumerable.Empty<ChiefViewModel>();
            }
        }

        /// <summary>
        /// Retrieves a senior traditional leader by identifier.
        /// </summary>
        /// <param name="id">The chief's identifier.</param>
        /// <returns>The chief, or <see langword="null"/> if no such chief exists.</returns>
        /// <remarks>
        /// Returns null rather than throwing a guard-clause exception, which used to surface
        /// an unknown id as a 500.
        /// </remarks>
        public async Task<ChiefViewModel> GetChiefByIdAsync(Guid id)
        {
            if (id == Guid.Empty)
            {
                return null;
            }

            try
            {
                var chief = await _unitOfWork.Chief.GetEntityAsync<Chief>(
                    c => c.Id == id, includes: "Headmen");

                return chief == null ? null : _mapper.Map<ChiefViewModel>(chief);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to retrieve traditional leader {ChiefId}.", id);
                return null;
            }
        }

        /// <summary>
        /// Updates an existing senior traditional leader.
        /// </summary>
        /// <param name="chiefViewModel">The updated details.</param>
        /// <returns>A <see cref="ValidationResponse"/> describing the outcome.</returns>
        public async Task<ValidationResponse> UpdateChiefAsync(ChiefViewModel chiefViewModel)
        {
            if (chiefViewModel == null || chiefViewModel.Id == Guid.Empty)
            {
                return new ValidationResponse("A traditional leader must be identified.");
            }

            PersonValidation.Normalize(chiefViewModel);
            var validation = PersonValidation.Validate(chiefViewModel);

            if (validation.IsError)
            {
                return validation;
            }

            try
            {
                var chief = await _unitOfWork.Chief.GetEntityAsync<Chief>(
                    c => c.Id == chiefViewModel.Id, asNoTracking: false);

                if (chief == null)
                {
                    return new ValidationResponse("Traditional leader not found.");
                }

                // Another chief must not already hold this ID number.
                var idNumber = chiefViewModel.IDNumber;
                var duplicate = await _unitOfWork.Chief.DoesEntityExistAsync<Chief>(
                    c => c.IDNumber == idNumber && c.Id != chief.Id);

                if (duplicate)
                {
                    return new ValidationResponse($"Another traditional leader already has ID number '{idNumber}'.");
                }

                var actor = GetActor();

                chief.Title = chiefViewModel.Title;
                chief.FullName = chiefViewModel.FullName;
                chief.LastName = chiefViewModel.LastName;
                chief.IDNumber = idNumber;
                chief.Gender = chiefViewModel.Gender;
                chief.Tribe = chiefViewModel.Tribe;
                chief.InstalledDate = chiefViewModel.InstalledDate;
                chief.IsGovernmentRecognized = chiefViewModel.IsGovernmentRecognized;
                chief.RecognitionDate = chiefViewModel.RecognitionDate;
                chief.ClanName = chiefViewModel.ClanName?.Trim();
                chief.Lineage = chiefViewModel.Lineage?.Trim();
                chief.AppointmentStatus = chiefViewModel.AppointmentStatus;
                chief.Biography = chiefViewModel.Biography?.Trim();
                chief.Name = PersonValidation.ToDisplayName(chiefViewModel);
                chief.ModifiedBy = actor;
                chief.ModifiedOn = DateTime.UtcNow;

                // The entity is tracked, so one SaveChanges persists it. This previously went
                // through _unitOfWork.ServiceProvider -- the service-provider repository --
                // which committed on its own, and then saved a second time.
                await _unitOfWork.SaveChangesAsync();

                _logger.LogInformation("Updated traditional leader {ChiefId}.", chief.Id);

                return new ValidationResponse { Message = "Traditional leader updated." };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to update traditional leader {ChiefId}.", chiefViewModel.Id);
                return new ValidationResponse("An error occurred while updating the traditional leader.");
            }
        }

        #region Private Methods

        /// <summary>Returns the acting user for audit fields.</summary>
        /// <remarks>Audit fields were previously hardcoded to "Admin".</remarks>
        private string GetActor()
        {
            var name = _currentUser.Principal?.Identity?.Name;
            return string.IsNullOrWhiteSpace(name) ? SystemActor : name;
        }

        #endregion
    }
}
