// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Created By:      IF Oliphant (on IFOliphantPC)
// Created Date:    21/Jun/2025 03:15 AM
// Purpose:         Defines the ILevyRepository Interface

#region Usings
using ForekBase.Domain.Entities.Finance;
using System.Threading.Tasks;
#endregion

namespace ForekBase.Application.Common.Interfaces.Finance
{
    /// <summary>
    /// Represents a repository for managing <see cref="Levy"/> entities.
    /// Extends the generic <see cref="IRepository{T}"/> interface for additional operations specific to the Levy.
    /// </summary>
    public interface ILevyRepository : IRepository<Levy>
    {
        /// <summary>
        /// Updates an existing <see cref="Levy"/> entity in the repository.
        /// </summary>
        /// <param name="levy">
        /// The <see cref="Levy"/> entity containing the updated data.
        /// </param>
        Task<Levy> Update(Levy levy);
    }
}
