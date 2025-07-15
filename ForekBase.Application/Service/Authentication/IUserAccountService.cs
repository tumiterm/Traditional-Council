// <copyright file="IUserAccountService.cs" company="Forek ICT Services">
//     Copyright © Forek ICT Services.
// </copyright>
// Created By:      Itumeleng Oliphant - (on DESKTOP-72504AI)
// Created Date:    31/05/2025 19:23 PM
// Purpose:         Defines the IUserAccountService

#region Usings
using ForekBase.Domain.Entities.Authentication;
using ForekBase.Domain.Entities.Common;
using ForekBase.Domain.Entities.ViewModels.Authentication;
using System;
using System.Threading.Tasks;
#endregion

namespace ForekBase.Application.Service.Authentication
{
    //// <summary>
    /// Provides functionality for managing user account operations such as sign-in, sign-out, registration, and profile updates.
    /// </summary>
    public interface IUserAccountService
    {
        /// <summary>
        /// Signs in a user using the provided email address.
        /// </summary>
        /// <param name="email">The email address of the user.</param>
        /// <param name="password">The password of the user.</param>
        /// <returns>The signed-in <see cref="UserAccount"/> if authentication is successful.</returns>
        Task<UserAccountViewModel> SignInAsync(string email, string password);

        /// <summary>
        /// Signs out the currently authenticated user.
        /// </summary>
        /// <returns>A task that represents the asynchronous sign-out operation.</returns>
        Task SignOutAsync();

        /// <summary>
        /// Registers a new user with the provided information.
        /// </summary>
        /// <param name="userAccount">The user account information for registration.</param>
        /// <returns>The registered <see cref="UserAccountViewModel"/>.</returns>
        Task<ValidationResponse> RegisterAsync(UserAccountViewModel userAccount);

        /// <summary>
        /// Retrieves a user account by email.
        /// </summary>
        /// <param name="email">The email of the user to retrieve.</param>
        /// <returns>The <see cref="UserAccount"/> if found; otherwise, null.</returns>
        Task<UserAccountViewModel> GetUserByEmailAsync(string email);

        /// <summary>
        /// Updates the user account information.
        /// </summary>
        /// <param name="userAccount">The updated user account information.</param>
        /// <returns>The updated <see cref="UserAccountViewModel"/>.</returns>
        Task<ValidationResponse> UpdateUserAsync(UserAccountViewModel userAccount);

        /// <summary>
        /// Deletes a user account by ID.
        /// </summary>
        /// <param name="userId">The ID of the user to delete.</param>
        /// <returns>A task that represents the asynchronous delete operation.</returns>
        Task DeleteUserAsync(Guid userId);
    }
}
