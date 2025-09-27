//     Copyright © Forek ICT.
// </copyright>
// Created By:      IF Oliphant (on IFOliphantPC)
// Created Date:    27/Sept/2025 05:00 AM
// Purpose:         Defines the UserRoleRepository.

#region Usings
using ForekBase.Application.Common.Interfaces;
using ForekBase.Domain.Entities.Permissions;
using ForekBase.Infrastructure.Data;
using System.Threading.Tasks;
#endregion

namespace ForekBase.Infrastructure.Repository.Authentication
{
    /// <summary>
    /// Represents a repository specifically for performing operations on the userRole Repository.
    /// </summary>
    public class UserRoleRepository : Repository<UserRole>, IUserRoleRepository
    {
        /// <summary>
        /// The application database context.
        /// </summary>
        private readonly ApplicationDbContext _context;

        public UserRoleRepository(ApplicationDbContext context) : base(context)
        {
            _context = context;
        }

        /// <summary>
        /// Updates an existing userRole model in the repository.
        /// </summary>
        /// <param name="userRole">The userRole model to be updated.</param>
        public async Task<UserRole> Update(UserRole userRole)
        {
            _context.UserRole.Update(userRole);

            await _context.SaveChangesAsync();

            return userRole;
        }
    }
}
