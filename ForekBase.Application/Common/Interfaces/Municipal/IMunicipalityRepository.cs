// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Created By:      IF Oliphant (on IFOliphantPC)
// Created Date:    28/05/2025 16:03 PM
// Purpose:         Defines the IMunicipalityRepository Interface

#region Usings
using System.Threading.Tasks;
#endregion

namespace ForekBase.Application.Common.Interfaces.Municipal
{
    /// <summary>
    /// Represents a repository for managing <see cref="IMunicipalityRepository"/> entities.
    /// Extends the generic <see cref="IRepository{T}"/> interface for additional operations specific to Municipality.
    /// </summary>
    public interface IMunicipalityRepository : IRepository<Domain.Entities.Municipality>
    {
        /// <summary>
        /// Updates an existing <see cref="Municipality"/> entity in the repository.
        /// </summary>
        /// <param name="municipality">
        /// The <see cref="municipality"/> entity containing the updated data.
        /// </param>
        Task<Domain.Entities.Municipality> Update(Domain.Entities.Municipality municipality);
    }
}
