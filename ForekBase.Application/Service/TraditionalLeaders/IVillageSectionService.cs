// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Purpose:         Defines the IVillageSectionService.

#region Usings
using ForekBase.Domain.Entities.Common;
using ForekBase.Domain.Entities.ViewModels;
using ForekBase.Domain.Entities.ViewModels.TraditionalLeaders;
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
#endregion

namespace ForekBase.Application.Service.TraditionalLeaders
{
    /// <summary>
    /// Manages subdivisions of villages — sections, traditional wards, zones.
    /// </summary>
    /// <remarks>
    /// Not municipal wards. Those are the <c>Ward</c> entity, drawn by the municipality, and
    /// the two do not necessarily share boundaries.
    /// </remarks>
    public interface IVillageSectionService
    {
        /// <summary>Adds a subdivision to a village.</summary>
        /// <param name="model">The section to add.</param>
        /// <returns>A task carrying the outcome.</returns>
        Task<ValidationResponse> AddSectionAsync(VillageSectionViewModel model);

        /// <summary>Updates a subdivision.</summary>
        /// <param name="model">The updated section.</param>
        /// <returns>A task carrying the outcome.</returns>
        Task<ValidationResponse> UpdateSectionAsync(VillageSectionViewModel model);

        /// <summary>
        /// Deactivates a subdivision. Refused while a headman is still responsible for it.
        /// </summary>
        /// <param name="id">The section identifier.</param>
        /// <returns>A task carrying the outcome.</returns>
        Task<ValidationResponse> DeactivateSectionAsync(Guid id);

        /// <summary>Retrieves the active sections, optionally for one village.</summary>
        /// <param name="villageId">Limit to one village, or null for all of them.</param>
        /// <returns>A task carrying the matching sections.</returns>
        Task<IEnumerable<VillageSectionViewModel>> GetSectionsAsync(Guid? villageId = null);

        /// <summary>Retrieves the sections of one village, for a selection control.</summary>
        /// <param name="villageId">The village to look in.</param>
        /// <param name="cancellationToken">A token to observe while querying.</param>
        /// <returns>A task carrying the village's sections.</returns>
        Task<IEnumerable<SelectViewModel>> GetSectionsForSelectAsync(
            Guid villageId,
            CancellationToken cancellationToken = default);
    }
}
