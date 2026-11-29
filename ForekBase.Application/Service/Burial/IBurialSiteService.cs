// <copyright file="IBurialSiteService.cs" company="Forek ICT Services">
//     Copyright © Forek ICT Services.
// </copyright>
// Created By:      Itumeleng Oliphant - (on DESKTOP-72504AI)
// Created Date:    15/06/2025 21:01 PM
// Purpose:         Defines the IBurialSiteService interface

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
    /// Defines the contract for burial-Site related business logic operations.
    /// </summary>
    public interface IBurialSiteService
    {
        /// <summary>
        /// Adds a new BurialSite asynchronously.
        /// </summary>
        /// <param name="burialSiteViewModel">The BurialSite view model containing BurialSite details to add.</param>
        /// <returns>
        /// A <see cref="ValidationResponse"/> indicating the result of the operation, including any validation errors.
        /// </returns>
        Task<ValidationResponse> AddBurialSiteAsync(BurialSiteViewModel burialSiteViewModel);

        /// <summary>
        /// Updates an existing BurialSite asynchronously.
        /// </summary>
        /// <param name="burialSiteViewModel">The BurialSite view model containing updated BurialSite details.</param>
        /// <returns>
        /// A <see cref="ValidationResponse"/> indicating the result of the operation, including any validation errors.
        /// </returns>
        Task<ValidationResponse> UpdateBurialSiteAsync(BurialSiteViewModel burialSiteViewModel);

        /// <summary>
        /// Deletes an existing BurialSite asynchronously.
        /// </summary>
        /// <param name="burialSiteViewModel">The BurialSite view model representing the BurialSite to delete.</param>
        /// <returns>
        /// A <see cref="ValidationResponse"/> indicating the result of the operation, including any validation errors.
        /// </returns>
        Task<ValidationResponse> DeleteBurialSiteAsync(BurialSiteViewModel burialSiteViewModel);

        /// <summary>
        /// Retrieves all Burial Sites asynchronously.
        /// </summary>
        /// <returns>
        /// A task that represents the asynchronous operation. The task result contains a collection of <see cref="BurialSiteViewModel"/>.
        /// </returns>
        Task<IEnumerable<BurialSiteViewModel>> GetAllBurialSitesAsync();

        /// <summary>
        /// Retrieves the plots that can still take a burial, optionally in one cemetery.
        /// </summary>
        /// <param name="cemeteryId">The cemetery to look in, or null for every active cemetery.</param>
        /// <returns>
        /// A task that represents the asynchronous operation. The task result contains the
        /// available <see cref="BurialSiteViewModel"/> plots.
        /// </returns>
        Task<IEnumerable<BurialSiteViewModel>> GetAvailableBurialSitesAsync(Guid? cemeteryId = null);

        /// <summary>
        /// Retrieves a specific BurialSite by its unique identifier asynchronously.
        /// </summary>
        /// <param name="Id">The unique identifier of the BurialSite.</param>
        /// <returns>
        /// A task that represents the asynchronous operation. The task result contains the
        /// matching <see cref="BurialSiteViewModel"/>, or null when there is no such plot.
        /// </returns>
        Task<BurialSiteViewModel> GetBurialSiteByIdAsync(Guid Id);

        /// <summary>
        /// Marks the specified burial plot as sold and records the user who performed the action.
        /// </summary>
        /// <param name="burialSiteId">The unique identifier of the burial site to mark as sold.</param>
        /// <param name="user">
        /// The user performing the operation, or null to use the signed-in user.
        /// </param>
        /// <returns>
        /// A task that represents the asynchronous operation, carrying the outcome. It used to
        /// return a bare task and throw through its guards, so a caller could not tell a plot
        /// that was already sold from one that was not there.
        /// </returns>
        Task<ValidationResponse> MarkPlotSoldAsync(Guid burialSiteId, string user);

        /// <summary>
        /// Counts the active burial plots, for the metric tiles on the configuration screen.
        /// </summary>
        /// <returns>A task carrying the number of active plots.</returns>
        Task<int> GetBurialSiteCountAsync();
    }
}
