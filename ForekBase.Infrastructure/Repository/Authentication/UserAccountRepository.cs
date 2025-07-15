//     Copyright © Forek ICT.
// </copyright>
// Created By:      IF Oliphant (on IFOliphantPC)
// Created Date:    31/May/2025 19:16 PM
// Purpose:         Defines the UserAccountRepository.

#region Usings
using ForekBase.Application.Common.Interfaces.Authentication;
using ForekBase.Domain.Entities.Authentication;
using ForekBase.Infrastructure.Data;
using System.Threading.Tasks;
#endregion

namespace ForekBase.Infrastructure.Repository.Authentication
{
    /// <summary>
    /// Represents a repository specifically for performing operations on the User-Account Repository.
    /// </summary>
    public class UserAccountRepository :Repository<UserAccount>, IUserAccountRepository
    {
        /// <summary>
        /// The application database context.
        /// </summary>
        private readonly ApplicationDbContext _context;

        public UserAccountRepository(ApplicationDbContext context) : base(context)
        {
            _context = context;
        }

        /// <summary>
        /// Updates an existing userAccount model in the repository.
        /// </summary>
        /// <param name="userAccount">The userAccount model to be updated.</param>
        public async Task<UserAccount> Update(UserAccount userAccount)
        {
            _context.UserAccount.Update(userAccount);

            await _context.SaveChangesAsync();

            return userAccount;
        }
    }
}
