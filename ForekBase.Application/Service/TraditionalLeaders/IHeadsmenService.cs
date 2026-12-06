// <copyright file="IHeadsmenService.cs" company="Forek ICT Services">
//     Copyright © Forek ICT Services.
// </copyright>
// Created By:      Itumeleng Oliphant - (on DESKTOP-72504AI)
// Created Date:    30/05/2025 03:46 AM
// Purpose:         Defines the IHeadsmenService service

#region Usings
using ForekBase.Domain.Entities.Common;
using ForekBase.Domain.Entities.Enums;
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

        /// <summary>
        /// Records a change in a headman's standing, releasing their jurisdictions when the
        /// standing ends the tenure.
        /// </summary>
        /// <param name="id">The headman.</param>
        /// <param name="status">The standing to record.</param>
        /// <param name="reason">Why. Required when the standing ends the tenure.</param>
        /// <param name="effectiveOn">When it took effect. Defaults to today.</param>
        /// <param name="authority">Under whose authority, where one applies.</param>
        /// <param name="cancellationToken">A token to observe while waiting.</param>
        /// <returns>A <see cref="ValidationResponse"/> describing the outcome.</returns>
        /// <remarks>
        /// The module had no such path: a standing could only be changed on the edit form,
        /// which moved the column alone. This moves the standing, <c>IsActive</c>, the
        /// jurisdictions and the history together, in one save.
        /// </remarks>
        Task<ValidationResponse> SetStatusAsync(
            Guid id,
            eAppointmentStatus status,
            string reason,
            DateTime? effectiveOn = null,
            string authority = null,
            CancellationToken cancellationToken = default);

        /// <summary>Returns a headman's recorded history, oldest first.</summary>
        /// <param name="id">The headman.</param>
        /// <param name="cancellationToken">A token to observe while waiting.</param>
        /// <returns>The recorded changes.</returns>
        Task<IEnumerable<HeadsmanChangeViewModel>> GetHistoryAsync(
            Guid id, CancellationToken cancellationToken = default);
    }

}
