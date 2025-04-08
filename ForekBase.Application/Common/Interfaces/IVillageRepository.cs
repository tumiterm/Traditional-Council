// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Created By:      IF Oliphant (on IFOliphantPC)
// Created Date:    08/04/2025 23:15 PM
// Purpose:         Defines the IVillageRepository Interface

#region Usings
using ForekBase.Domain.Entities;
using System.Threading.Tasks;
#endregion

namespace ForekBase.Application.Common.Interfaces
{
    /// <summary>
    /// Represents a repository for managing <see cref="Village"/> entities.
    /// Extends the generic <see cref="IRepository{T}"/> interface for additional operations specific to villages.
    /// </summary>
    public interface IVillageRepository : IRepository<Village>
    {
        /// <summary>
        /// Updates an existing <see cref="Village"/> entity in the repository.
        /// </summary>
        /// <param name="village">
        /// The <see cref="Village"/> entity containing the updated data.
        /// </param>
        Task<Village> Update(Village village);

    }
}
