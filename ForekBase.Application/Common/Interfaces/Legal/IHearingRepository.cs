// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Created By:      IF Oliphant (on IFOliphantPC)
// Created Date:    01/01/2025 11:29 PM
// Purpose:         Defines the IHearing Interface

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
    /// Represents a repository for managing <see cref="Hearing"/> entities.
    /// Extends the generic <see cref="IRepository{T}"/> interface for additional operations specific to hearings.
    /// </summary>
    public interface IHearingRepository : IRepository<Hearing>
    {
        /// <summary>
        /// Updates an existing <see cref="Hearing"/> entity in the repository.
        /// </summary>
        /// <param name="hearing">
        /// The <see cref="Hearing"/> entity containing the updated data.
        /// </param>
        Task<Hearing> Update(Hearing hearing);

    }
}
