// <copyright file="IBurialRecordService.cs" company="Forek ICT Services">
//     Copyright © Forek ICT Services.
// </copyright>
// Created By:      Itumeleng Oliphant - (on DESKTOP-72504AI)
// Created Date:    18/06/2025 20:29 PM
// Purpose:         Defines the IBurialRecordService interface

#region Usings
using ForekBase.Domain.Entities.ViewModels;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
#endregion

namespace ForekBase.Application.Service.Burial
{
    /// <summary>
    /// Defines the contract for burial-record related business logic operations.
    /// </summary>
    public interface IBurialRecordService
    {
        /// <summary>
        /// Retrieves all Burial-Record asynchronously.
        /// </summary>
        /// <returns>
        /// A task that represents the asynchronous operation. The task result contains a collection of <see cref="BurialRecordViewModel"/>.
        /// </returns>
        Task<IEnumerable<BurialRecordViewModel>> GetAllBurialRecordsAsync();

        /// <summary>
        /// Retrieves a specific Burial-Record by its unique identifier asynchronously.
        /// </summary>
        /// <param name="Id">The unique identifier of the Burial-Record.</param>
        /// <returns>
        /// A task that represents the asynchronous operation. The task result contains the matching <see cref="BurialRecordViewModel"/>, if found.
        /// </returns>
        Task<BurialRecordViewModel> GetBurialRecordByIdAsync(Guid Id);
    }
}
