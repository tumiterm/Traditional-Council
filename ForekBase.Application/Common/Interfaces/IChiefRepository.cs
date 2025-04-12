// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Created By:      IF Oliphant (on IFOliphantPC)
// Created Date:    01/01/2025 15:44 PM
// Purpose:         Defines the IChiefRepository Interface

#region Usings
using ForekBase.Domain.Entities;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
#endregion

namespace ForekBase.Application.Common.Interfaces
{
    /// <summary>
    /// Represents a repository for managing <see cref="Chief"/> entities.
    /// Extends the generic <see cref="IRepository{T}"/> interface for additional operations specific to chiefs.
    /// </summary>
    public interface IChiefRepository : IRepository<Chief>
    {
        /// <summary>
        /// Updates an existing <see cref="Chief"/> entity in the repository.
        /// </summary>
        /// <param name="chief">
        /// The <see cref="Chief"/> entity containing the updated data.
        /// </param>
        Task<Chief> Update(Chief chief);

    }
}
