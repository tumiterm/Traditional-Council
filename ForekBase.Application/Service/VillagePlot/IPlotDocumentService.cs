// <copyright file="IPlotDocumentDocumentService.cs" company="Forek ICT Services">
//     Copyright © Forek ICT Services.
// </copyright>
// Created By:      Itumeleng Oliphant - (on DESKTOP-72504AI)
// Created Date:    23/07/2025 04:02 AM
// Purpose:         Defines the IPlotDocumentDocumentService interface

#region Usings
using ForekBase.Domain.Entities.Common;
using ForekBase.Domain.Entities.ViewModels;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
#endregion

namespace ForekBase.Application.Service.VillagePlotDocument
{
    /// <summary>
    /// Defines the contract for the Plot-Documents related business logic operations.
    /// </summary>
    public interface IPlotDocumentDocumentService
    {
        /// <summary>
        /// Adds a new PlotDocument record asynchronously.
        /// </summary>
        /// <param name="plotDocumentViewModel">The PlotDocument view model containing PlotDocument details to add.</param>
        /// <returns>
        /// A <see cref="ValidationResponse"/> indicating the result of the operation, including any validation errors.
        /// </returns>
        Task<ValidationResponse> AddPlotDocumentAsync(PlotDocumentViewModel plotDocumentViewModel);

        /// <summary>
        /// Updates an existing PlotDocument asynchronously.
        /// </summary>
        /// <param name="plotDocumentViewModel">The PlotDocument view model containing updated PlotDocument details.</param>
        /// <returns>
        /// A <see cref="ValidationResponse"/> indicating the result of the operation, including any validation errors.
        /// </returns>
        Task<ValidationResponse> UpdatePlotDocumentAsync(PlotDocumentViewModel plotDocumentViewModel);

        /// <summary>
        /// Deletes an existing PlotDocument asynchronously.
        /// </summary>
        /// <param name="plotDocumentViewModel">The PlotDocument view model representing the PlotDocument to delete.</param>
        /// <returns>
        /// A <see cref="ValidationResponse"/> indicating the result of the operation, including any validation errors.
        /// </returns>
        Task<ValidationResponse> DeletePlotDocumentAsync(PlotDocumentViewModel plotDocumentViewModel);

        /// <summary>
        /// Retrieves all PlotDocuments asynchronously.
        /// </summary>
        /// <returns>
        /// A task that represents the asynchronous operation. The task result contains a collection of <see cref="PlotDocumentDocumentViewModel"/>.
        /// </returns>
        Task<IEnumerable<PlotDocumentViewModel>> GetAllPlotDocumentsAsync();

        /// <summary>
        /// Retrieves a specific PlotDocument by its unique identifier asynchronously.
        /// </summary>
        /// <param name="Id">The unique identifier of the PlotDocument.</param>
        /// <returns>
        /// A task that represents the asynchronous operation. The task result contains the matching <see cref="PlotDocumentDocumentViewModel"/>, if found.
        /// </returns>
        Task<PlotDocumentViewModel> GetPlotDocumentByIdAsync(Guid Id);
    }
}
