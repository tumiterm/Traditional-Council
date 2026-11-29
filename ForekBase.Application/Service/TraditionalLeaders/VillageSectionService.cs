// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Purpose:         Defines the VillageSectionService.

#region Usings
using ForekBase.Application.Common.GuardClauses;
using ForekBase.Application.Common.Interfaces;
using ForekBase.Domain.Entities;
using ForekBase.Domain.Entities.Common;
using ForekBase.Domain.Entities.Enums;
using ForekBase.Domain.Entities.ViewModels;
using ForekBase.Domain.Entities.ViewModels.TraditionalLeaders;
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
    /// Manages subdivisions of villages — sections, traditional wards, zones.
    /// </summary>
    public class VillageSectionService : IVillageSectionService
    {
        #region Private Fields

        /// <summary>Actor recorded when no user is signed in.</summary>
        private const string SystemActor = "System";

        private readonly IUnitOfWork _context;
        private readonly ILogger<VillageSectionService> _logger;
        private readonly ICurrentUserContext _currentUser;
        #endregion

        /// <summary>
        /// Initializes a new instance of the <see cref="VillageSectionService"/> class.
        /// </summary>
        /// <param name="context">The unit of work.</param>
        /// <param name="logger">The logger instance.</param>
        /// <param name="currentUser">The signed-in user, recorded on the audit columns.</param>
        public VillageSectionService(
            IUnitOfWork context,
            ILogger<VillageSectionService> logger,
            ICurrentUserContext currentUser)
        {
            _context = context ?? throw new ArgumentNullException(nameof(context));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
            _currentUser = currentUser ?? throw new ArgumentNullException(nameof(currentUser));
        }

        /// <inheritdoc />
        public async Task<ValidationResponse> AddSectionAsync(VillageSectionViewModel model)
        {
            Guard.AgainstNull(model, nameof(model));

            try
            {
                var village = await _context.Village.GetEntityAsync<Village>(
                    v => v.Id == model.VillageId);

                var validation = await ValidateAsync(model, village, excluding: null);

                if (validation.IsError)
                {
                    return validation;
                }

                var actor = GetActor();
                var timestamp = DateTime.UtcNow;
                var sectionName = model.SectionName.Trim();

                await _context.VillageSection.CreateEntityAsync(new VillageSection
                {
                    Id = Guid.NewGuid(),
                    VillageId = village.Id,
                    SectionType = model.SectionType,
                    SectionName = sectionName,
                    Code = model.Code?.Trim(),
                    Description = model.Description?.Trim(),
                    Name = sectionName,
                    IsActive = true,
                    CreatedBy = actor,
                    CreatedOn = timestamp,
                    ModifiedBy = actor,
                    ModifiedOn = timestamp,
                });

                var saveResult = await _context.SaveChangesAsync();

                if (saveResult.IsError)
                {
                    return new ValidationResponse("The section could not be saved.");
                }

                _logger.LogInformation(
                    "Added section {SectionName} to village {VillageId}.",
                    sectionName,
                    village.Id);

                return new ValidationResponse();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "An error occurred while adding the section.");
                return new ValidationResponse("An error occurred while adding the section.");
            }
        }

        /// <inheritdoc />
        public async Task<ValidationResponse> UpdateSectionAsync(VillageSectionViewModel model)
        {
            Guard.AgainstNull(model, nameof(model));

            if (model.Id == Guid.Empty)
            {
                return new ValidationResponse("A section identifier is required.");
            }

            try
            {
                var section = await _context.VillageSection.GetEntityAsync<VillageSection>(
                    s => s.Id == model.Id,
                    asNoTracking: false);

                if (section == null)
                {
                    return new ValidationResponse("That section could not be found.");
                }

                var village = await _context.Village.GetEntityAsync<Village>(
                    v => v.Id == model.VillageId);

                var validation = await ValidateAsync(model, village, excluding: model.Id);

                if (validation.IsError)
                {
                    return validation;
                }

                // Moving a section to another village would strand every jurisdiction over it,
                // because a jurisdiction names both the village and the section.
                if (section.VillageId != model.VillageId)
                {
                    var hasJurisdictions = await _context.HeadmanJurisdiction
                        .DoesEntityExistAsync<HeadmanJurisdiction>(
                            j => j.VillageSectionId == section.Id && j.IsActive);

                    if (hasJurisdictions)
                    {
                        return new ValidationResponse(
                            "That section has a headman assigned to it and cannot be moved to another village.");
                    }
                }

                var actor = GetActor();
                var timestamp = DateTime.UtcNow;

                section.VillageId = model.VillageId;
                section.SectionType = model.SectionType;
                section.SectionName = model.SectionName.Trim();
                section.Code = model.Code?.Trim();
                section.Description = model.Description?.Trim();
                section.Name = section.SectionName;
                section.ModifiedBy = actor;
                section.ModifiedOn = timestamp;

                await _context.VillageSection.UpdateEntityAsync(section);

                var saveResult = await _context.SaveChangesAsync();

                return saveResult.IsError
                    ? new ValidationResponse("The section could not be updated.")
                    : new ValidationResponse();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "An error occurred while updating the section.");
                return new ValidationResponse("An error occurred while updating the section.");
            }
        }

        /// <inheritdoc />
        public async Task<ValidationResponse> DeactivateSectionAsync(Guid id)
        {
            if (id == Guid.Empty)
            {
                return new ValidationResponse("A section identifier is required.");
            }

            try
            {
                var section = await _context.VillageSection.GetEntityAsync<VillageSection>(
                    s => s.Id == id,
                    asNoTracking: false);

                if (section == null)
                {
                    return new ValidationResponse("That section could not be found.");
                }

                if (!section.IsActive)
                {
                    return new ValidationResponse("That section is already deactivated.");
                }

                var headmen = await _context.HeadmanJurisdiction.CountAsync<HeadmanJurisdiction>(
                    j => j.VillageSectionId == section.Id && j.IsActive);

                if (headmen > 0)
                {
                    return new ValidationResponse(
                        $"{section.SectionName} still has {headmen} "
                        + $"{(headmen == 1 ? "headman" : "headmen")} assigned to it. End those first.");
                }

                section.IsActive = false;
                section.ModifiedBy = GetActor();
                section.ModifiedOn = DateTime.UtcNow;

                await _context.VillageSection.UpdateEntityAsync(section);

                var saveResult = await _context.SaveChangesAsync();

                return saveResult.IsError
                    ? new ValidationResponse("The section could not be deactivated.")
                    : new ValidationResponse();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "An error occurred while deactivating the section.");
                return new ValidationResponse("An error occurred while deactivating the section.");
            }
        }

        /// <inheritdoc />
        public async Task<IEnumerable<VillageSectionViewModel>> GetSectionsAsync(Guid? villageId = null)
        {
            try
            {
                var sections = await _context.VillageSection.GetAllAsync<VillageSection>(
                    filter: s => s.IsActive
                        && (villageId == null || s.VillageId == villageId.Value),
                    includes: "Village,Jurisdictions",
                    sort: q => q.OrderBy(s => s.Village.Name).ThenBy(s => s.SectionName));

                if (sections == null || sections.Count == 0)
                {
                    return Enumerable.Empty<VillageSectionViewModel>();
                }

                return sections
                    .Select(s => new VillageSectionViewModel
                    {
                        Id = s.Id,
                        VillageId = s.VillageId,
                        SectionType = s.SectionType,
                        SectionName = s.SectionName,
                        Code = s.Code,
                        Description = s.Description,
                        VillageName = s.Village?.Name,
                        HeadmanCount = s.Jurisdictions?.Count(j => j.IsActive) ?? 0,
                    })
                    .ToList();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "An error occurred while retrieving village sections.");
                throw;
            }
        }

        /// <inheritdoc />
        public async Task<IEnumerable<SelectViewModel>> GetSectionsForSelectAsync(
            Guid villageId,
            CancellationToken cancellationToken = default)
        {
            if (villageId == Guid.Empty)
            {
                return Enumerable.Empty<SelectViewModel>();
            }

            try
            {
                var sections = await _context.VillageSection
                    .GetAllByAsync<VillageSection, SectionProjection>(
                        filter: s => s.IsActive && s.VillageId == villageId,
                        selector: s => new SectionProjection
                        {
                            Id = s.Id,
                            SectionName = s.SectionName,
                            SectionType = s.SectionType,
                        },
                        sort: q => q.OrderBy(s => s.SectionName),
                        cancellationToken: cancellationToken);

                if (sections == null || sections.Count == 0)
                {
                    return Enumerable.Empty<SelectViewModel>();
                }

                // Composed in memory, not in the projection: the type name has to be read off
                // the enum, which EF would otherwise have to translate.
                return sections
                    .Select(s => new SelectViewModel
                    {
                        Id = s.Id,
                        DisplayText = $"{s.SectionName} ({s.SectionType})",
                    })
                    .ToList();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to retrieve sections for selection.");
                return Enumerable.Empty<SelectViewModel>();
            }
        }

        #region Helpers

        /// <summary>
        /// Checks everything a section has to satisfy before it is written.
        /// </summary>
        private async Task<ValidationResponse> ValidateAsync(
            VillageSectionViewModel model,
            Village village,
            Guid? excluding)
        {
            if (model.VillageId == Guid.Empty)
            {
                return new ValidationResponse("A village is required.");
            }

            if (village == null)
            {
                return new ValidationResponse("That village could not be found.");
            }

            if (!village.IsActive)
            {
                return new ValidationResponse(
                    $"{village.Name} is deactivated and cannot take new sections.");
            }

            if (string.IsNullOrWhiteSpace(model.SectionName))
            {
                return new ValidationResponse("A section name is required.");
            }

            var sectionName = model.SectionName.Trim();

            if (!Enum.IsDefined(typeof(eVillageSectionType), model.SectionType))
            {
                return new ValidationResponse("Select a valid section type.");
            }

            var nameTaken = excluding.HasValue
                ? await _context.VillageSection.DoesEntityExistAsync<VillageSection>(
                    s => s.VillageId == model.VillageId
                        && s.SectionName == sectionName
                        && s.Id != excluding.Value)
                : await _context.VillageSection.DoesEntityExistAsync<VillageSection>(
                    s => s.VillageId == model.VillageId && s.SectionName == sectionName);

            if (nameTaken)
            {
                return new ValidationResponse(
                    $"{village.Name} already has a section called \"{sectionName}\".");
            }

            return new ValidationResponse();
        }

        /// <summary>
        /// Gets the signed-in user for the audit columns, or the system actor.
        /// </summary>
        private string GetActor()
        {
            var name = _currentUser.Principal?.Identity?.Name;
            return string.IsNullOrWhiteSpace(name) ? SystemActor : name;
        }

        /// <summary>The columns the selection list needs.</summary>
        private sealed class SectionProjection
        {
            public Guid Id { get; set; }

            public string SectionName { get; set; }

            public eVillageSectionType SectionType { get; set; }
        }

        #endregion
    }
}
