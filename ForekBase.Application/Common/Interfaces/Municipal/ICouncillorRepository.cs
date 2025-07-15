// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Created By:      IF Oliphant (on IFOliphantPC)
// Created Date:    28/05/2025 16:22 PM
// Purpose:         Defines the ICouncillorRepository Interface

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
    /// Represents a repository for managing <see cref="ICouncillorRepository"/> entities.
    /// Extends the generic <see cref="IRepository{T}"/> interface for additional operations specific to Councillor.
    /// </summary>
    public interface ICouncillorRepository : IRepository<Domain.Entities.Councillor>
    {
        /// <summary>
        /// Updates an existing <see cref="councillor"/> entity in the repository.
        /// </summary>
        /// <param name="councillor">
        /// The <see cref="councillor"/> entity containing the updated data.
        /// </param>
        Task<Domain.Entities.Councillor> Update(Domain.Entities.Councillor councillor);
    }
}
