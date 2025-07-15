// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Created By:      IF Oliphant (on IFOliphantPC)
// Created Date:    03/05/2025 23:33 PM
// Purpose:         Defines the IProjectRepository Interface

#region Usings
using ForekBase.Domain.Entities;
using System.Threading.Tasks;
#endregion

namespace ForekBase.Application.Common.Interfaces
{
    /// <summary>
    /// Represents a repository interface for managing <see cref="Project"/> entities.
    /// Inherits basic CRUD operations from <see cref="IRepository{Project}"/>.
    /// </summary>
    public interface IProjectRepository : IRepository<Project>
    {
        /// <summary>
        /// Updates the specified <see cref="Project"/> in the data store.
        /// </summary>
        /// <param name="project">The project entity with updated values.</param>
        /// <returns>A task that represents the asynchronous operation. 
        /// The task result contains the updated <see cref="Project"/>.</returns>
        Task<Project> Update(Project project);
    }

}
