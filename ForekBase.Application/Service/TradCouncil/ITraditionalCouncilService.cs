// <copyright file="ITraditionalCouncil.cs" company="Forek ICT Services">
//     Copyright © Forek ICT Services.
// </copyright>
// Created By:      Itumeleng Oliphant - (on DESKTOP-72504AI)
// Created Date:    20/04/2025 19:42 PM
// Purpose:         Defines the ITraditionalCouncil interface

#region Usings
using ForekBase.Domain.Entities.Common;
using ForekBase.Domain.Entities.ViewModels.Family;
using ForekBase.Domain.Entities.ViewModels.TradCouncil;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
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
        /// Deletes a Traditional Council record based on the specified Traditional Council Id.
        /// </summary>
        /// <param name="id">The unique identifier of the family to be deleted.</param>
        /// <returns>
        /// A <see cref="ValidationResponse"/> indicating the result of the delete operation.
        /// </returns>
        Task<ValidationResponse> DeleteTraditionalCouncilAsync(Guid id);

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
        /// Retrieves a list of Traditional Council.
        /// </summary>
        /// <returns>
        /// A task representing the asynchronous operation, with a collection of <see cref="TraditionalCouncilViewModel"/> as the result.
        /// </returns>
        Task<IEnumerable<TraditionalCouncilViewModel>> GetTraditionalCouncilsAsync();
        Task<TraditionalCouncilViewModel> GetTraditionalCouncilAsync(Guid id);
        Task<TraditionalCouncilViewModel> GetTraditionalCouncilByVillageIdAsync(Guid villageId);
    }
}
