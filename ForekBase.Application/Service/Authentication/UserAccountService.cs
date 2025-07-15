// <copyright file="UserAccountService.cs" company="Forek ICT Services">
//     Copyright © Forek ICT Services.
// </copyright>
// Created By:      Itumeleng Oliphant - (on DESKTOP-72504AI)
// Created Date:    31/05/2025 19:31 PM
// Purpose:         Defines the UserAccountService.

#region Usings
using AutoMapper;
using ForekBase.Application.Common.Interfaces;
using ForekBase.Application.Common.Utility;
using ForekBase.Domain.Entities.Authentication;
using ForekBase.Domain.Entities.Common;
using ForekBase.Domain.Entities.ViewModels.Authentication;
using Microsoft.Extensions.Logging;
using System;
using System.Net;
using System.Threading.Tasks;
#endregion

namespace ForekBase.Application.Service.Authentication
{
    /// <summary>
    /// Provides implementation for userAccount-related operations.
    /// </summary>
    public class UserAccountService : IUserAccountService
    {
        #region Private Fields
        /// <summary>
        /// The unit of work used for accessing repositories and committing changes.
        /// </summary>
        private readonly IUnitOfWork _context;

        /// <summary>
        /// Logger instance for logging service operations and errors.
        /// </summary
        private readonly ILogger<UserAccountService> _logger;

        /// <summary>
        /// Auto-Mapper instance for for mapping.
        /// </summary
        private readonly IMapper _mapper;

        #endregion

        /// <summary>
        /// Initializes a new instance of the <see cref="UserAccountService"/> class.
        /// </summary>
        /// <param name="context">The unit of work context for database operations.</param>
        /// <param name="logger">The logger for logging information and errors.</param>
        /// <param name="mapper">The mapper for converting between entities and view models.</param>
        public UserAccountService(IUnitOfWork context, ILogger<UserAccountService> logger, IMapper mapper)
        {
            _context = context ?? throw new ArgumentNullException(nameof(context));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
            _mapper = mapper ?? throw new ArgumentNullException(nameof(mapper));
        }

        /// <summary>
        /// Deletes a user account based on the provided user ID.
        /// </summary>
        /// <param name="id">The unique identifier of the user to delete.</param>
        /// <returns>A task that represents the asynchronous operation.</returns>
        public async Task DeleteUserAsync(Guid id)
        {
            try
            {
                if(id == Guid.Empty)
                {
                    _logger.LogWarning("Invalid user ID format: {id}", id);
                    return;
                }

                var user = await _context.UserAccount.GetEntityAsync<UserAccount>(u => u.Id == id);
                if (user == null)
                {
                    _logger.LogInformation("User with ID {id} not found.", id);
                    return;
                }

                await _context.UserAccount.DeleteEntityAsync(user);
                var saveResult = await _context.SaveChangesAsync();

                if (saveResult.IsError)
                {
                    _logger.LogError("Failed to delete user with ID {id}: {Message}", id, saveResult.Message);
                }

            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "An error occurred while deleting user with ID {id}.", id);
            }
        }

