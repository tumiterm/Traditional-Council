//     Copyright © Forek ICT.
// </copyright>
// Created By:      IF Oliphant (on IFOliphantPC)
// Created Date:    12/Apr/2025 16:41 AM
// Purpose:         Defines the DisiplinaryActionRepository.

#region Usings
using ForekBase.Application.Common.Interfaces.Legal;
using ForekBase.Domain.Entities;
using ForekBase.Infrastructure.Data;
using System.Threading.Tasks;
#endregion

namespace ForekBase.Infrastructure.Repository.Legal
{
    /// <summary>
    /// Represents a repository specifically for performing operations on the Disciplinary Action Repository.
    /// </summary>
    public class DisiplinaryActionRepository : Repository<DisciplinaryAction>, IDisciplinaryActionRepository
    {

        /// <summary>
        /// The application database context.
        /// </summary>
        private readonly ApplicationDbContext _context;

        public DisiplinaryActionRepository(ApplicationDbContext context) : base(context)
        {
            _context = context;
        }

        /// <summary>
        /// Updates an existing chief model in the repository.
        /// </summary>
        /// <param name="disciplinaryAction">The chief model to be updated.</param>
        public async Task<DisciplinaryAction> Update(DisciplinaryAction disciplinaryAction)
        {
            _context.DisciplinaryActions.Update(disciplinaryAction);

            await _context.SaveChangesAsync();

            return disciplinaryAction;
        }
    }
}
