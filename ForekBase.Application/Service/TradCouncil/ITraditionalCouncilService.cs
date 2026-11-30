// <copyright file="ITraditionalCouncil.cs" company="Forek ICT Services">
//     Copyright © Forek ICT Services.
// </copyright>
// Created By:      Itumeleng Oliphant - (on DESKTOP-72504AI)
// Created Date:    20/04/2025 19:42 PM
// Purpose:         Defines the ITraditionalCouncil interface

#region Usings
using ForekBase.Domain.Entities.Common;
using ForekBase.Domain.Entities.Enums;
using ForekBase.Domain.Entities.ViewModels;
using ForekBase.Domain.Entities.ViewModels.Family;
using ForekBase.Domain.Entities.ViewModels.TradCouncil;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
#endregion

namespace ForekBase.Application.Service.TradCouncil
{
    /// <summary>
    /// Defines methods for managing traditional council, including creation, deletion, updating, and retrieval operations.
    /// </summary>
    public interface ITraditionalCouncilService
    {
        /// <summary>
        /// Deactivates a Traditional Council, retaining every historical record.
        /// </summary>
        /// <param name="id">The unique identifier of the council to deactivate.</param>
        /// <param name="reason">Why the council is being taken out of operation. Required.</param>
        /// <returns>
        /// A <see cref="ValidationResponse"/> indicating the result of the operation.
        /// </returns>
        /// <remarks>
        /// Nothing is removed. A council is the root of villages, plots, members, levies and
        /// burials, so taking it out of operation is a status change.
        /// </remarks>
        Task<ValidationResponse> DeleteTraditionalCouncilAsync(Guid id, string reason);

        /// <summary>
        /// Sets a council's administrative standing: active, suspended or deactivated.
        /// </summary>
        /// <param name="id">The unique identifier of the council.</param>
        /// <param name="status">The standing to move the council to.</param>
        /// <param name="reason">
        /// Why the change is being made. Required when suspending or deactivating.
        /// </param>
        /// <returns>
        /// A <see cref="ValidationResponse"/> indicating the result of the operation.
        /// </returns>
        Task<ValidationResponse> SetStatusAsync(Guid id, eCouncilStatus status, string reason);

        /// <summary>
        /// Adds a new Traditional Council using the provided view model.
        /// </summary>
        /// <param name="model">The view model containing details of the model to be added.</param>
        /// <returns>
        /// A <see cref="ValidationResponse"/> indicating the result of the add operation.
        /// </returns>
        Task<ValidationResponse> AddTraditionalCouncilAsync(TraditionalCouncilViewModel model);

        /// <summary>
        /// Updates an existing Traditional Council with the provided view model.
        /// </summary>
        /// <param name="model">The view model containing updated Traditional Council information.</param>
        /// <returns>
        /// A <see cref="ValidationResponse"/> indicating the result of the update operation.
        /// </returns>
        Task<ValidationResponse> UpdateTraditionalCouncilAsync(TraditionalCouncilViewModel model);

        /// <summary>
        /// Retrieves a collection of all traditional councils.
        /// </summary>
        /// <returns>A task that represents the asynchronous operation. The task result contains a collection of <see cref="TraditionalCouncilViewModel"/>.</returns>
        Task<IEnumerable<TraditionalCouncilViewModel>> GetTraditionalCouncilsAsync();

        /// <summary>
        /// Retrieves a specific traditional council by its unique identifier.
        /// </summary>
        /// <param name="id">The unique identifier of the traditional council.</param>
        /// <returns>A task that represents the asynchronous operation. The task result contains the corresponding <see cref="TraditionalCouncilViewModel"/>.</returns>
        Task<TraditionalCouncilViewModel> GetTraditionalCouncilAsync(Guid id);

        /// <summary>
        /// Retrieves the traditional council associated with a specific village.
        /// </summary>
        /// <param name="villageId">The unique identifier of the village.</param>
        /// <returns>A task that represents the asynchronous operation. The task result contains the corresponding <see cref="TraditionalCouncilViewModel"/>.</returns>
        Task<TraditionalCouncilViewModel> GetTraditionalCouncilByVillageIdAsync(Guid villageId);

        /// <summary>
        /// Retrieves a collection of traditional councils formatted for selection controls (e.g., dropdowns).
        /// </summary>
        /// <param name="cancellationToken">A cancellation token that can be used to cancel the operation.</param>
        /// <returns>A task that represents the asynchronous operation. The task result contains a collection of <see cref="SelectViewModel"/> items.</returns>
        Task<IEnumerable<SelectViewModel>> GetTraditionalCouncilsForSelectAsync(CancellationToken cancellationToken = default);

    }
}
