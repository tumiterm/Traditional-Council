// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Created By:      IF Oliphant (on IFOliphantPC)
// Created Date:    09/06/2025 12:27 PM
// Purpose:         Defines the IProjectSubcontractorRepository Interface

#region Usings
using ForekBase.Domain.Entities;
using System.Threading.Tasks;
#endregion

namespace ForekBase.Application.Common.Interfaces
{
    /// <summary>
    /// Represents a repository interface for managing <see cref="ProjectSubcontractor"/> entities.
    /// Inherits basic CRUD operations from <see cref="IRepository{ProjectSubcontractor}"/>.
    /// </summary>
    public interface IProjectSubcontractorRepository : IRepository<ProjectSubcontractor>
    {
        /// <summary>
        /// Updates the specified <see cref="ProjectSubcontractor"/> in the database.
        /// </summary>
        /// <param name="projectSubcontractor">The project entity with updated values.</param>
        /// <returns>A task that represents the asynchronous operation. 
        /// The task result contains the updated <see cref="ProjectSubcontractor"/>.</returns>
        Task<ProjectSubcontractor> Update(ProjectSubcontractor projectSubcontractor);
    }
}
