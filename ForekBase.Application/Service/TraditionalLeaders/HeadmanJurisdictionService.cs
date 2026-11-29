// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Purpose:         Defines the HeadmanJurisdictionService.

#region Usings
using ForekBase.Application.Common.GuardClauses;
using ForekBase.Application.Common.Interfaces;
using ForekBase.Application.Common.Utility;
using ForekBase.Domain.Entities;
using ForekBase.Domain.Entities.Common;
using ForekBase.Domain.Entities.ViewModels.TraditionalLeaders;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
#endregion

namespace ForekBase.Application.Service.TraditionalLeaders
{
    /// <summary>
    /// Manages which areas each headman or headwoman is responsible for.
    /// </summary>
    public class HeadmanJurisdictionService : IHeadmanJurisdictionService
    {
        #region Private Fields

        /// <summary>Actor recorded when no user is signed in.</summary>
        private const string SystemActor = "System";

        /// <summary>Everything the jurisdiction screens read.</summary>
        private const string JurisdictionIncludes = "Headsman,Village,VillageSection";

        private readonly IUnitOfWork _context;
        private readonly ILogger<HeadmanJurisdictionService> _logger;
        private readonly ICurrentUserContext _currentUser;
        #endregion

        /// <summary>
        /// Initializes a new instance of the <see cref="HeadmanJurisdictionService"/> class.
        /// </summary>
        /// <param name="context">The unit of work.</param>
        /// <param name="logger">The logger instance.</param>
        /// <param name="currentUser">The signed-in user, recorded on the audit columns.</param>
        public HeadmanJurisdictionService(
            IUnitOfWork context,
            ILogger<HeadmanJurisdictionService> logger,
            ICurrentUserContext currentUser)
        {
            _context = context ?? throw new ArgumentNullException(nameof(context));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
            _currentUser = currentUser ?? throw new ArgumentNullException(nameof(currentUser));
        }

        /// <inheritdoc />
        /// <remarks>
        /// A section is never required. Where one is given it must belong to the village named
        /// on the same row — otherwise the jurisdiction would claim a section of one village
        /// sits in another, and the village column is what "which villages does this headman
        /// cover" reads.
        /// </remarks>
        public async Task<ValidationResponse> AssignAsync(HeadmanJurisdictionViewModel model)
        {
            Guard.AgainstNull(model, nameof(model));

            if (model.HeadsmanId == Guid.Empty)
            {
                return new ValidationResponse("A headman is required.");
            }

            if (model.VillageId == Guid.Empty)
            {
                return new ValidationResponse("A village is required.");
            }

            try
            {
                var headsman = await _context.Headsmen.GetEntityAsync<Headsman>(
                    h => h.Id == model.HeadsmanId);

                if (headsman == null)
                {
                    return new ValidationResponse("That headman could not be found.");
                }

                if (!headsman.IsActive)
                {
                    return new ValidationResponse(
                        "That headman's record is not active, so no area can be assigned to them.");
                }

                var village = await _context.Village.GetEntityAsync<Village>(
                    v => v.Id == model.VillageId);

                if (village == null)
                {
                    return new ValidationResponse("That village could not be found.");
                }

                if (!village.IsActive)
                {
                    return new ValidationResponse(
                        $"{village.Name} is deactivated, so no jurisdiction can be assigned over it.");
                }

                var sectionId = model.VillageSectionId.HasValue
                    && model.VillageSectionId.Value != Guid.Empty
                        ? model.VillageSectionId
                        : null;

                VillageSection section = null;

                if (sectionId.HasValue)
                {
                    section = await _context.VillageSection.GetEntityAsync<VillageSection>(
                        s => s.Id == sectionId.Value);

                    if (section == null)
                    {
                        return new ValidationResponse("That section could not be found.");
                    }

                    if (section.VillageId != village.Id)
                    {
                        return new ValidationResponse(
                            $"{section.SectionName} is not a section of {village.Name}.");
                    }

                    if (!section.IsActive)
                    {
                        return new ValidationResponse(
                            $"{section.SectionName} is deactivated and cannot be assigned.");
                    }
                }

                var already = await _context.HeadmanJurisdiction
                    .DoesEntityExistAsync<HeadmanJurisdiction>(
                        j => j.HeadsmanId == model.HeadsmanId
                            && j.VillageId == model.VillageId
                            && j.VillageSectionId == sectionId
                            && j.IsActive);

                if (already)
                {
                    return new ValidationResponse(
                        sectionId.HasValue
                            ? $"That headman is already responsible for {section.SectionName}."
                            : $"That headman is already responsible for the whole of {village.Name}.");
                }

                // Assigning a whole village to a headman who already holds one of its sections,
                // or the reverse, is not refused: the council decides its own structure, and a
                // headman over a village may still be named for a section within it. It is
                // flagged so the screen can say so.
                var actor = GetActor();
                var timestamp = DateTime.UtcNow;

                var label = sectionId.HasValue
                    ? $"{section.SectionName}, {village.Name}"
                    : village.Name;

                await _context.HeadmanJurisdiction.CreateEntityAsync(new HeadmanJurisdiction
                {
                    Id = Guid.NewGuid(),
                    HeadsmanId = headsman.Id,
                    VillageId = village.Id,
                    VillageSectionId = sectionId,
                    AssignedOn = model.AssignedOn == default
                        ? timestamp.Date
                        : model.AssignedOn.Date,
                    Notes = model.Notes?.Trim(),
                    Name = label.Length > 100 ? label.Substring(0, 100) : label,
                    IsActive = true,
                    CreatedBy = actor,
                    CreatedOn = timestamp,
                    ModifiedBy = actor,
                    ModifiedOn = timestamp,
                });

                var saveResult = await _context.SaveChangesAsync();

                if (saveResult.IsError)
                {
                    return new ValidationResponse("The jurisdiction could not be saved.");
                }

                _logger.LogInformation(
                    "Assigned headman {HeadsmanId} to village {VillageId}, section {SectionId}.",
                    headsman.Id,
                    village.Id,
                    sectionId);

                return new ValidationResponse();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "An error occurred while assigning the jurisdiction.");
                return new ValidationResponse("An error occurred while assigning the jurisdiction.");
            }
        }

