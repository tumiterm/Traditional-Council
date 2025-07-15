// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Created By:      IF Oliphant (on IFOliphantPC)
// Created Date:    03/Jul/2025 23:56 PM
// Purpose:         Defines the ISpazaHawkerRepository Interface

#region Usings
using ForekBase.Domain.Entities;
using ForekBase.Domain.Entities.Trading;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
#endregion

namespace ForekBase.Application.Common.Interfaces.Trading
{
    /// <summary>
    /// Represents a repository for managing <see cref="SpazaHawker"/> entities.
    /// Extends the generic <see cref="IRepository{T}"/> interface for additional operations specific to trading.
    /// </summary>
    public interface ISpazaHawkerRepository : IRepository<SpazaHawker>
    {
        /// <summary>
        /// Updates an existing <see cref="SpazaHawker"/> entity in the repository.
        /// </summary>
        /// <param name="spazaHawker">
        /// The <see cref="SpazaHawker"/> entity containing the updated data.
        /// </param>
        Task<SpazaHawker> Update(SpazaHawker spazaHawker);
    }
}
