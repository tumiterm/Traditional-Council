// <copyright file="IDeathReportService.cs" company="Forek ICT Services">
//     Copyright © Forek ICT Services.
// </copyright>
// Created By:      Itumeleng Oliphant - (on DESKTOP-72504AI)
// Created Date:    16/06/2025 15:06 PM
// Purpose:         Defines the IDeathReportService interface

#region Usings
using ForekBase.Domain.Entities.Common;
using ForekBase.Domain.Entities.ViewModels;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
#endregion

namespace ForekBase.Application.Service.Burial
{
    /// <summary>
    /// Defines the contract for Death-Reports related business logic operations.
    /// </summary>
    public interface IDeathReportService
    {
        /// <summary>
        /// Adds a new Death-Reports asynchronously.
        /// </summary>
        /// <param name="deathReportViewModel">The Death-Report view model containing DeathReport details to add.</param>
        /// <returns>
        /// A <see cref="ValidationResponse"/> indicating the result of the operation, including any validation errors.
        /// </returns>
        Task<ValidationResponse> AddDeathReportAsync(DeathReportViewModel deathReportViewModel);

        /// <summary>
        /// Updates an existing Death-Reports asynchronously.
        /// </summary>
        /// <param name="deathReportViewModel">The Death-Reports view model containing updated Death-Reports details.</param>
        /// <returns>
        /// A <see cref="ValidationResponse"/> indicating the result of the operation, including any validation errors.
        /// </returns>
        Task<ValidationResponse> UpdateDeathReportAsync(DeathReportViewModel deathReportViewModel);

        /// <summary>
        /// Deletes an existing Death-Reports asynchronously.
        /// </summary>
        /// <param name="deathReportViewModel">The Death-Reports view model representing the Death-Reports to delete.</param>
        /// <returns>
        /// A <see cref="ValidationResponse"/> indicating the result of the operation, including any validation errors.
        /// </returns>
        Task<ValidationResponse> DeleteDeathReportAsync(DeathReportViewModel deathReportViewModel);

        /// <summary>
        /// Retrieves all Burial Sites asynchronously.
        /// </summary>
        /// <returns>
        /// A task that represents the asynchronous operation. The task result contains a collection of <see cref="DeathReportViewModel"/>.
        /// </returns>
        Task<IEnumerable<DeathReportViewModel>> GetAllDeathReportsAsync();

        /// <summary>
        /// Retrieves a specific Death-Reports by its unique identifier asynchronously.
        /// </summary>
        /// <param name="Id">The unique identifier of the Death-Reports.</param>
        /// <returns>
        /// A task that represents the asynchronous operation. The task result contains the matching <see cref="DeathReportViewModel"/>, if found.
        /// </returns>
        Task<DeathReportViewModel> GetDeathReportByIdAsync(Guid Id);

        /// <summary>
        /// Retrieves a specific Death-Reports by the community-member's unique identifier asynchronously.
        /// </summary>
        /// <param name="CommunityMemberId">The community-member unique identifier.</param>
        /// <returns>
        /// A task that represents the asynchronous operation. The task result contains the matching <see cref="DeathReportViewModel"/>, if found.
        /// </returns>
        Task<DeathReportViewModel> GetDeathReportByCommunityMemberIdAsync(Guid CommunityMemberId);

        /// <summary>
        /// Counts the active death reports, for the metric tiles on the configuration screen.
        /// </summary>
        /// <returns>A task carrying the number of active death reports.</returns>
        Task<int> GetDeathReportCountAsync();
    }
}
