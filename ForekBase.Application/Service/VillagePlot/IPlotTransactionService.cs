// <copyright file="IPlotTransactionTransactionService.cs" company="Forek ICT Services">
//     Copyright © Forek ICT Services.
// </copyright>
// Created By:      Itumeleng Oliphant - (on DESKTOP-72504AI)
// Created Date:    24/07/2025 03:48 AM
// Purpose:         Defines the IPlotTransactionService interface

#region Usings
using ForekBase.Domain.Entities.Common;
using ForekBase.Domain.Entities.ViewModels;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
#endregion

namespace ForekBase.Application.Service.VillagePlotTransaction
{
    /// <summary>
    /// Defines the contract for the PlotTransaction related business logic operations.
    /// </summary>
    public interface IPlotTransactionService
    {
        /// <summary>
        /// Adds a new PlotTransaction record asynchronously.
        /// </summary>
        /// <param name="plotTransactionViewModel">The PlotTransaction view model containing PlotTransaction details to add.</param>
        /// <returns>
        /// A <see cref="ValidationResponse"/> indicating the result of the operation, including any validation errors.
        /// </returns>
        Task<ValidationResponse> AddPlotTransactionAsync(PlotTransactionViewModel plotTransactionViewModel);

        /// <summary>
        /// Updates an existing PlotTransaction asynchronously.
        /// </summary>
        /// <param name="plotTransactionViewModel">The PlotTransaction view model containing updated PlotTransaction details.</param>
        /// <returns>
        /// A <see cref="ValidationResponse"/> indicating the result of the operation, including any validation errors.
        /// </returns>
        Task<ValidationResponse> UpdatePlotTransactionAsync(PlotTransactionViewModel plotTransactionViewModel);

        /// <summary>
        /// Deletes an existing PlotTransaction asynchronously.
        /// </summary>
        /// <param name="plotTransactionViewModel">The PlotTransaction view model representing the PlotTransaction to delete.</param>
        /// <returns>
        /// A <see cref="ValidationResponse"/> indicating the result of the operation, including any validation errors.
        /// </returns>
        Task<ValidationResponse> DeletePlotTransactionAsync(PlotTransactionViewModel plotTransactionViewModel);

        /// <summary>
        /// Retrieves all PlotTransactions asynchronously.
        /// </summary>
        /// <returns>
        /// A task that represents the asynchronous operation. The task result contains a collection of <see cref="PlotTransactionViewModel"/>.
        /// </returns>
        Task<IEnumerable<PlotTransactionViewModel>> GetAllPlotTransactionsAsync();

        /// <summary>
        /// Retrieves a specific PlotTransaction by its unique identifier asynchronously.
        /// </summary>
        /// <param name="Id">The unique identifier of the PlotTransaction.</param>
        /// <returns>
        /// A task that represents the asynchronous operation. The task result contains the matching <see cref="PlotTransactionViewModel"/>, if found.
        /// </returns>
        Task<PlotTransactionViewModel> GetPlotTransactionByIdAsync(Guid Id);
    }
}
