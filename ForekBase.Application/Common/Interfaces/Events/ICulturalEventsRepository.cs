// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Created By:      IF Oliphant (on IFOliphantPC)
// Created Date:    16/07/2025 15:14 PM
// Purpose:         Defines the ICulturalEventsRepository Interface

#region Usings
using ForekBase.Domain.Entities;
using ForekBase.Domain.Entities.Events;
using System.Threading.Tasks;
#endregion

namespace ForekBase.Application.Common.Interfaces.Events
{
    /// <summary>
    /// Represents a repository for managing <see cref="CulturalEvent"/> entities.
    /// Extends the generic <see cref="IRepository{T}"/> interface for additional operations specific to Cultural Events.
    /// </summary>
    public interface ICulturalEventsRepository : IRepository<CulturalEvent>
    {
        /// <summary>
        /// Updates an existing <see cref="CulturalEvent"/> entity in the repository.
        /// </summary>
        /// <param name="culturalEvent">
        /// The <see cref="CulturalEvent"/> entity containing the updated data.
        /// </param>
        Task<CulturalEvent> Update(CulturalEvent culturalEvent);
    }
}
