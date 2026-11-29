// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Purpose:         Defines the IHeadmanJurisdictionService.

#region Usings
using ForekBase.Domain.Entities.Common;
using ForekBase.Domain.Entities.ViewModels.TraditionalLeaders;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
#endregion

namespace ForekBase.Application.Service.TraditionalLeaders
{
    /// <summary>
    /// Manages which areas each headman or headwoman is responsible for.
    /// </summary>
    /// <remarks>
    /// Replaces <c>Village.HeadsmenId</c>, which could hold one headman per village. A
    /// jurisdiction may be a whole village or one section within it, and a headman may hold
    /// several.
    /// </remarks>
    public interface IHeadmanJurisdictionService
    {
        /// <summary>
        /// Assigns a headman to a whole village, or to one section within it.
        /// </summary>
        /// <param name="model">The jurisdiction to record.</param>
        /// <returns>A task carrying the outcome.</returns>
        Task<ValidationResponse> AssignAsync(HeadmanJurisdictionViewModel model);

        /// <summary>
        /// Ends a jurisdiction. The row is kept, not removed.
        /// </summary>
        /// <param name="id">The jurisdiction identifier.</param>
        /// <returns>A task carrying the outcome.</returns>
        Task<ValidationResponse> EndAsync(Guid id);

        /// <summary>
        /// Retrieves the active jurisdictions, newest first.
        /// </summary>
        /// <param name="headsmanId">Limit to one headman, or null for all of them.</param>
        /// <param name="villageId">Limit to one village, or null for all of them.</param>
        /// <returns>A task carrying the matching jurisdictions.</returns>
        Task<IEnumerable<HeadmanJurisdictionViewModel>> GetJurisdictionsAsync(
            Guid? headsmanId = null,
            Guid? villageId = null);

        /// <summary>
        /// Retrieves the headmen responsible for a village: those over the whole village, and
        /// those over any of its sections.
        /// </summary>
        /// <param name="villageId">The village to look up.</param>
        /// <returns>A task carrying the jurisdictions covering that village.</returns>
        Task<IEnumerable<HeadmanJurisdictionViewModel>> GetForVillageAsync(Guid villageId);
    }
}
