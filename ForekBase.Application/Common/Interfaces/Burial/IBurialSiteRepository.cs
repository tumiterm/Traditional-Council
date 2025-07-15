// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Created By:      IF Oliphant (on IFOliphantPC)
// Created Date:    15/Jun/2025 17:30 PM
// Purpose:         Defines the IBurialSiteRepository Interface

#region Usings
using ForekBase.Domain.Entities;
using System.Threading.Tasks;
#endregion

namespace ForekBase.Application.Common.Interfaces.Burial
{
    /// <summary>
    /// Represents a repository for managing <see cref="BurialSite"/> entities.
    /// Extends the generic <see cref="IRepository{T}"/> interface for additional operations specific to BurialSites.
    /// </summary>
    public interface IBurialSiteRepository : IRepository<BurialSite>
    {
        /// <summary>
        /// Updates an existing <see cref="BurialSite"/> entity in the repository.
        /// </summary>
        /// <param name="burialSite">
        /// The <see cref="BurialSite"/> entity containing the updated data.
        /// </param>
        Task<BurialSite> Update(BurialSite burialSite);
    }
}
