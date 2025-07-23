// <copyright file="IPlotOccupantOccupantService.cs" company="Forek ICT Services">
//     Copyright © Forek ICT Services.
// </copyright>
// Created By:      Itumeleng Oliphant - (on DESKTOP-72504AI)
// Created Date:    23/07/2025 11:51 AM
// Purpose:         Defines the IPlotOccupantOccupantService interface

#region Usings
using ForekBase.Domain.Entities.Common;
using ForekBase.Domain.Entities.ViewModels;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
#endregion

namespace ForekBase.Application.Service.VillagePlot
{
    /// <summary>
    /// Defines the contract for the Plot-Occupant(s) related business logic operations.
    /// </summary>
    public interface IPlotOccupantService
    {
        /// <summary>
        /// Adds a new PlotOccupant record asynchronously.
        /// </summary>
        /// <param name="plotOccupantViewModel">The PlotOccupant view model containing PlotOccupant details to add.</param>
        /// <returns>
        /// A <see cref="ValidationResponse"/> indicating the result of the operation, including any validation errors.
        /// </returns>
        Task<ValidationResponse> AddPlotOccupantAsync(PlotOccupantViewModel plotOccupantViewModel);

        /// <summary>
        /// Updates an existing PlotOccupant asynchronously.
        /// </summary>
        /// <param name="plotOccupantViewModel">The PlotOccupant view model containing updated PlotOccupant details.</param>
        /// <returns>
        /// A <see cref="ValidationResponse"/> indicating the result of the operation, including any validation errors.
        /// </returns>
        Task<ValidationResponse> UpdatePlotOccupantAsync(PlotOccupantViewModel plotOccupantViewModel);

        /// <summary>
        /// Deletes an existing PlotOccupant asynchronously.
        /// </summary>
        /// <param name="plotOccupantViewModel">The PlotOccupant view model representing the PlotOccupant to delete.</param>
        /// <returns>
        /// A <see cref="ValidationResponse"/> indicating the result of the operation, including any validation errors.
        /// </returns>
        Task<ValidationResponse> DeletePlotOccupantAsync(PlotOccupantViewModel plotOccupantViewModel);

        /// <summary>
        /// Retrieves all PlotOccupants asynchronously.
        /// </summary>
        /// <returns>
        /// A task that represents the asynchronous operation. The task result contains a collection of <see cref="PlotOccupantOccupantViewModel"/>.
        /// </returns>
        Task<IEnumerable<PlotOccupantViewModel>> GetAllPlotOccupantsAsync();

        /// <summary>
        /// Retrieves a specific PlotOccupant by its unique identifier asynchronously.
        /// </summary>
        /// <param name="Id">The unique identifier of the PlotOccupant.</param>
        /// <returns>
        /// A task that represents the asynchronous operation. The task result contains the matching <see cref="PlotOccupantOccupantViewModel"/>, if found.
        /// </returns>
        Task<PlotOccupantViewModel> GetPlotOccupantByIdAsync(Guid Id);
    }
}
