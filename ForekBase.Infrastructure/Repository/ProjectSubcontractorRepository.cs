//     Copyright © Forek ICT.
// </copyright>
// Created By:      IF Oliphant (on IFOliphantPC)
// Created Date:    09/Jun/2025 12:31 PM
// Purpose:         Defines the ProjectSubcontractorRepository.

#region Usings
using ForekBase.Application.Common.Interfaces;
using ForekBase.Domain.Entities;
using ForekBase.Infrastructure.Data;
using System.Threading.Tasks;
#endregion

namespace ForekBase.Infrastructure.Repository
{
    /// <summary>
    /// Concrete implementation of the <see cref="IProjectSubcontractorRepository"/> interface for managing <see cref="ProjectSubcontractor"/> entities.
    /// Inherits base repository functionality from <see cref="Repository{ProjectSubcontractor}"/>.
    /// </summary>
    public class ProjectSubcontractorRepository : Repository<ProjectSubcontractor>, IProjectSubcontractorRepository
    {
        /// <summary>
        /// The application database context.
        /// </summary>
        private readonly ApplicationDbContext _context;

        /// <summary>
        /// Initializes a new instance of the <see cref="ProjectSubcontractorRepository"/> class with the specified database context.
        /// </summary>
        /// <param name="context">The application's database context.</param>
        public ProjectSubcontractorRepository(ApplicationDbContext context) : base(context)
        {
            _context = context;
        }

        /// <summary>
        /// Updates the specified <see cref="ProjectSubcontractor"/> entity in the database.
        /// </summary>
        /// <param name="projectSubcontractor">The project sub-contractor entity containing updated values.</param>
        /// <returns>A task that represents the asynchronous operation. 
        /// The task result contains the updated <see cref="ProjectSubcontractor"/>.</returns>
        public async Task<ProjectSubcontractor> Update(ProjectSubcontractor projectSubcontractor)
        {
            _context.ProjectSubcontractors.Update(projectSubcontractor);

            await _context.SaveChangesAsync();

            return projectSubcontractor;
        }
    }
}
