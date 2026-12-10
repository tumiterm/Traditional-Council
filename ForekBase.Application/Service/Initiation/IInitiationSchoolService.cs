// <copyright file="IInitiationSchoolService.cs" company="Forek ICT Services">
//     Copyright © Forek ICT Services.
// </copyright>
// Created By:      Itumeleng Oliphant - (on DESKTOP-72504AI)
// Created Date:    21/Jun/2025 11:30 AM
// Purpose:         Defines the IInitiationSchoolService.

#region Usings
using ForekBase.Domain.Entities.Common;
using ForekBase.Domain.Entities.Enums;
using ForekBase.Domain.Entities.ViewModels;
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
#endregion

namespace ForekBase.Application.Service.Initiation
{
    /// <summary>
    /// The register of initiation schools a council recognises.
    /// </summary>
    public interface IInitiationSchoolService
    {
        /// <summary>
        /// Registers a new initiation school, pending approval.
        /// </summary>
        /// <param name="initiationSchoolViewModel">The school to register.</param>
        /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
        /// <returns>A response saying whether the school was registered.</returns>
        Task<ValidationResponse> AddInitiationSchoolAsync(
            InitiationSchoolViewModel initiationSchoolViewModel,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Corrects the details of a registered school.
        /// </summary>
        /// <param name="initiationSchoolViewModel">The school, with its corrections.</param>
        /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
        /// <returns>A response saying whether the school was updated.</returns>
        /// <remarks>
        /// Its approval status, approval date and registration date are not among the fields
        /// this writes. All three used to arrive from the form through a two-way AutoMapper
        /// profile, which is how a school could register itself as already approved.
        /// </remarks>
        Task<ValidationResponse> UpdateInitiationSchoolAsync(
            InitiationSchoolViewModel initiationSchoolViewModel,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Approves a school, turns it down, or suspends it.
        /// </summary>
        /// <param name="id">The school.</param>
        /// <param name="status">The decision.</param>
        /// <param name="adminRemarks">
        /// The reason for the decision. Required when turning a school down or suspending it.
        /// </param>
        /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
        /// <returns>A response saying whether the decision was recorded.</returns>
        /// <remarks>
        /// Its own operation, and the only place <c>DateApproved</c> is written. A school with
        /// no permit on file cannot be approved, because the permit is what the approval is
        /// given against.
        /// </remarks>
        Task<ValidationResponse> SetSchoolStatusAsync(
            Guid id,
            eInitiationStatus status,
            string adminRemarks,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Withdraws a school from the register.
        /// </summary>
        /// <param name="initiationSchoolViewModel">The school to withdraw.</param>
        /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
        /// <returns>A response saying whether the school was withdrawn.</returns>
        /// <remarks>
        /// Refused while the school still holds initiates whose initiation is not closed off.
        /// </remarks>
        Task<ValidationResponse> DeleteInitiationSchoolAsync(
            InitiationSchoolViewModel initiationSchoolViewModel,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Lists the schools this user may see.
        /// </summary>
        /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
        /// <returns>The schools, or an empty collection.</returns>
        Task<IEnumerable<InitiationSchoolViewModel>> GetAllInitiationSchoolsAsync(
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Reads one school.
        /// </summary>
        /// <param name="id">The school.</param>
        /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
        /// <returns>
        /// The school, or <see langword="null"/> when it is not one this user may see.
        /// </returns>
        Task<InitiationSchoolViewModel> GetInitiationSchoolByIdAsync(
            Guid id,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Lists the schools an initiate may be placed at.
        /// </summary>
        /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
        /// <returns>The approved, active schools.</returns>
        /// <remarks>
        /// Approved and active only. The picker was filled from every school on the register,
        /// so a clerk was offered schools that had been rejected, suspended or withdrawn.
        /// </remarks>
        Task<IEnumerable<SelectViewModel>> GetInitiationSchoolsForSelectAsync(
            CancellationToken cancellationToken = default);

        /// <summary>
        /// The name this application gave a permit's file, for the download action.
        /// </summary>
        /// <param name="permitDocumentId">The permit document.</param>
        /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
        /// <returns>
        /// The stored file name, or <see langword="null"/> when the permit belongs to no school
        /// this user may see.
        /// </returns>
        /// <remarks>
        /// Here rather than on the view model on purpose. A permit document is reached only
        /// through its school, and a school is council-scoped, so asking for the name through
        /// the school is what makes the council filter decide whether the file may be served.
        /// Carrying the name out to a screen would have put the name of a file on the council's
        /// disk into the page's HTML, which is how the old register linked to permits - and how
        /// a permit became fetchable with no sign-in at all.
        /// </remarks>
        Task<string> GetPermitStoredNameAsync(
            Guid permitDocumentId,
            CancellationToken cancellationToken = default);
    }
}