        /// <summary>
        /// Retrieves a user account by their email address (assumed to be the username).
        /// </summary>
        /// <param name="email">The email address (username) of the user to retrieve.</param>
        /// <returns>A task that represents the asynchronous operation, containing the user account view model if found, or null if not found.</returns>
        public async Task<UserAccountViewModel> GetUserByEmailAsync(string email)
        {
            if (string.IsNullOrWhiteSpace(email))
            {
                _logger.LogWarning("Email parameter cannot be null or empty.");
                return null;
            }

            try
            {
                var user = await _context.UserAccount.GetEntityAsync<UserAccount>(u => u.Username == email);

                if (user == null)
                {
                    _logger.LogInformation("No user found with email '{Email}'.", email);
                    return null;
                }

                return _mapper.Map<UserAccountViewModel>(user);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "An error occurred while retrieving user with email '{Email}'.", email);
                return null;
            }
        }

        /// <summary>
        /// Registers a new user account with the provided details.
        /// </summary>
        /// <param name="userAccountVM">The user account view model containing registration details.</param>
        /// <returns>A task that represents the asynchronous operation, containing a validation response indicating success or failure.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="userAccountVM"/> is null.</exception>
        public async Task<ValidationResponse> RegisterAsync(UserAccountViewModel userAccountVM)
        {
            if (userAccountVM == null)
            {
                throw new ArgumentNullException(nameof(userAccountVM), "User account view model cannot be null.");
            }

            if (string.IsNullOrWhiteSpace(userAccountVM.Username) || string.IsNullOrWhiteSpace(userAccountVM.Password))
            {
                return new ValidationResponse("Username and password are required.");
            }

            if (ValidationHelper.IsValidEmailAddress(userAccountVM.Username))
            {
                return new ValidationResponse("Invalid username provided");
            }

            var userAccount = new UserAccount
            {
                Id = Guid.NewGuid(),
                LastLoginDate = DateTime.UtcNow,
                ActivationCode = Guid.NewGuid(),
                ResetPasswordCode = string.Empty,
                Password = EncryptionHelper.Encrypt(userAccountVM.Password), // TODO: Replace with proper hashing (e.g., bcrypt)
                IsActive = true,
                IsEmailVerified = false,
                CreatedBy = "System",
                CreatedOn = DateTime.UtcNow,
                LastName = userAccountVM.LastName,
                Name = userAccountVM.Name,
                ModifiedBy = "System",
                ModifiedOn = DateTime.UtcNow,
                Role = Domain.Entities.Enums.eRole.Admin, //for now
                Username = userAccountVM.Username,
                Version = "1.0.0"
            };

            var isUserExist = await _context.UserAccount.DoesEntityExistAsync<UserAccount>(u => u.Username == userAccountVM.Username);

            if (isUserExist)
            {
                string errorMessage = $"User with username: {userAccountVM.Username} already exists";
                _logger.LogError(errorMessage);
                return new ValidationResponse(errorMessage); //ValidationResponse + overload == error, no overload is success
            }

            var user = _context.UserAccount.CreateEntityAsync(userAccount);

            if (user == null)
            {
                string errorMessage = "Failed to create user account.";
                _logger.LogError(errorMessage);
                return new ValidationResponse(errorMessage);
            }

            var saveResult = await _context.SaveChangesAsync();

            if (saveResult.IsError)
            {
                _logger.LogError("Failed to save user account to database: {Message}", saveResult.Message);
            }

            return saveResult;
        }

        /// <summary>
        /// Authenticates a user based on their email and password.
        /// </summary>
        /// <param name="email">The email address (username) of the user.</param>
        /// <param name="password">The password of the user.</param>
        /// <returns>A task that represents the asynchronous operation, containing the user account view model if authenticated, or null if authentication fails.</returns>
        public async Task<UserAccountViewModel> SignInAsync(string email, string password)
        {
            if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
            {
                _logger.LogWarning("Email and password are required for sign-in.");
                return null;
            }

            try
            {
                var user = await _context.UserAccount.GetEntityAsync<UserAccount>(u => u.Username == email);

                if (user == null)
                {
                    _logger.LogInformation("Sign-in failed: No user found with email '{Email}'.", email);
                    return null;
                }

                var hashedPassword = EncryptionHelper.Encrypt(password);

                if (user.Password != hashedPassword)
                {
                    _logger.LogInformation("Sign-in failed: Incorrect password for email '{Email}'.", email);
                    return null;
                }

                user.LastLoginDate = DateTime.UtcNow;
                await _context.UserAccount.UpdateEntityAsync(user);
                await _context.SaveChangesAsync();

                return _mapper.Map<UserAccountViewModel>(user);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "An error occurred during sign-in for email '{Email}'.", email);
                return null;
            }

        }

        /// <summary>
        /// Signs out the current user.
        /// </summary>
        /// <returns>A task that represents the asynchronous operation, containing null as sign-out does not return user data.</returns>
        /// <remarks>
        /// This implementation assumes sign-out is handled client-side (e.g., token invalidation). 
        /// Returning null aligns with the method signature but may need adjustment based on requirements.
        /// </remarks>
        public async Task SignOutAsync()
        {
            
        }

        /// <summary>
        /// Updates an existing user account with the provided details.
        /// </summary>
        /// <param name="userAccountVM">The user account view model containing updated details.</param>
        /// <returns>A task that represents the asynchronous operation, containing a validation response indicating success or failure.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="userAccountVM"/> is null.</exception>
        public async Task<ValidationResponse> UpdateUserAsync(UserAccountViewModel userAccountVM)
        {
            if (userAccountVM == null)
            {
                throw new ArgumentNullException(nameof(userAccountVM), "User account view model cannot be null.");
            }

            try
            {
                var user = await _context.UserAccount.GetEntityAsync<UserAccount>(u => u.Id == userAccountVM.Id);

                if (user == null)
                {
                    string errorMessage = $"User with ID '{userAccountVM.Id}' not found.";
                    _logger.LogWarning(errorMessage);
                    return new ValidationResponse(errorMessage);
                }

                user.Name = userAccountVM.Name;
                user.LastName = userAccountVM.LastName;
                user.Username = userAccountVM.Username;
                user.ModifiedOn = DateTime.UtcNow;
                user.ModifiedBy = "System";

                if (user.Username != userAccountVM.Username)
                {
                    var usernameExists = await _context.UserAccount.DoesEntityExistAsync<UserAccount>(u => u.Username == userAccountVM.Username && u.Id != userAccountVM.Id);

                    if (usernameExists)
                    {
                        string errorMessage = $"Username '{userAccountVM.Username}' is already taken.";
                        _logger.LogWarning(errorMessage);
                        return new ValidationResponse(errorMessage);
                    }
                }

                await _context.UserAccount.UpdateEntityAsync(user);
                var saveResult = await _context.SaveChangesAsync();

                if (saveResult.IsError)
                {
                    _logger.LogError("Failed to update user with ID {UserId}: {Message}", userAccountVM.Id, saveResult.Message);
                    return new ValidationResponse("Failed to update user");
                }

                return saveResult;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "An error occurred while updating user with ID {UserId}.", userAccountVM.Id);
                return new ValidationResponse("An error occurred while updating the user.");
            }
        }
    }
}
