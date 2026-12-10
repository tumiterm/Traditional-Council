// <copyright file="ICircumcisionInitiateService.cs" company="Forek ICT Services">
//     Copyright © Forek ICT Services.
// </copyright>
// Created By:      Itumeleng Oliphant - (on DESKTOP-72504AI)
// Created Date:    22/06/2025 13:25 PM
// Purpose:         Defines the ICircumcisionInitiateService.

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
    /// The register of the young men a council has registered for initiation.
    /// </summary>
    public interface ICircumcisionInitiateService
    {
        /// <summary>
        /// Registers a resident as an initiate.
        /// </summary>
        /// <param name="circumcisionInitiateViewModel">The initiate to register.</param>
        /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
        /// <returns>A response saying whether he was registered.</returns>
        Task<ValidationResponse> AddCircumcisionInitiateAsync(
            CircumcisionInitiateViewModel circumcisionInitiateViewModel,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Corrects the details of a registration.
        /// </summary>
        /// <param name="circumcisionInitiateViewModel">The initiate, with his corrections.</param>
        /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
        /// <returns>A response saying whether the registration was updated.</returns>
        /// <remarks>
        /// Neither the outcome nor the resident is among the fields this writes. The resident is
        /// what the registration is about and what its council is derived from, so changing him
        /// is registering somebody else; the outcome has its own operation.
        /// </remarks>
        Task<ValidationResponse> UpdateCircumcisionInitiateAsync(
            CircumcisionInitiateViewModel circumcisionInitiateViewModel,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Records how an initiation turned out.
        /// </summary>
        /// <param name="id">The initiate.</param>
        /// <param name="outcome">What happened.</param>
        /// <param name="fatalityDetail">
        /// What happened, where the outcome is a fatality. Required then, and cleared when the
        /// outcome is anything else.
        /// </param>
        /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
        /// <returns>A response saying whether the outcome was recorded.</returns>
        /// <remarks>
        /// Its own operation because recording a death is not editing a record. It arrived
        /// before as two fields on a second view model bound off the edit form, which meant a
        /// clerk correcting a fee could blank a fatality and a fatality could be recorded with
        /// nothing said about it.
        /// </remarks>
        Task<ValidationResponse> SetInitiateOutcomeAsync(
            Guid id,
            eInitiationOutcomes outcome,
            string fatalityDetail,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Withdraws a registration.
        /// </summary>
        /// <param name="circumcisionInitiateViewModel">The registration to withdraw.</param>
        /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
        /// <returns>A response saying whether it was withdrawn.</returns>
        /// <remarks>
        /// A registration recording a fatality is refused, because taking a death off the
        /// register is what the register exists to prevent.
        /// </remarks>
        Task<ValidationResponse> DeleteCircumcisionInitiateAsync(
            CircumcisionInitiateViewModel circumcisionInitiateViewModel,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Lists the initiates this user may see.
        /// </summary>
        /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
        /// <returns>The initiates, or an empty collection.</returns>
        Task<IEnumerable<CircumcisionInitiateViewModel>> GetAllCircumcisionInitiatesAsync(
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Reads one registration.
        /// </summary>
        /// <param name="id">The initiate.</param>
        /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
        /// <returns>
        /// The registration, or <see langword="null"/> when it is not one this user may see.
        /// </returns>
        Task<CircumcisionInitiateViewModel> GetCircumcisionInitiateByIdAsync(
            Guid id,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// The name this application gave an initiate's medical certificate, for the download
        /// action.
        /// </summary>
        /// <param name="id">The initiate.</param>
        /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
        /// <returns>
        /// The stored file name, or <see langword="null"/> when the initiate is not one this
        /// user may see or holds no certificate.
        /// </returns>
        /// <remarks>
        /// Read here rather than carried on the view model, so the name of a health record on
        /// the council's disk never reaches a page. The register used to put it in the query
        /// string of every row's download link, and the file itself sat under <c>wwwroot</c>.
        /// </remarks>
        Task<string> GetMedicalExaminationStoredNameAsync(
            Guid id,
            CancellationToken cancellationToken = default);
    }
}
