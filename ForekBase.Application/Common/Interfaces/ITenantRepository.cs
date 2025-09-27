// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Created By:      IF Oliphant (on IFOliphantPC)
// Created Date:    27/Sep/2025 12:53 PM
// Purpose:         Defines the ITenantRepository Interface

#region Usings
using ForekBase.Domain.Entities;
using System.Threading.Tasks;
#endregion

namespace ForekBase.Application.Common.Interfaces
{
    /// <summary>
    /// Represents a repository for managing <see cref="Tenant"/> entities.
    /// Extends the generic <see cref="IRepository{T}"/> interface for additional operations specific to the tenant.
    /// </summary>
    public interface ITenantRepository : IRepository<Tenant>
    {
        /// <summary>
        /// Updates an existing <see cref="Tenant"/> entity in the repository.
        /// </summary>
        /// <param name="tenant">
        /// The <see cref="Tenant"/> entity containing the updated data.
        /// </param>
        Task<Tenant> Update(Tenant tenant);
    }
}
