// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Created By:      IF Oliphant (on IFOliphantPC)
// Created Date:    29/04/2025 11:22 PM
// Purpose:         Defines the IDispute Interface

#region Usings
using ForekBase.Domain.Entities;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
#endregion

namespace ForekBase.Application.Common.Interfaces.Legal
{
    /// <summary>
    /// Represents a repository for managing <see cref="Dispute"/> entities.
    /// Extends the generic <see cref="IRepository{T}"/> interface for additional operations specific to Dispute Action.
    /// </summary>
    public interface IDisputeRepository : IRepository<Dispute>
    {
        /// <summary>
        /// Updates an existing <see cref="Dispute"/> entity in the repository.
        /// </summary>
        /// <param name="dispute">
        /// The <see cref="Dispute"/> entity containing the updated data.
        /// </param>
        Task<Dispute> Update(Dispute dispute);

    }
}
