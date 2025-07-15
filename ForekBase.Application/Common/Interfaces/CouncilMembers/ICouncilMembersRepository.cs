// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Created By:      IF Oliphant (on IFOliphantPC)
// Created Date:    25/05/2025 16:42 PM
// Purpose:         Defines the ICouncilMembersRepository Interface

#region Usings
using ForekBase.Domain.Entities;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
#endregion

namespace ForekBase.Application.Common.Interfaces.CouncilMembers
{
    /// <summary>
    /// Represents a repository for managing <see cref="TraditionalCouncilMembers"/> entities.
    /// Extends the generic <see cref="IRepository{T}"/> interface for additional operations specific to TraditionalCouncilMembers.
    /// </summary>
    public interface ICouncilMembersRepository : IRepository<TraditionalCouncilMembers>
    {
        /// <summary>
        /// Updates an existing <see cref="TraditionalCouncilMembers"/> entity in the repository.
        /// </summary>
        /// <param name="traditionalCouncilMembers">
        /// The <see cref="TraditionalCouncilMembers"/> entity containing the updated data.
        /// </param>
        Task<TraditionalCouncilMembers> Update(TraditionalCouncilMembers traditionalCouncilMembers);
    }
}
