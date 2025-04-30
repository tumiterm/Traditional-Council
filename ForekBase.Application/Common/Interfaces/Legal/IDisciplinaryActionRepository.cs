// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Created By:      IF Oliphant (on IFOliphantPC)
// Created Date:    29/04/2025 11:22 PM
// Purpose:         Defines the IDisciplinaryActionRepository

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
    /// Represents a repository for managing <see cref="DisciplinaryAction"/> entities.
    /// Extends the generic <see cref="IRepository{T}"/> interface for additional operations specific to Disciplinary Action.
    /// </summary>
    public interface IDisciplinaryActionRepository : IRepository<DisciplinaryAction>
    {
        /// <summary>
        /// Updates an existing <see cref="DisciplinaryAction"/> entity in the repository.
        /// </summary>
        /// <param name="disciplinary">
        /// The <see cref="DisciplinaryAction"/> entity containing the updated data.
        /// </param>
        Task<DisciplinaryAction> Update(DisciplinaryAction disciplinary);

    }
}
