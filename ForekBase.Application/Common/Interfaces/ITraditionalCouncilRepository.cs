// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Created By:      IF Oliphant (on IFOliphantPC)
// Created Date:    20/04/2025 18:31 PM
// Purpose:         Defines the ITraditionalCouncilRepository Interface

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
    /// Represents a repository for managing <see cref="ITraditionalCouncilRepository"/> entities.
    /// Extends the generic <see cref="IRepository{T}"/> interface for additional operations specific to Traditional Councils.
    /// </summary>
    public interface ITraditionalCouncilRepository : IRepository<Domain.Entities.TraditionalCouncil>
    {
        /// <summary>
        /// Updates an existing <see cref="TraditionalCouncil"/> entity in the repository.
        /// </summary>
        /// <param name="traditionalCouncil">
        /// The <see cref="TraditionalCouncil"/> entity containing the updated data.
        /// </param>
        Task<Domain.Entities.TraditionalCouncil> Update(Domain.Entities.TraditionalCouncil traditionalCouncil);
    }
}
