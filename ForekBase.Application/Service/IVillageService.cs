// <copyright file="IVillage.cs" company="Forek ICT Services">
//     Copyright © Forek ICT Services.
// </copyright>
// Created By:      Itumeleng Oliphant - (on DESKTOP-72504AI)
// Created Date:    08/04/2025 18:56 PM
// Purpose:         Defines the IVillage service

#region Usings
using ForekBase.Domain.Entities.Common;
using ForekBase.Domain.Entities.ViewModels;
using ForekBase.Domain.Entities.ViewModels.Village;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
#endregion

namespace ForekBase.Application.Service
{
    /// <summary>
    /// Provides methods for managing village entities.
    /// </summary>
    public interface IVillageService
    {
        /// <summary>
        /// Retrieves a specific village by its unique identifier.
        /// </summary>
        /// <param name="id">The unique identifier of the village.</param>
        /// <returns>A task that represents the asynchronous operation. The task result contains the <see cref="VillageViewModel"/> of the specified village.</returns>
        Task<VillageViewModel> GetVillageAsync(Guid id);

        /// <summary>
        /// Retrieves all villages.
        /// </summary>
        /// <returns>A task that represents the asynchronous operation. The task result contains a collection of <see cref="VillageViewModel"/> instances.</returns>
        Task<IEnumerable<VillageViewModel>> GetAllVillagesAsync();

        /// <summary>
        /// Creates a new village.
        /// </summary>
        /// <param name="createVillageViewModel">The data required to create a new village.</param>
        /// <returns>A task that represents the asynchronous operation. The task result contains a <see cref="ValidationResponse"/> indicating the result of the creation.</returns>
        Task<ValidationResponse> CreateVillageAsync(CreateVillageViewModel createVillageViewModel);

        /// <summary>
        /// Updates an existing village.
        /// </summary>
        /// <param name="id">The unique identifier of the village to update.</param>
        /// <param name="updateVillageViewModel">The updated data for the village.</param>
        /// <returns>A task that represents the asynchronous operation. The task result contains a <see cref="ValidationResponse"/> indicating the result of the update.</returns>
        Task<ValidationResponse> UpdateVillageAsync(Guid id, UpdateVillageViewModel updateVillageViewModel);

        /// <summary>
        /// Deletes a village by its unique identifier.
        /// </summary>
        /// <param name="id">The unique identifier of the village to delete.</param>
        /// <returns>A task that represents the asynchronous operation. The task result contains a <see cref="ValidationResponse"/> indicating the result of the deletion.</returns>
        Task<ValidationResponse> DeleteVillageAsync(Guid id);

        /// <summary>
        /// Retrieves the name of a Chief by its unique identifier.
        /// </summary>
        /// <param name="id">The unique identifier of the chief.</param>
        /// <returns>The name of the chief, or null if not found.</returns>
        Task<string> GetChiefNameByIdAsync(Guid? id);

        /// <summary>
        /// Asynchronously retrieves villages formatted for selection controls.
        /// </summary>
        /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
        /// <returns>
        /// A task that represents the asynchronous operation. The task result contains a collection of <see cref="SelectViewModel"/> instances.
        /// </returns>
        Task<IEnumerable<SelectViewModel>> GetVillagesForSelectAsync(CancellationToken cancellationToken = default);
        Task<IEnumerable<VillageViewModel>> GetVillagesByHeadsman(Guid headsmanId);
    }

}
