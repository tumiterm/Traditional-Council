// <copyright file="IPlotHistoryService.cs" company="Forek ICT Services">
//     Copyright © Forek ICT Services.
// </copyright>
// Created By:      Itumeleng Oliphant - (on DESKTOP-72504AI)
// Created Date:    23/07/2025 11:41 AM
// Purpose:         Defines the IPlotHistoryService interface

#region Usings
using ForekBase.Domain.Entities.ViewModels;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
#endregion

namespace ForekBase.Application.Service.VillagePlot
{
    /// <summary>
    /// Defines the contract for the Plot-History related business logic operations.
    /// </summary>
    public interface IPlotHistoryService
    {
        /// <summary>
        /// Retrieves all Plots with their history asynchronously.
        /// </summary>
        /// <returns>
        /// A task that represents the asynchronous operation. The task result contains a collection of <see cref="PlotHistoryViewModel"/>.
        /// </returns>
        Task<IEnumerable<PlotHistoryViewModel>> GetPlotHistoryListAsync();

        /// <summary>
        /// Retrieves a specific Plot-History by its unique identifier asynchronously.
        /// </summary>
        /// <param name="Id">The unique identifier of the Plot-History.</param>
        /// <returns>
        /// A task that represents the asynchronous operation. The task result contains the matching <see cref="PlotHistoryViewModel"/>, if found.
        /// </returns>
        Task<PlotHistoryViewModel> GetPlotHistoryByIdAsync(Guid Id);
    }
}
