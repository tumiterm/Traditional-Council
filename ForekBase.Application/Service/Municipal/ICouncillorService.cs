// <copyright file="ICouncillorService.cs" company="Forek ICT Services">
//     Copyright © Forek ICT Services.
// </copyright>
// Created By:      Itumeleng Oliphant - (on DESKTOP-72504AI)
// Created Date:    30/05/2025 15:18 PM
// Purpose:         Defines the ICouncillorService interface

#region Usings
using ForekBase.Domain.Entities.Common;
using ForekBase.Domain.Entities.Enums;
using ForekBase.Domain.Entities.ViewModels;
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
#endregion

namespace ForekBase.Application.Service.Municipal
{
    /// <summary>
    /// Defines methods for managing municipal councillor records.
    /// </summary>
    public interface ICouncillorService
    {
        /// <summary>
        /// Registers a new councillor.
        /// </summary>
        /// <param name="councillorViewModel">The councillor's details.</param>
        /// <param name="cancellationToken">A token to observe while waiting.</param>
        /// <returns>A <see cref="ValidationResponse"/> indicating the result.</returns>
        Task<ValidationResponse> AddCouncillorAsync(CouncillorViewModel councillorViewModel, CancellationToken cancellationToken = default);

        /// <summary>
        /// Updates a councillor's personal, contact and office details.
        /// </summary>
        /// <param name="councillorViewModel">The updated details.</param>
        /// <param name="cancellationToken">A token to observe while waiting.</param>
        /// <returns>A <see cref="ValidationResponse"/> indicating the result.</returns>
        Task<ValidationResponse> UpdateCouncillorAsync(CouncillorViewModel councillorViewModel, CancellationToken cancellationToken = default);

        /// <summary>
        /// Retrieves a councillor by identifier, or null when there is no such record.
        /// </summary>
        /// <param name="id">The councillor's unique identifier.</param>
        /// <param name="cancellationToken">A token to observe while waiting.</param>
        Task<CouncillorViewModel> GetCouncillorByIdAsync(Guid id, CancellationToken cancellationToken = default);

        /// <summary>
        /// Retrieves councillors, optionally searched and filtered.
        /// </summary>
        /// <param name="search">Free text matched against name, surname, ID number and party.</param>
        /// <param name="municipalityId">Limit to one municipality.</param>
        /// <param name="councillorType">Limit to Ward or PR councillors.</param>
        /// <param name="appointmentStatus">Limit to one appointment status.</param>
        /// <param name="includeFormer">Include councillors no longer active.</param>
        /// <param name="cancellationToken">A token to observe while waiting.</param>
        /// <returns>The matching councillors.</returns>
        Task<IEnumerable<CouncillorViewModel>> GetAllCouncillorsAsync(
            string search = null,
            Guid? municipalityId = null,
            eCouncillorType? councillorType = null,
            eAppointmentStatus? appointmentStatus = null,
            bool includeFormer = false,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Changes a councillor's standing, recording why and when.
        /// </summary>
        /// <param name="id">The councillor's unique identifier.</param>
        /// <param name="status">The standing to move them to.</param>
        /// <param name="reason">Why. Required for anything that takes them out of office.</param>
        /// <param name="effectiveOn">When it took effect. Defaults to today.</param>
        /// <param name="cancellationToken">A token to observe while waiting.</param>
        Task<ValidationResponse> SetStatusAsync(Guid id, eAppointmentStatus status, string reason, DateTime? effectiveOn = null, CancellationToken cancellationToken = default);

        /// <summary>
        /// Returns a councillor's recorded changes and ward assignments, newest first.
        /// </summary>
        /// <param name="id">The councillor's unique identifier.</param>
        /// <param name="cancellationToken">A token to observe while waiting.</param>
        Task<IEnumerable<CouncillorHistoryEntryViewModel>> GetHistoryAsync(Guid id, CancellationToken cancellationToken = default);
    }
}
