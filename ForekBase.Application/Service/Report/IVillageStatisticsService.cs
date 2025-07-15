// <copyright file="IHeadsmenService.cs" company="Forek ICT Services">
//     Copyright © Forek ICT Services.
// </copyright>
// Created By:      Itumeleng Oliphant - (on DESKTOP-72504AI)
// Created Date:    02/06/2025 11:15 AM
// Purpose:         Defines the IVillageStatisticsService.

#region Usings
using ForekBase.Domain.Entities.ViewModels;
using System;
using System.Threading.Tasks;
#endregion

namespace ForekBase.Application.Service.Report
{
    /// <summary>
    /// Provides operations related to retrieving village stats.
    /// </summary>
    public interface IVillageStatisticsService
    {
        /// <summary>
        /// Retrieves all stats pertaining to a specific village asynchronously.
        /// </summary>
        /// <returns>A list of <see cref="VillageStatisticsViewModel"/> containing all stats.</returns>
        Task<VillageStatisticsViewModel> GetVillageStatisticsAsync(Guid villageId);
    }
}
