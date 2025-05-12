// <copyright file="IHearingService.cs" company="Forek ICT Services">
//     Copyright © Forek ICT Services.
// </copyright>
// Created By:      Itumeleng Oliphant - (on DESKTOP-72504AI)
// Created Date:    12/05/2025 01:56 PM
// Purpose:         Defines the IDisciplinaryActionService

#region Usings
using ForekBase.Domain.Entities.Common;
using ForekBase.Domain.Entities.ViewModels.Legal;
using System;
using System.Collections;
using System.Threading.Tasks;
#endregion

namespace ForekBase.Application.Service.Legal
{
    /// <summary>
    /// Defines the contract for managing disciplinary actions, including logging, updating, and retrieving them.
    /// </summary>
    public interface IDisciplinaryActionService
    {
        /// <summary>
        /// Logs a new disciplinary action based on the provided data.
        /// </summary>
        /// <param name="disciplinaryActionViewModel">The view model containing the details of the disciplinary action to log.</param>
        /// <returns>
        /// A <see cref="ValidationResponse"/> indicating the success or failure of the operation.
        /// </returns>
        Task<ValidationResponse> LogDisciplinaryActionAsync(DisciplinaryActionViewModel disciplinaryActionViewModel);

        /// <summary>
        /// Updates an existing disciplinary action with new information.
        /// </summary>
        /// <param name="disciplinaryActionViewModel">The view model containing updated details of the disciplinary action.</param>
        /// <returns>
        /// A <see cref="ValidationResponse"/> indicating the success or failure of the update operation.
        /// </returns>
        Task<ValidationResponse> UpdateDisciplinaryActionAsync(DisciplinaryActionViewModel disciplinaryActionViewModel);

        /// <summary>
        /// Retrieves a disciplinary action based on the associated hearing ID.
        /// </summary>
        /// <param name="hearingId">The unique identifier of the hearing linked to the disciplinary action.</param>
        /// <returns>
        /// A <see cref="DisciplinaryActionViewModel"/> containing the details of the disciplinary action.
        /// </returns>
        Task<DisciplinaryActionViewModel> GetDisciplinaryAction(Guid hearingId);

        /// <summary>
        /// Retrieves all disciplinary actions recorded within a specific village context.
        /// </summary>
        /// <returns>
        /// A collection of disciplinary actions for the village.
        /// </returns>
        Task<IEnumerable> GetAllDisciplinaryActionsPerVillage();
    }
}