        /// <inheritdoc />
        public async Task<ValidationResponse> EndAsync(Guid id)
        {
            if (id == Guid.Empty)
            {
                return new ValidationResponse("A jurisdiction identifier is required.");
            }

            try
            {
                var jurisdiction = await _context.HeadmanJurisdiction
                    .GetEntityAsync<HeadmanJurisdiction>(j => j.Id == id, asNoTracking: false);

                if (jurisdiction == null)
                {
                    return new ValidationResponse("That jurisdiction could not be found.");
                }

                if (!jurisdiction.IsActive)
                {
                    return new ValidationResponse("That jurisdiction has already been ended.");
                }

                jurisdiction.IsActive = false;
                jurisdiction.ModifiedBy = GetActor();
                jurisdiction.ModifiedOn = DateTime.UtcNow;

                await _context.HeadmanJurisdiction.UpdateEntityAsync(jurisdiction);

                var saveResult = await _context.SaveChangesAsync();

                if (saveResult.IsError)
                {
                    return new ValidationResponse("The jurisdiction could not be ended.");
                }

                _logger.LogInformation("Ended jurisdiction {JurisdictionId}.", jurisdiction.Id);

                return new ValidationResponse();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "An error occurred while ending the jurisdiction.");
                return new ValidationResponse("An error occurred while ending the jurisdiction.");
            }
        }

        /// <inheritdoc />
        public async Task<IEnumerable<HeadmanJurisdictionViewModel>> GetJurisdictionsAsync(
            Guid? headsmanId = null,
            Guid? villageId = null)
        {
            try
            {
                var jurisdictions = await _context.HeadmanJurisdiction
                    .GetAllAsync<HeadmanJurisdiction>(
                        filter: j => j.IsActive
                            && (headsmanId == null || j.HeadsmanId == headsmanId.Value)
                            && (villageId == null || j.VillageId == villageId.Value),
                        includes: JurisdictionIncludes,
                        sort: q => q.OrderBy(j => j.Village.Name)
                            .ThenBy(j => j.VillageSectionId == null ? 0 : 1));

                if (jurisdictions == null || jurisdictions.Count == 0)
                {
                    return Enumerable.Empty<HeadmanJurisdictionViewModel>();
                }

                return jurisdictions.Select(ToViewModel).ToList();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "An error occurred while retrieving jurisdictions.");
                throw;
            }
        }

        /// <inheritdoc />
        /// <remarks>
        /// Returns every headman with a claim on the village: those over the whole village and
        /// those over any of its sections. Both are answers to "who is responsible here", and
        /// which one applies to a particular plot depends on which section the plot sits in —
        /// which the plot does not yet record.
        /// </remarks>
        public Task<IEnumerable<HeadmanJurisdictionViewModel>> GetForVillageAsync(Guid villageId)
        {
            return villageId == Guid.Empty
                ? Task.FromResult(Enumerable.Empty<HeadmanJurisdictionViewModel>())
                : GetJurisdictionsAsync(headsmanId: null, villageId: villageId);
        }

        #region Helpers

        /// <summary>
        /// Flattens a jurisdiction and the three records behind it onto the view model.
        /// </summary>
        private static HeadmanJurisdictionViewModel ToViewModel(HeadmanJurisdiction jurisdiction)
        {
            return new HeadmanJurisdictionViewModel
            {
                Id = jurisdiction.Id,
                HeadsmanId = jurisdiction.HeadsmanId,
                VillageId = jurisdiction.VillageId,
                VillageSectionId = jurisdiction.VillageSectionId,
                AssignedOn = jurisdiction.AssignedOn,
                Notes = jurisdiction.Notes,
                HeadmanName = jurisdiction.Headsman == null
                    ? null
                    : PersonValidation.ToDisplayName(jurisdiction.Headsman),
                IDNumber = jurisdiction.Headsman?.IDNumber,
                VillageName = jurisdiction.Village?.Name,
                SectionName = jurisdiction.VillageSection?.SectionName,
                SectionTypeName = jurisdiction.VillageSection?.SectionType.ToString(),
            };
        }

        /// <summary>
        /// Gets the signed-in user for the audit columns, or the system actor.
        /// </summary>
        private string GetActor()
        {
            var name = _currentUser.Principal?.Identity?.Name;
            return string.IsNullOrWhiteSpace(name) ? SystemActor : name;
        }

        #endregion
    }
}
