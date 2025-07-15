// <copyright file="IFamilyService.cs" company="Forek ICT Services">
//     Copyright © Forek ICT Services.
// </copyright>
// Created By:      Itumeleng Oliphant - (on DESKTOP-72504AI)
// Created Date:    05/04/2025 19:23 PM
// Purpose:         Defines the IFamilyService interface

#region Usings
using ForekBase.Domain.Entities;
using ForekBase.Domain.Entities.Common;
using ForekBase.Domain.Entities.ViewModels.Family;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
#endregion

namespace ForekBase.Application.Service.Fam
{
    /// <summary>
    /// Defines methods for managing families, including creation, deletion, updating, and retrieval operations.
    /// </summary>
    public interface IFamilyService
    {
        /// <summary>
        /// Deletes a family record based on the specified family ID.
        /// </summary>
        /// <param name="familyId">The unique identifier of the family to be deleted.</param>
        /// <returns>
        /// A <see cref="ValidationResponse"/> indicating the result of the delete operation.
        /// </returns>
        Task<ValidationResponse> DeleteFamilyAsync(Guid familyId);

        /// <summary>
        /// Adds a new family using the provided family view model.
        /// </summary>
        /// <param name="familyViewModel">The view model containing details of the family to be added.</param>
        /// <returns>
        /// A <see cref="ValidationResponse"/> indicating the result of the add operation.
        /// </returns>
        Task<ValidationResponse> AddFamilyAsync(FamilyViewModel familyViewModel);

        /// <summary>
        /// Updates an existing family with the provided family view model.
        /// </summary>
        /// <param name="familyViewModel">The view model containing updated family information.</param>
        /// <returns>
        /// A <see cref="ValidationResponse"/> indicating the result of the update operation.
        /// </returns>
        Task<ValidationResponse> UpdateFamilyAsync(FamilyViewModel familyViewModel);

        /// <summary>
        /// Retrieves a list of families, optionally filtered by village ID and/or family identifier.
        /// </summary>
        /// <param name="villageId">The optional ID of the village to filter families by.</param>
        /// <param name="familyIdentifier">An optional family identifier to filter results.</param>
        /// <returns>
        /// A task representing the asynchronous operation, with a collection of <see cref="FamilyViewModel"/> as the result.
        /// </returns>
        Task<IEnumerable<FamilyViewModel>> GetFamiliesAsync(Guid? villageId = null, string familyIdentifier = null);
        Task<FamilyViewModel> GetFamilyAsync(Guid familyId);
    }
}
