// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Created By:      IF Oliphant (on IFOliphantPC)
// Created Date:    30/05/2025 03:28 AM
// Purpose:         Defines the IHeadsmenRepository Interface

#region Usings
using ForekBase.Domain.Entities;
using System.Threading.Tasks;
#endregion

namespace ForekBase.Application.Common.Interfaces.TraditionalLeaders
{
    public interface IHeadsmenRepository : IRepository<Headsman>
    {
        /// <summary>
        /// Updates an existing <see cref="Family"/> entity in the repository.
        /// </summary>
        /// <param name="headsman">
        /// The <see cref="Headsman"/> entity containing the updated data.
        /// </param>
        Task<Headsman> Update(Headsman headsman);
    }
}
