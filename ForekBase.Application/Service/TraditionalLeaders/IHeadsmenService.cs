// <copyright file="IHeadsmenService.cs" company="Forek ICT Services">
//     Copyright © Forek ICT Services.
// </copyright>
// Created By:      Itumeleng Oliphant - (on DESKTOP-72504AI)
// Created Date:    30/05/2025 03:46 AM
// Purpose:         Defines the IHeadsmenService service

#region Usings
using ForekBase.Domain.Entities.Common;
using ForekBase.Domain.Entities.ViewModels;
using ForekBase.Domain.Entities.ViewModels.TraditionalLeaders;
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
#endregion

namespace ForekBase.Application.Service.TraditionalLeaders
{
    /// <summary>
    /// Provides operations related to managing headsmen entities.
    /// </summary>
    public interface IHeadsmenService
    {
        /// <summary>
        /// Adds a new headsman record asynchronously.
        /// </summary>
        /// <param name="headsmenViewModel">The headsman details to add.</param>
        /// <returns>A <see cref="ValidationResponse"/> indicating the result of the operation.</returns>
        Task<ValidationResponse> AddHeadsmenAsync(HeadsmenViewModel headsmenViewModel);

        /// <summary>
        /// Retrieves all headsmen records asynchronously.
        /// </summary>
        /// <returns>A list of <see cref="HeadsmenViewModel"/> containing all headsmen.</returns>
        Task<IEnumerable<HeadsmenViewModel>> GetHeadsmenAsync();

        /// <summary>
        /// Retrieves a headsman record by its unique identifier asynchronously.
        /// </summary>
        /// <param name="id">The unique identifier of the headsman.</param>
        /// <returns>A <see cref="HeadsmenViewModel"/> representing the requested headsman.</returns>
        Task<HeadsmenViewModel> GetHeadsmenByIdAsync(Guid id);

        /// <summary>
        /// Updates an existing headsman record asynchronously.
        /// </summary>
        /// <param name="headsmenViewModel">The updated headsman details.</param>
        /// <returns>A <see cref="ValidationResponse"/> indicating the result of the update operation.</returns>
        Task<ValidationResponse> UpdateHeadsmen(HeadsmenViewModel headsmenViewModel);

        /// <summary>
        /// Retrieves a simplified list of headsmen for use in dropdowns.
        /// </summary>
        Task<IEnumerable<SelectViewModel>> GetHeadsmanForSelectAsync(CancellationToken cancellationToken = default);
    }

}
