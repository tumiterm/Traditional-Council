// <copyright file="IDisputeService.cs" company="Forek ICT Services">
//     Copyright © Forek ICT Services.
// </copyright>
// Created By:      Itumeleng Oliphant - (on DESKTOP-72504AI)
// Created Date:    29/04/2025 16:41 PM
// Purpose:         Defines the IDisputeService

#region Usings
using ForekBase.Domain.Entities.Common;
using ForekBase.Domain.Entities.ViewModels;
using System.Collections.Generic;
using System.Threading.Tasks;
#endregion

namespace ForekBase.Application.Service.Legal
{
    /// <summary>
    /// Defines contract for managing dispute-related operations such as lodging, updating, and retrieving disputes.
    /// </summary>
    public interface IDisputeService
    {
        /// <summary>
        /// Submits a new dispute for registration.
        /// </summary>
        /// <param name="disputeViewModel">The view model containing dispute details.</param>
        /// <returns>
        /// A <see cref="ValidationResponse"/> indicating the success or failure of the operation.
        /// </returns>
        Task<ValidationResponse> LodgeDisputeAsync(DisputeViewModel disputeViewModel);

        /// <summary>
        /// Updates the details of an existing dispute.
        /// </summary>
        /// <param name="disputeViewModel">The view model containing updated dispute information.</param>
        /// <returns>
        /// A <see cref="ValidationResponse"/> indicating the outcome of the update operation.
        /// </returns>
        Task<ValidationResponse> UpdateDisputeAsync(DisputeViewModel disputeViewModel);

        /// <summary>
        /// Retrieves a list of all registered disputes.
        /// </summary>
        /// <returns>
        /// A collection of <see cref="DisputeViewModel"/> representing existing disputes.
        /// </returns>
        Task<IEnumerable<DisputeViewModel>> GetDisputesAsync();
    }

}
