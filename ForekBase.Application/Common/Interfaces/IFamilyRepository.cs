// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Created By:      IF Oliphant (on IFOliphantPC)
// Created Date:    05/04/2025 18:21 PM
// Purpose:         Defines the IFamilyRepository Interface

#region Usings
using ForekBase.Domain.Entities;
using ForekBase.Domain.Entities.Common;
using System.Threading.Tasks;
#endregion

namespace ForekBase.Application.Common.Interfaces
{
    public interface IFamilyRepository : IRepository<Family>
    {
        /// <summary>
        /// Updates an existing <see cref="Family"/> entity in the repository.
        /// </summary>
        /// <param name="family">
        /// The <see cref="Family"/> entity containing the updated data.
        /// </param>
        Task<Family> Update(Family family);
    }
}
