// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Created By:      IF Oliphant (on IFOliphantPC)
// Created Date:    03/05/2025 23:45 PM
// Purpose:         Defines the IOpportunityRepository Interface

#region Usings
using ForekBase.Domain.Entities;
using System.Threading.Tasks;
#endregion

namespace ForekBase.Application.Common.Interfaces
{
    /// <summary>
    /// Represents a repository interface for managing <see cref="Opportunity"/> entities.
    /// Inherits basic CRUD operations from <see cref="IRepository{Opportunity}"/>.
    /// </summary>
    public interface IOpportunityRepository : IRepository<Opportunity>
    {
        /// <summary>
        /// Updates the specified <see cref="Opportunity"/> in the data store.
        /// </summary>
        /// <param name="opportunity">The Opportunity entity with updated values.</param>
        /// <returns>A task that represents the asynchronous operation. 
        /// The task result contains the updated <see cref="Opportunity"/>.</returns>
        Task<Opportunity> Update(Opportunity opportunity);
    }
}
