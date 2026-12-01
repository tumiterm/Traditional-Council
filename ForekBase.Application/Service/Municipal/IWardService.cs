// <copyright file="IWardService.cs" company="Forek ICT Services">
//     Copyright © Forek ICT Services.
// </copyright>
// Created By:      Itumeleng Oliphant - (on DESKTOP-72504AI)
// Created Date:    28/05/2025 16:01 PM
// Purpose:         Defines the IWardService

#region Usings
using ForekBase.Domain.Entities.Common;
using ForekBase.Domain.Entities.ViewModels;
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
#endregion

namespace ForekBase.Application.Service.Municipal
{
    /// <summary>
    /// Defines the contract for ward-related business logic operations.
    /// </summary>
    public interface IWardService
    {
        /// <summary>
        /// Adds a new ServiceProvider asynchronously.
        /// </summary>
        /// <param name="wardViewModel">The ward view model containing ward details to add.</param>
        /// <returns>
        /// A <see cref="ValidationResponse"/> indicating the result of the operation, including any validation errors.
        /// </returns>
        Task<ValidationResponse> AddWardAsync(WardViewModel wardViewModel, CancellationToken cancellationToken = default);

        /// <summary>
        /// Retrieves a specific ward by its unique identifier asynchronously.
        /// </summary>
        /// <param name="id">The unique identifier of the ward.</param>
        /// <returns>
        /// A task that represents the asynchronous operation. The task result contains the matching <see cref="WardViewModel"/>, if found.
        /// </returns>
        Task<WardViewModel> GetWardByIdAsync(Guid id, CancellationToken cancellationToken = default);

        /// <summary>
        /// Retrieves all wards asynchronously.
        /// </summary>
        /// <returns>
        /// A task that represents the asynchronous operation. The task result contains a collection of <see cref="WardViewModel"/>.
        /// </returns>
        Task<IEnumerable<WardViewModel>> GetAllWardsAsync(bool includeInactive = false, CancellationToken cancellationToken = default);

        /// <summary>Takes a ward out of use, keeping the record.</summary>
        /// <param name="id">The ward's unique identifier.</param>
        /// <param name="cancellationToken">A token to observe while waiting.</param>
        Task<ValidationResponse> DeactivateWardAsync(Guid id, CancellationToken cancellationToken = default);

        /// <summary>
        /// Retrieves a specific ward by its unique municpality identifier asynchronously.
        /// </summary>
        /// <param name="municipalityId">The unique identifier of the municipality.</param>
        /// <returns>
        /// A task that represents the asynchronous operation. The task result contains the matching <see cref="WardViewModel"/>, if found.
        /// </returns>
        Task<IEnumerable<WardViewModel>> GetWardsByMunicipality(Guid municipalityId, CancellationToken cancellationToken = default);

        /// <summary>
        /// Updates an existing ward asynchronously.
        /// </summary>
        /// <param name="wardViewModel">The ward view model containing updated ward details.</param>
        /// <returns>
        /// A <see cref="ValidationResponse"/> indicating the result of the operation, including any validation errors.
        /// </returns>
        Task<ValidationResponse> UpdateWardAsync(WardViewModel wardViewModel, CancellationToken cancellationToken = default);

        /// <summary>
        /// Retrieves a simplified list of wards for use in dropdowns.
        /// </summary>
        Task<IEnumerable<SelectViewModel>> GetWardsForSelectAsync(CancellationToken cancellationToken = default);
    }
}
