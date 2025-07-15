//     Copyright © Forek ICT.
// </copyright>
// Created By:      IF Oliphant (on IFOliphantPC)
// Created Date:    03/Jun/2025 23:38 PM
// Purpose:         Defines the ProjectRepository.

#region Usings
using ForekBase.Application.Common.Interfaces;
using ForekBase.Domain.Entities;
using ForekBase.Infrastructure.Data;
using System.Threading.Tasks;
#endregion

namespace ForekBase.Infrastructure.Repository
{
    /// <summary>
    /// Concrete implementation of the <see cref="IProjectRepository"/> interface for managing <see cref="Project"/> entities.
    /// Inherits base repository functionality from <see cref="Repository{Project}"/>.
    /// </summary>
    public class ProjectRepository : Repository<Project>, IProjectRepository
    {
        /// <summary>
        /// The application database context.
        /// </summary>
        private readonly ApplicationDbContext _context;

        /// <summary>
        /// Initializes a new instance of the <see cref="ProjectRepository"/> class with the specified database context.
        /// </summary>
        /// <param name="context">The application's database context.</param>
        public ProjectRepository(ApplicationDbContext context) : base(context)
        {
            _context = context;
        }

        /// <summary>
        /// Updates the specified <see cref="Project"/> entity in the database.
        /// </summary>
        /// <param name="project">The project entity containing updated values.</param>
        /// <returns>A task that represents the asynchronous operation. 
        /// The task result contains the updated <see cref="Project"/>.</returns>
        public async Task<Project> Update(Project project)
        {
            _context.Project.Update(project);

            await _context.SaveChangesAsync();

            return project;
        }
    }
}
