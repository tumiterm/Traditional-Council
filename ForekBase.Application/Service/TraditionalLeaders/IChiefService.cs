// <copyright file="IChiefService.cs" company="Forek ICT Services">
//     Copyright © Forek ICT Services.
// </copyright>
// Created By:      Itumeleng Oliphant - (on DESKTOP-72504AI)
// Created Date:    13/06/2025 11:49 AM
// Purpose:         Defines the IChiefService interface

#region Usings
using System.Threading;
using ForekBase.Domain.Entities.Enums;
using ForekBase.Domain.Entities.Common;
using ForekBase.Domain.Entities.ViewModels;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
#endregion

namespace ForekBase.Application.Service.TraditionalLeaders
{
    /// <summary>
    /// Defines the contract for chief-related business logic operations.
    /// </summary>
    public interface IChiefService
    {
        /// <summary>
        /// Adds a new Chief asynchronously.
        /// </summary>
        /// <param name="chiefViewModel">The Chief view model containing Chief details to add.</param>
        /// <returns>
        /// A <see cref="ValidationResponse"/> indicating the result of the operation, including any validation errors.
        /// </returns>
        Task<ValidationResponse> AddChiefAsync(ChiefViewModel chiefViewModel);

        /// <summary>
        /// Updates an existing ServiceProvider asynchronously.
        /// </summary>
        /// <param name="chiefViewModel">The Chief view model containing updated Chief details.</param>
        /// <returns>
        /// A <see cref="ValidationResponse"/> indicating the result of the operation, including any validation errors.
        /// </returns>
        Task<ValidationResponse> UpdateChiefAsync(ChiefViewModel chiefViewModel);

        /// <summary>
        /// Deletes an existing Chief asynchronously.
        /// </summary>
        /// <param name="chiefViewModel">The Chief view model representing the Chief to delete.</param>
        /// <returns>
        /// A <see cref="ValidationResponse"/> indicating the result of the operation, including any validation errors.
        /// </returns>
        Task<ValidationResponse> DeleteChiefAsync(ChiefViewModel chiefViewModel);

        /// <summary>
        /// Retrieves all Chiefs asynchronously.
        /// </summary>
        /// <returns>
        /// A task that represents the asynchronous operation. The task result contains a collection of <see cref="ChiefViewModel"/>.
        /// </returns>
        Task<IEnumerable<ChiefViewModel>> GetAllChiefsAsync(
            string search = null,
            eAppointmentStatus? appointmentStatus = null,
            eTitle? title = null,
            bool includeFormer = false,
            CancellationToken cancellationToken = default);

        /// <summary>Changes a leader's standing, recording why and when.</summary>
        Task<ValidationResponse> SetStatusAsync(Guid id, eAppointmentStatus status, string reason, DateTime? effectiveOn = null, CancellationToken cancellationToken = default);

        /// <summary>Puts a successor forward for a leadership position.</summary>
        Task<ValidationResponse> ProposeSuccessorAsync(ChiefSuccessionViewModel model, CancellationToken cancellationToken = default);

        /// <summary>Settles a proposed succession: recognised, declined or disputed.</summary>
        Task<ValidationResponse> SettleSuccessionAsync(Guid id, eSuccessionStatus status, string recognisedBy, Guid? successorChiefId = null, DateTime? decidedOn = null, CancellationToken cancellationToken = default);

        /// <summary>Returns a position's successions, newest first.</summary>
        Task<IEnumerable<ChiefSuccessionViewModel>> GetSuccessionsAsync(Guid? traditionalCouncilId = null, CancellationToken cancellationToken = default);

        /// <summary>Returns a leader's recorded changes, newest first.</summary>
        Task<IEnumerable<ChiefHistoryEntryViewModel>> GetHistoryAsync(Guid id, CancellationToken cancellationToken = default);

        /// <summary>
        /// Installs a leader into a council's leadership position, which must be vacant.
        /// </summary>
        Task<ValidationResponse> InstallLeaderAsync(Guid traditionalCouncilId, Guid chiefId, string reason, DateTime? effectiveOn = null, CancellationToken cancellationToken = default);

        /// <summary>
        /// Returns what a leader is in charge of: the council they lead, its villages, their
        /// sections and the headmen beneath them.
        /// </summary>
        Task<ChiefJurisdictionViewModel> GetJurisdictionAsync(Guid chiefId, CancellationToken cancellationToken = default);

        /// <summary>
        /// Returns a council leadership position's history, newest first.
        /// </summary>
        Task<IEnumerable<CouncilLeadershipEntryViewModel>> GetLeadershipHistoryAsync(Guid traditionalCouncilId, CancellationToken cancellationToken = default);

        /// <summary>
        /// Returns the council leadership positions that currently have no serving leader.
        /// </summary>
        Task<IEnumerable<SelectViewModel>> GetVacantPositionsAsync(CancellationToken cancellationToken = default);

        /// <summary>
        /// Retrieves a specific Chief by its unique identifier asynchronously.
        /// </summary>
        /// <param name="Id">The unique identifier of the Chief.</param>
        /// <returns>
        /// A task that represents the asynchronous operation. The task result contains the matching <see cref="ChiefViewModel"/>, if found.
        /// </returns>
        Task<ChiefViewModel> GetChiefByIdAsync(Guid Id);
    }
}
