// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Created By:      IF Oliphant (on IFOliphantPC)
// Created Date:    31/05/2025 19:10 PM
// Purpose:         Defines the IUserAccountRepository Interface

#region Usings
using ForekBase.Domain.Entities.Authentication;
using System.Threading.Tasks;
#endregion

namespace ForekBase.Application.Common.Interfaces.Authentication
{
    public interface IUserAccountRepository : IRepository<UserAccount>
    {
        /// <summary>
        /// Updates an existing <see cref="UserAccount"/> entity in the repository.
        /// </summary>
        /// <param name="userAccount">
        /// The <see cref="UserAccount"/> entity containing the updated data.
        /// </param>
        Task<UserAccount> Update(UserAccount userAccount);
    }
}
