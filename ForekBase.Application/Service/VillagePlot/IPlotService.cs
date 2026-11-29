// <copyright file="IPlotService.cs" company="Forek ICT Services">
//     Copyright © Forek ICT Services.
// </copyright>
// Created By:      Itumeleng Oliphant - (on DESKTOP-72504AI)
// Created Date:    23/07/2025 03:48 AM
// Purpose:         Defines the IPlotService interface

#region Usings
using ForekBase.Domain.Entities.Common;
using ForekBase.Domain.Entities.ViewModels;
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
#endregion

namespace ForekBase.Application.Service.VillagePlot
{
    /// <summary>
    /// Defines the contract for the Plot related business logic operations.
    /// </summary>
    public interface IPlotService
    {
        /// <summary>
        /// Adds a new Plot record asynchronously.
        /// </summary>
        /// <param name="plotViewModel">The Plot view model containing Plot details to add.</param>
        /// <returns>
        /// A <see cref="ValidationResponse"/> indicating the result of the operation, including any validation errors.
        /// </returns>
        Task<ValidationResponse> AddPlotAsync(PlotViewModel plotViewModel);

        /// <summary>
        /// Updates an existing Plot asynchronously.
        /// </summary>
        /// <param name="plotViewModel">The Plot view model containing updated Plot details.</param>
        /// <returns>
        /// A <see cref="ValidationResponse"/> indicating the result of the operation, including any validation errors.
        /// </returns>
        Task<ValidationResponse> UpdatePlotAsync(PlotViewModel plotViewModel);

        /// <summary>
        /// Deletes an existing Plot asynchronously.
        /// </summary>
        /// <param name="plotViewModel">The Plot view model representing the Plot to delete.</param>
        /// <returns>
        /// A <see cref="ValidationResponse"/> indicating the result of the operation, including any validation errors.
        /// </returns>
        Task<ValidationResponse> DeletePlotAsync(PlotViewModel plotViewModel);

        /// <summary>
        /// Retrieves all Plots asynchronously.
        /// </summary>
        /// <returns>
        /// A task that represents the asynchronous operation. The task result contains a collection of <see cref="PlotViewModel"/>.
        /// </returns>
        Task<IEnumerable<PlotViewModel>> GetAllPlotsAsync();

        /// <summary>
        /// Retrieves a specific Plot by its unique identifier asynchronously.
        /// </summary>
        /// <param name="Id">The unique identifier of the Plot.</param>
        /// <returns>
        /// A task that represents the asynchronous operation. The task result contains the matching <see cref="PlotViewModel"/>, if found.
        /// </returns>
        Task<PlotViewModel> GetPlotByIdAsync(Guid Id);

        /// <summary>
        /// Asynchronously retrieves plots formatted for selection controls.
        /// </summary>
        /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
        /// <returns>
        /// A task that represents the asynchronous operation. The task result contains a collection of <see cref="SelectViewModel"/> instances.
        /// </returns>
        Task<IEnumerable<SelectViewModel>> GetPlotsForSelectAsync(CancellationToken cancellationToken = default);

        /// <summary>
        /// Holds a vacant plot for a prospective applicant until a given date.
        /// </summary>
        /// <param name="plotId">The plot to reserve.</param>
        /// <param name="communityMemberId">The member the plot is held for.</param>
        /// <param name="reservedUntil">When the reservation lapses.</param>
        /// <returns>A task carrying the outcome.</returns>
        Task<ValidationResponse> ReservePlotAsync(Guid plotId, Guid communityMemberId, DateTime reservedUntil);

        /// <summary>
        /// Releases a reserved plot back into availability.
        /// </summary>
        /// <param name="plotId">The plot to release.</param>
        /// <returns>A task carrying the outcome.</returns>
        Task<ValidationResponse> ReleaseReservationAsync(Guid plotId);
    }
}
