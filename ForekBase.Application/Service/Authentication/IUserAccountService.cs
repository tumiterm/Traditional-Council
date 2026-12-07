// <copyright file="IUserAccountService.cs" company="Forek ICT Services">
//     Copyright © Forek ICT Services.
// </copyright>
// Created By:      Itumeleng Oliphant - (on DESKTOP-72504AI)
// Created Date:    31/05/2025 19:23 PM
// Purpose:         Defines the IUserAccountService

#region Usings
using ForekBase.Domain.Entities.Common;
using ForekBase.Domain.Entities.ViewModels.Authentication;
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
#endregion

namespace ForekBase.Application.Service.Authentication
{
    /// <summary>
    /// Provides functionality for user account authentication and profile lifecycle operations.
    /// </summary>
    public interface IUserAccountService
    {
        /// <summary>
        /// Attempts to authenticate a user with the supplied credentials.
        /// </summary>
        /// <param name="email">Username / email (case-insensitive).</param>
        /// <param name="password">Plaintext password provided by the user.</param>
        /// <param name="ct">Cancellation token.</param>
        /// <returns>
        /// A <see cref="UserAccountViewModel"/> if credentials are valid; otherwise null.
        /// </returns>
        Task<UserAccountViewModel?> SignInAsync(string email, string password, CancellationToken ct = default);

        /// <summary>
        /// Performs logical sign-out handling (audit / bookkeeping if implemented).
        /// </summary>
        /// <param name="ct">Cancellation token.</param>
        Task SignOutAsync(CancellationToken ct = default);

        /// <summary>
        /// Registers a new user account (enforces uniqueness & validation).
        /// </summary>
        /// <param name="userAccount">Registration data (password in plaintext).</param>
        /// <param name="ct">Cancellation token.</param>
        /// <returns>Validation response indicating success or failure.</returns>
        Task<ValidationResponse> RegisterAsync(UserAccountViewModel userAccount, CancellationToken ct = default);

        /// <summary>
        /// Retrieves a user by email (case-insensitive).
        /// </summary>
        /// <param name="email">Email address.</param>
        /// <param name="ct">Cancellation token.</param>
        /// <returns>User view model if found; otherwise null.</returns>
        Task<UserAccountViewModel?> GetUserByEmailAsync(string email, CancellationToken ct = default);

        /// <summary>
        /// Retrieves all user accounts (sanitized – no sensitive secrets).
        /// </summary>
        /// <param name="ct">Cancellation token.</param>
        /// <returns>A collection of user account view models. Empty collection if none found.</returns>
        Task<IEnumerable<UserAccountViewModel>> GetAllUsersAsync(CancellationToken ct = default);

        /// <summary>
        /// Retrieves a user account by its unique identifier.
        /// </summary>
        /// <param name="userId">The user ID.</param>
        /// <param name="ct">Cancellation token.</param>
        /// <returns>The user account view model if found; otherwise null.</returns>
        Task<UserAccountViewModel?> GetUserByIdAsync(Guid userId, CancellationToken ct = default);

        /// <summary>
        /// Updates mutable profile fields (name, surname, username).
        /// </summary>
        /// <param name="userAccount">Updated user profile data.</param>
        /// <param name="ct">Cancellation token.</param>
        /// <returns>Validation response indicating success or failure.</returns>
        Task<ValidationResponse> UpdateUserAsync(UserAccountViewModel userAccount, CancellationToken ct = default);

        /// <summary>
        /// Confines an account to one traditional council, or lifts the confinement.
        /// </summary>
        /// <param name="userId">The account to change.</param>
        /// <param name="traditionalCouncilId">
        /// The council to confine the account to, or <see langword="null"/> to leave it
        /// unconfined — which is what an administrator is.
        /// </param>
        /// <param name="ct">Cancellation token.</param>
        /// <returns>Validation response indicating success or failure.</returns>
        /// <remarks>
        /// Phase H. Deliberately not part of <see cref="UpdateUserAsync"/>, which exists to
        /// correct a name or an email address: this decides what an account can see and write,
        /// it is the one act that confines somebody, and it should be auditable and testable on
        /// its own rather than arriving as a side effect of editing a profile.
        /// </remarks>
        Task<ValidationResponse> AssignCouncilAsync(
            Guid userId, Guid? traditionalCouncilId, CancellationToken ct = default);

        /// <summary>
        /// Deletes (hard) a user by identifier (no error if not found).
        /// </summary>
        /// <param name="userId">User ID.</param>
        /// <param name="ct">Cancellation token.</param>
        Task DeleteUserAsync(Guid userId, CancellationToken ct = default);

        #region Extended operations (optional but recommended)

        /// <summary>
        /// Confirms a user's email using an activation code.
        /// </summary>
        /// <param name="userId">User ID.</param>
        /// <param name="activationCode">Activation (verification) code.</param>
        /// <param name="ct">Cancellation token.</param>
        /// <returns>Validation response.</returns>
        Task<ValidationResponse> ConfirmEmailAsync(Guid userId, Guid activationCode, CancellationToken ct = default);

        /// <summary>
        /// Initiates a password reset request (generates and stores a reset token/code).
        /// </summary>
        /// <param name="email">User email.</param>
        /// <param name="ct">Cancellation token.</param>
        /// <returns>Validation response (never null).</returns>
        Task<ValidationResponse> RequestPasswordResetAsync(string email, CancellationToken ct = default);

        /// <summary>
        /// Completes password reset using a previously issued reset code.
        /// </summary>
        /// <param name="email">User email.</param>
        /// <param name="resetCode">Reset code/token.</param>
        /// <param name="newPassword">New plaintext password.</param>
        /// <param name="ct">Cancellation token.</param>
        /// <returns>Validation response.</returns>
        Task<ValidationResponse> ResetPasswordAsync(string email, string resetCode, string newPassword, CancellationToken ct = default);

        /// <summary>
        /// Changes a user's password after validating the current password.
        /// </summary>
        /// <param name="userId">User ID.</param>
        /// <param name="currentPassword">Current plaintext password.</param>
        /// <param name="newPassword">Desired new plaintext password.</param>
        /// <param name="ct">Cancellation token.</param>
        /// <returns>Validation response.</returns>
        Task<ValidationResponse> ChangePasswordAsync(Guid userId, string currentPassword, string newPassword, CancellationToken ct = default);

        #endregion
    }
}
