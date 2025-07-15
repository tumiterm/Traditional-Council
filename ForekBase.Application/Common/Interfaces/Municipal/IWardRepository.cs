// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Created By:      IF Oliphant (on IFOliphantPC)
// Created Date:    28/05/2025 16:23 PM
// Purpose:         Defines the IWardRepository Interface

#region Usings
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
#endregion

namespace ForekBase.Application.Common.Interfaces.Municipal
{
    /// <summary>
    /// Represents a repository for managing <see cref="IWardRepository"/> entities.
    /// Extends the generic <see cref="IRepository{T}"/> interface for additional operations specific to Ward.
    /// </summary>
    public interface IWardRepository : IRepository<Domain.Entities.Ward>
    {
        /// <summary>
        /// Updates an existing <see cref="ward"/> entity in the repository.
        /// </summary>
        /// <param name="ward">
        /// The <see cref="ward"/> entity containing the updated data.
        /// </param>
        Task<Domain.Entities.Ward> Update(Domain.Entities.Ward ward);
    }
}
