// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Purpose:         Defines the ICulturalCeremonyTypeService interface.

#region Usings
using ForekBase.Domain.Entities.Common;
using ForekBase.Domain.Entities.ViewModels;
using ForekBase.Domain.Entities.ViewModels.Events;

using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
#endregion

namespace ForekBase.Application.Service.Events
{
    /// <summary>
    /// Maintains the kinds of ceremony a council's villages hold.
    /// </summary>
    /// <remarks>
    /// The list used to be an enum, so this interface is what makes "configurable" true rather
    /// than merely stated: without a way to add, rename, reorder and retire a ceremony, the
    /// table behind it would be an enum with a slower lookup.
    /// </remarks>
    public interface ICulturalCeremonyTypeService
    {
        /// <summary>
        /// Gets every ceremony this council can see, retired ones included.
        /// </summary>
        /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
        /// <returns>The ceremonies, in the order a council lists them.</returns>
        Task<IEnumerable<CulturalCeremonyTypeViewModel>> GetAllCeremoniesAsync(
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Gets the ceremonies offered when registering an event.
        /// </summary>
        /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
        /// <returns>The ceremonies still in use, in the order a council lists them.</returns>
        /// <remarks>
        /// Retired ceremonies are left out, which is what retiring one does. Events that
        /// already name a retired ceremony keep it.
        /// </remarks>
        Task<IEnumerable<SelectViewModel>> GetCeremoniesForSelectAsync(
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Adds a ceremony to this council's list.
        /// </summary>
        /// <param name="model">The ceremony to add.</param>
        /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
        /// <returns>The outcome, and the new identifier on the model.</returns>
        Task<ValidationResponse> AddCeremonyAsync(
            CulturalCeremonyTypeViewModel model,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Corrects a ceremony's name, description or place in the list.
        /// </summary>
        /// <param name="model">The ceremony as corrected.</param>
        /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
        /// <returns>The outcome.</returns>
        Task<ValidationResponse> UpdateCeremonyAsync(
            CulturalCeremonyTypeViewModel model,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Takes a ceremony out of use, or puts it back.
        /// </summary>
        /// <param name="id">The ceremony.</param>
        /// <param name="isActive">Whether it should be offered on the event form.</param>
        /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
        /// <returns>The outcome.</returns>
        /// <remarks>
        /// This is how a council says it does not hold a ceremony. Deleting is for a row
        /// nobody has used and nobody else's council relies on; retiring is for everything
        /// else, and it leaves the events that were held readable.
        /// </remarks>
        Task<ValidationResponse> SetCeremonyStandingAsync(
            Guid id,
            bool isActive,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Removes a ceremony this council added and no event names.
        /// </summary>
        /// <param name="id">The ceremony.</param>
        /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
        /// <returns>The outcome.</returns>
        Task<ValidationResponse> DeleteCeremonyAsync(
            Guid id,
            CancellationToken cancellationToken = default);
    }
}
