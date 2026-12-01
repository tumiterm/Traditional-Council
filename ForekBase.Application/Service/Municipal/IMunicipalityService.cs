// <copyright file="IMunicipalityService.cs" company="Forek ICT Services">
//     Copyright © Forek ICT Services.
// </copyright>
// Created By:      Itumeleng Oliphant - (on DESKTOP-72504AI)
// Created Date:    28/05/2025 16:01 PM
// Purpose:         Defines the IMunicipalityService

#region Usings
using ForekBase.Domain.Entities.Common;
using ForekBase.Domain.Entities.ViewModels;
using ForekBase.Domain.Entities.ViewModels.Municipal;
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
#endregion

namespace ForekBase.Application.Service.Municipal
{
    /// <summary>
    /// Defines methods for managing municipalities, including creation, retrieval, and selection operations.
    /// </summary>
    public interface IMunicipalityService
    {
        /// <summary>
        /// Asynchronously adds a new municipality.
        /// </summary>
        /// <param name="municpalityViewModel">The view model containing municipality details.</param>
        /// <returns>
        /// A task that represents the asynchronous operation. The task result contains a <see cref="ValidationResponse"/> indicating the outcome.
        /// </returns>
        Task<ValidationResponse> AddMunicipalityAsync(MunicipalityViewModel municpalityViewModel, CancellationToken cancellationToken = default);

        /// <summary>
        /// Asynchronously retrieves a municipality by its unique identifier.
        /// </summary>
        /// <param name="id">The unique identifier of the municipality.</param>
        /// <returns>
        /// A task that represents the asynchronous operation. The task result contains a <see cref="MunicipalityViewModel"/> instance.
        /// </returns>
        Task<MunicipalityViewModel> GetMunicipalityByIdAsync(Guid id, CancellationToken cancellationToken = default);

        /// <summary>
        /// Asynchronously retrieves all municipalities.
        /// </summary>
        /// <returns>
        /// A task that represents the asynchronous operation. The task result contains a collection of <see cref="MunicipalityViewModel"/> instances.
        /// </returns>
        Task<IEnumerable<MunicipalityViewModel>> GetAllMunicipalities(bool includeInactive = false, CancellationToken cancellationToken = default);

        /// <summary>
        /// Asynchronously retrieves municipalities formatted for selection controls.
        /// </summary>
        /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
        /// <returns>
        /// A task that represents the asynchronous operation. The task result contains a collection of <see cref="SelectViewModel"/> instances.
        /// </returns>
        Task<IEnumerable<SelectViewModel>> GetMunicipalitiesForSelectAsync(CancellationToken cancellationToken = default);
        Task<MunicipalityViewModel> GetMunicipalityByVillage(Guid villageId, CancellationToken cancellationToken = default);

    }
}
