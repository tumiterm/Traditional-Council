// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Created By:      IF Oliphant (on IFOliphantPC)
// Created Date:    15/06/2025 13:51 PM
// Purpose:         Defines the ICemeteryRepository Interface

#region Usings
using ForekBase.Domain.Entities;
using System.Threading.Tasks;
#endregion

namespace ForekBase.Application.Common.Interfaces.Burial
{
    public interface ICemeteryRepository : IRepository<Cemetery>
    {
        /// <summary>
        /// Updates an existing <see cref="Cemetery"/> entity in the repository.
        /// </summary>
        /// <param name="cemetery">
        /// The <see cref="Cemetery"/> entity containing the updated data.
        /// </param>
        Task<Cemetery> Update(Cemetery cemetery);
    }
}
