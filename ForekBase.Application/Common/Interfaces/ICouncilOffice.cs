// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Created By:      IF Oliphant (on IFOliphantPC)
// Created Date:    14/04/2025 14:28 PM
// Purpose:         Defines the ICouncilOffice Interface

#region Usings
using ForekBase.Domain.Entities;
using System.Threading.Tasks;
#endregion

namespace ForekBase.Application.Common.Interfaces
{

    /// <summary>
    /// Represents a repository for managing <see cref="TraditionalCouncilOffice"/> entities.
    /// Extends the generic <see cref="IRepository{T}"/> interface for additional operations specific to Traditional Council Office.
    /// </summary>
    public interface ICouncilOffice : IRepository<TraditionalCouncilOffice>
    {
        /// <summary>
        /// Updates an existing <see cref="TraditionalCouncilOffice"/> entity in the repository.
        /// </summary>
        /// <param name="office">
        /// The <see cref="TraditionalCouncilOffice"/> entity containing the updated data.
        /// </param>
        Task<TraditionalCouncilOffice> Update(TraditionalCouncilOffice office);
    }
}
