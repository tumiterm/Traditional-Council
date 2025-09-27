//     Copyright © Forek ICT.
// </copyright>
// Created By:      IF Oliphant (on IFOliphantPC)
// Created Date:    27/Sept/2025 04:54 AM
// Purpose:         Defines the ControllerActionRepository.

#region Usings
using ForekBase.Application.Common.Interfaces;
using ForekBase.Domain.Entities.Permissions;
using ForekBase.Infrastructure.Data;
using System.Threading.Tasks;
#endregion

namespace ForekBase.Infrastructure.Repository.Authentication
{
    /// <summary>
    /// Represents a repository specifically for performing operations on the ControllerAction Repository.
    /// </summary>
    public class ControllerActionRepository : Repository<ControllerAction>, IControllerActionRepository
    {
        /// <summary>
        /// The application database context.
        /// </summary>
        private readonly ApplicationDbContext _context;

        public ControllerActionRepository(ApplicationDbContext context) : base(context)
        {
            _context = context;
        }

        /// <summary>
        /// Updates an existing ControllerAction model in the repository.
        /// </summary>
        /// <param name="controllerAction">The controllerAction model to be updated.</param>
        public async Task<ControllerAction> Update(ControllerAction controllerAction)
        {
            _context.ControllerAction.Update(controllerAction);

            await _context.SaveChangesAsync();

            return controllerAction;
        }
    }
}
