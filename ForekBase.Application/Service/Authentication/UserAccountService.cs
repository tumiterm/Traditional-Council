// <copyright file="UserAccountService.cs" company="Forek ICT Services">
//     Copyright © Forek ICT Services.
// </copyright>
// Created By:      Itumeleng Oliphant - (on DESKTOP-72504AI)
// Created Date:    31/05/2025 19:31 PM
// Purpose:         Defines the UserAccountService.

#region Usings
using AutoMapper;
using ForekBase.Application.Common.Interfaces;
using ForekBase.Application.Common.Interfaces.Licensing;
using ForekBase.Application.Common.Utility;
using ForekBase.Domain.Entities;
using ForekBase.Domain.Entities.Authentication;
using ForekBase.Domain.Entities.Common;
using ForekBase.Domain.Entities.Enums;
using ForekBase.Domain.Entities.ViewModels.Authentication;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography;
using System.Threading;
using System.Threading.Tasks;
#endregion

namespace ForekBase.Application.Service.Authentication
{
    /// <summary>
    /// Provides implementation for user account operations (registration, sign-in, maintenance).
    /// </summary>
    public class UserAccountService : IUserAccountService
    {
        #region Fields
        private readonly IUnitOfWork _context;
        private readonly ILogger<UserAccountService> _logger;
        private readonly IMapper _mapper;
        private readonly IPasswordHasher<UserAccount> _passwordHasher;
        private readonly IProductKeyService _productKeyService;
        private readonly ITenantContext _tenantContext;
        private readonly ICouncilContext _councilContext;

        private const string SystemUser = "System";
        private const int ResetCodeBytes = 32;
        private const string DummyProductKeyValue = "UNLICENSED-PENDING-ACTIVATION";
        private static readonly Guid DefaultUnlicensedTenantId = Guid.Parse("C3E7078B-118E-4775-9346-01B5F61997A2");
        private const string PendingLicenseMessage = "Account created under unlicensed tenant. Inactive until a valid license is assigned.";
        #endregion

        /// <summary>
        /// Initializes a new instance of the <see cref="UserAccountService"/> class.
        /// </summary>
        /// <param name="context">The unit of work context used for database operations. Cannot be null.</param>
        /// <param name="logger">The logger instance for logging operations. Cannot be null.</param>
        /// <param name="mapper">The mapper used for object-to-object mapping. Cannot be null.</param>
        /// <param name="productKeyService">The service for handling product key operations. Cannot be null.</param>
        /// <exception cref="ArgumentNullException">Thrown if <paramref name="context"/>, <paramref name="logger"/>, <paramref name="mapper"/>, or <paramref
        /// name="productKeyService"/> is null.</exception>
        public UserAccountService(IUnitOfWork context, ILogger<UserAccountService> logger, IMapper mapper, IProductKeyService productKeyService, ITenantContext tenantContext, ICouncilContext councilContext = null)
        {
            _context = context ?? throw new ArgumentNullException(nameof(context));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
            _mapper = mapper ?? throw new ArgumentNullException(nameof(mapper));
            _passwordHasher = new PasswordHasher<UserAccount>();
            _productKeyService = productKeyService ?? throw new ArgumentNullException(nameof(productKeyService));
            _tenantContext = tenantContext ?? throw new ArgumentNullException(nameof(tenantContext));

            // Optional, unlike the tenant: an absent council context means nobody is confined,
            // which is both the correct reading and what every existing caller expects.
            _councilContext = councilContext;
        }

        /// <summary>
        /// Deletes a user account by ID (no-op if not found).
        /// </summary>
        public async Task DeleteUserAsync(Guid id, CancellationToken ct = default)
        {
            if (id == Guid.Empty)
            {
                _logger.LogWarning("Delete aborted: empty user ID.");
                return;
            }

            try
            {
                var user = await _context.UserAccount.GetEntityAsync<UserAccount>(u => u.Id == id);
                if (user == null)
                {
                    _logger.LogInformation("Delete skipped: user {UserId} not found.", id);
                    return;
                }

                await _context.UserAccount.DeleteEntityAsync(user);
                var saveResult = await _context.SaveChangesAsync();

                if (saveResult.IsError)
                {
                    _logger.LogError("Delete failed for user {UserId}: {Message}", id, saveResult.Message);
                }
                else
                {
                    _logger.LogInformation("User {UserId} deleted.", id);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Unhandled exception deleting user {UserId}.", id);
            }
        }

        /// <summary>
        /// Retrieves a user by (normalized) email.
        /// </summary>
        public async Task<UserAccountViewModel> GetUserByEmailAsync(string email, CancellationToken ct = default)
        {
            if (string.IsNullOrWhiteSpace(email))
            {
                _logger.LogWarning("GetUserByEmailAsync: email empty.");
                return null;
            }

            var normalized = email.Trim().ToLowerInvariant();

            try
            {
                var user = await _context.UserAccount.GetEntityAsync<UserAccount>(u => u.Username == normalized);
                if (user == null)
                {
                    _logger.LogInformation("User not found for email {Email}.", normalized);
                    return null;
                }

                return _mapper.Map<UserAccountViewModel>(user);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error retrieving user {Email}.", normalized);
                return null;
            }
        }

        /// <summary>
        /// Returns all users (no passwords). Large datasets should be paginated (future enhancement).
        /// </summary>
        public async Task<IEnumerable<UserAccountViewModel>> GetAllUsersAsync(CancellationToken ct = default)
        {
            try
            {
                var entities = await _context.UserAccount.GetAllAsync<UserAccount>(includes: "Tenant");
                return entities?
                    .Select(e => _mapper.Map<UserAccountViewModel>(e))
                    .ToList() ?? new List<UserAccountViewModel>();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error fetching all users.");
                return Enumerable.Empty<UserAccountViewModel>();
            }
        }

        /// <summary>
        /// Gets a single user by Id.
        /// </summary>
        public async Task<UserAccountViewModel?> GetUserByIdAsync(Guid userId, CancellationToken ct = default)
        {
            if (userId == Guid.Empty)
            {
                return null;
            }

            try
            {
                var entity = await _context.UserAccount.GetEntityAsync<UserAccount>(u => u.Id == userId);
                return entity == null ? null : _mapper.Map<UserAccountViewModel>(entity);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error fetching user {UserId}.", userId);
                return null;
            }
        }

        /// <summary>
        /// Registers a new user (ensures uniqueness, hashes password).
        /// </summary>
        public async Task<ValidationResponse> RegisterAsync(UserAccountViewModel userAccountVM, CancellationToken ct = default)
        {
            if (userAccountVM == null)
                throw new ArgumentNullException(nameof(userAccountVM));

            userAccountVM.Username = userAccountVM.Username?.Trim().ToLowerInvariant();

            if (string.IsNullOrWhiteSpace(userAccountVM.Username) ||
                string.IsNullOrWhiteSpace(userAccountVM.Password))
            {
                return new ValidationResponse("Username and password are required.");
            }

            if (!ValidationHelper.IsValidEmailAddress(userAccountVM.Username))
            {
                return new ValidationResponse("A valid email address is required.");
            }

            if (!IsPasswordStrong(userAccountVM.Password))
            {
                return new ValidationResponse("Password does not meet complexity requirements.");
            }

            try
            {
                // A username is the login for the whole platform, so uniqueness has to be
                // checked across every tenant, not just the current one.
                bool exists;
                using (_tenantContext.SuppressFilter())
                {
                    exists = await _context
                        .UserAccount
                        .DoesEntityExistAsync<UserAccount>(u => u.Username == userAccountVM.Username);
                }

                if (exists)
                {
                    var msg = $"User with username '{userAccountVM.Username}' already exists.";
                    _logger.LogWarning(msg);
                    return new ValidationResponse(msg);
                }

                var effectiveTenantId = userAccountVM.TenantId == Guid.Empty ? DefaultUnlicensedTenantId : userAccountVM.TenantId;
                bool requiresLicenseValidation = effectiveTenantId != DefaultUnlicensedTenantId;
                string? advisory = null;

                var userAccount = new UserAccount
                {
                    Id = Guid.NewGuid(),
                    Username = userAccountVM.Username,
                    Name = userAccountVM.Name,
                    LastName = userAccountVM.LastName,
                    ActivationCode = Guid.NewGuid(),
                    ResetPasswordCode = string.Empty,
                    LastLoginDate = null,
                    IsActive = true,
                    IsEmailVerified = false,
                    CreatedBy = SystemUser,
                    CreatedOn = DateTime.UtcNow,
                    ModifiedBy = SystemUser,
                    ModifiedOn = DateTime.UtcNow,
                    Role = userAccountVM.Role == eRole.None ? eRole.Basic : userAccountVM.Role,
                    Version = "1.0.0",
                    TenantId = effectiveTenantId,

                    // Phase G. The view model has carried this since Phase H and the screen
                    // offers it, but registration dropped it on the floor: every account was
                    // created unconfined, whatever the form said, and had to be confined
                    // afterwards through AssignCouncil. An account that is meant to belong to
                    // one council and is silently created able to read all of them is the
                    // Phase H guarantee leaking, so it is set here, where the account is made.
                    TraditionalCouncilId =
                        userAccountVM.TraditionalCouncilId == Guid.Empty
                            ? null
                            : userAccountVM.TraditionalCouncilId
                };

                userAccount.Password = _passwordHasher.HashPassword(userAccount, userAccountVM.Password);

                if (requiresLicenseValidation)
                {
                    var licenseResult = await _productKeyService.ValidateTenantLicenseAsync(userAccount.TenantId.Value, projectedUserCount: 1);

                    if (!licenseResult.IsValid)
                    {
                        userAccount.IsActive = false;
                        advisory = (licenseResult.Error ?? "Tenant license invalid. Account inactive.");
                        _logger.LogInformation("User {Username} registered under invalid license for tenant {TenantId}. Marked inactive.", userAccount.Username, userAccount.TenantId);
                    }
                }else
                {
                    userAccount.IsActive = false;
                    advisory = PendingLicenseMessage;
                    _logger.LogInformation("User {Username} registered under unlicensed tenant. Marked inactive.", userAccount.Username);
                }

                await _context.UserAccount.CreateEntityAsync(userAccount);
                var saveResult = await _context.SaveChangesAsync();

                if (saveResult.IsError)
                {
                    _logger.LogError("Register failed for {Username}: {Message}", userAccountVM.Username, saveResult.Message);
                }
                else
                {
                    saveResult.Message = advisory ?? "Registration successful. Please verify your email.";
                }

                return saveResult;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Unhandled exception during registration for {Username}.", userAccountVM.Username);
                return new ValidationResponse("Registration failed due to an internal error.");
            }
        }

        /// <summary>
        /// Authenticates a user with username + password.
        /// </summary>
        public async Task<UserAccountViewModel> SignInAsync(string email, string password, CancellationToken ct = default)
        {
            if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
            {
                _logger.LogWarning("SignInAsync: missing credentials.");
                return null;
            }

            var normalized = email.Trim().ToLowerInvariant();

            try
            {
                // Credentials are looked up before the tenant is known -- the tenantId claim
                // is only issued once this succeeds -- so the UserAccount tenant filter has
                // to be suppressed for exactly this read. Without it no user could ever be
                // found and nobody could sign in. The suppression ends before any other
                // work, and the licence and role checks downstream are per user.
                UserAccount user;
                using (_tenantContext.SuppressFilter())
                {
                    user = await _context.UserAccount.GetEntityAsync<UserAccount>(u => u.Username == normalized);
                }

                if (user == null)
                {
                    _logger.LogInformation("Sign-in failed: user {Email} not found.", normalized);
                    return null;
                }

                if (!user.IsActive)
                {
                    _logger.LogInformation("Sign-in blocked: user {UserId} is inactive.", user.Id);
                    return null;
                }

                //if (user.TenantId == DefaultUnlicensedTenantId)
                //{
                //    _logger.LogInformation("Sign-in blocked: user {UserId} assigned to unlicensed sentinel tenant.", user.Id);
                //    return null;
                //}

                if (!VerifyPassword(user, password))
                {
                    _logger.LogInformation("Sign-in failed: invalid password for {Email}.", normalized);
                    return null;
                }

                // Licence enforcement deliberately does NOT happen here.
                //
                // This method previously rejected any user whose tenant had no valid
                // licence. Because it ran before the caller's own check, it also rejected
                // SuperAdmin, which made the bypass in AuthController.SignIn unreachable
                // and left a fresh installation with no product key unable to sign anyone
                // in at all — including the administrator who needs to sign in to activate
                // a licence.
                //
                // Credential verification is this method's responsibility; deciding what an
                // invalid licence means for a given role is the caller's. AuthController
                // performs that check and exempts SuperAdmin so licence activation stays
                // reachable.

                user.LastLoginDate = DateTime.UtcNow;
                await _context.UserAccount.UpdateEntityAsync(user);
                var saveResult = await _context.SaveChangesAsync();
                if (saveResult.IsError)
                {
                    _logger.LogWarning("Failed saving last login for {UserId}: {Message}", user.Id, saveResult.Message);
                }

                return _mapper.Map<UserAccountViewModel>(user);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Unhandled exception during sign-in for {Email}.", normalized);
                return null;
            }
        }

        /// <summary>
        /// Placeholder (logic delegated to web/auth layer). Exists for interface symmetry.
        /// </summary>
        public async Task SignOutAsync(CancellationToken ct = default)
        {
            await Task.CompletedTask;
        }

        /// <summary>
        /// Updates mutable user fields (name, surname, username).
        /// </summary>
        public async Task<ValidationResponse> UpdateUserAsync(UserAccountViewModel userAccountVM, CancellationToken ct = default)
        {
            if (userAccountVM == null)
                throw new ArgumentNullException(nameof(userAccountVM));

            try
            {
                var user = await _context.UserAccount.GetEntityAsync<UserAccount>(u => u.Id == userAccountVM.Id);
                if (user == null)
                {
                    var msg = $"User with ID '{userAccountVM.Id}' not found.";
                    _logger.LogWarning(msg);
                    return new ValidationResponse(msg);
                }

                var oldUsername = user.Username;
                var newUsername = userAccountVM.Username?.Trim().ToLowerInvariant();

                if (string.IsNullOrWhiteSpace(newUsername) ||
                    !ValidationHelper.IsValidEmailAddress(newUsername))
                {
                    return new ValidationResponse("A valid email is required.");
                }

                if (!string.Equals(oldUsername, newUsername, StringComparison.OrdinalIgnoreCase))
                {
                    var usernameExists = await _context
                        .UserAccount
                        .DoesEntityExistAsync<UserAccount>(u => u.Username == newUsername && u.Id != userAccountVM.Id);

                    if (usernameExists)
                    {
                        var msg = $"Username '{newUsername}' is already taken.";
                        _logger.LogWarning(msg);
                        return new ValidationResponse(msg);
                    }

                    user.Username = newUsername;
                }

                user.Name = userAccountVM.Name;
                user.LastName = userAccountVM.LastName;
                user.ModifiedOn = DateTime.UtcNow;
                user.ModifiedBy = SystemUser;

                await _context.UserAccount.UpdateEntityAsync(user);
                var saveResult = await _context.SaveChangesAsync();

                if (saveResult.IsError)
                {
                    _logger.LogError("Update failed for user {UserId}: {Message}", userAccountVM.Id, saveResult.Message);
                    return new ValidationResponse("Failed to update user.");
                }

                return saveResult;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Unhandled exception updating user {UserId}.", userAccountVM.Id);
                return new ValidationResponse("An internal error occurred.");
            }
        }

        /// <inheritdoc />
        /// <remarks>
        /// <para>
        /// The council lookup is left tenant-filtered on purpose: an administrator of one
        /// tenant must not be able to confine their user to another tenant's council, and the
        /// filter refuses that without this method having to know anything about tenants.
        /// </para>
        /// <para>
        /// The account, by contrast, is read with the tenant filter in place as well — the
        /// <c>UserAccount</c> filter admits accounts of this tenant and accounts belonging to
        /// none, which is what administering your own tenant's users means.
        /// </para>
        /// </remarks>
        public async Task<ValidationResponse> AssignCouncilAsync(
            Guid userId, Guid? traditionalCouncilId, CancellationToken ct = default)
        {
            if (userId == Guid.Empty)
            {
                return new ValidationResponse("No account was supplied.");
            }

            // A confined administrator may only hand out their own council. Without this, the
            // one screen that decides confinement would be the way out of it.
            if (traditionalCouncilId != null)
            {
                var outsideScope = CouncilScope.Refuse(
                    _councilContext, traditionalCouncilId.Value, "accounts");

                if (outsideScope != null)
                {
                    return outsideScope;
                }
            }

            try
            {
                // asNoTracking: false, which is the module's convention on every write path:
                // a detached entity loses its shadow TenantId and is saved back hidden from
                // everybody behind the tenant filter. UserAccount is the one entity where that
                // particular harm cannot happen — its TenantId is a real mapped column with a
                // real foreign key, so it survives detachment — but the convention is kept so
                // that write paths all read the same and none has to be reasoned about afresh.
                var user = await _context.UserAccount.GetEntityAsync<UserAccount>(
                    u => u.Id == userId, asNoTracking: false, cancellationToken: ct);

                if (user == null)
                {
                    _logger.LogWarning("AssignCouncil: account {UserId} not found.", userId);
                    return new ValidationResponse("The account was not found.");
                }

                string councilName = null;

                if (traditionalCouncilId != null)
                {
                    var council = await _context.TraditionalCouncil.GetEntityAsync<Domain.Entities.TraditionalCouncil>(
                        c => c.Id == traditionalCouncilId.Value, cancellationToken: ct);

                    if (council == null)
                    {
                        return new ValidationResponse("The traditional council was not found.");
                    }

                    councilName = council.Name;
                }

                // Clearing a council that was never set, or setting the one already held, is
                // reported as what it is rather than as a change nobody made.
                if (user.TraditionalCouncilId == traditionalCouncilId)
                {
                    return new ValidationResponse
                    {
                        Message = traditionalCouncilId == null
                            ? "The account was already unconfined."
                            : $"The account was already confined to {councilName}.",
                    };
                }

                var previous = user.TraditionalCouncilId;

                user.TraditionalCouncilId = traditionalCouncilId;
                user.ModifiedOn = DateTime.UtcNow;
                user.ModifiedBy = SystemUser;

                await _context.UserAccount.UpdateEntityAsync(user);

                var saveResult = await _context.SaveChangesAsync(ct);

                if (saveResult.IsError)
                {
                    _logger.LogError(
                        "AssignCouncil failed for account {UserId}: {Message}", userId, saveResult.Message);

                    return new ValidationResponse("Failed to change the account's traditional council.");
                }

                // Logged at information level because this changes what a person can see and
                // write, and "who confined this account, and when" is a question somebody will
                // eventually ask. Both ends of the change are recorded.
                _logger.LogInformation(
                    "Account {UserId} moved from council {Previous} to council {Next}.",
                    userId,
                    previous?.ToString() ?? "(none)",
                    traditionalCouncilId?.ToString() ?? "(none)");

                return new ValidationResponse
                {
                    Message = traditionalCouncilId == null
                        ? "The account is no longer confined to a traditional council."
                        : $"The account is confined to {councilName}. It takes effect on their next request: if they are signed in now, they will be signed out.",
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Unhandled exception assigning a council to account {UserId}.", userId);
                return new ValidationResponse("An internal error occurred.");
            }
        }

        /// <summary>
        /// Confirms a user's email address using an activation code.
        /// Idempotent: if already confirmed, returns success.
        /// </summary>
        /// <param name="userId">User identifier.</param>
        /// <param name="activationCode">Activation (verification) code that was issued at registration.</param>
        /// <param name="ct">Cancellation token.</param>
        /// <returns>Validation response indicating success or failure.</returns>
        public async Task<ValidationResponse> ConfirmEmailAsync(Guid userId, Guid activationCode, CancellationToken ct = default)
        {
            if (userId == Guid.Empty || activationCode == Guid.Empty)
            {
                return new ValidationResponse("Invalid confirmation parameters.");
            }

            try
            {
                var user = await _context.UserAccount.GetEntityAsync<UserAccount>(u => u.Id == userId);
                if (user == null)
                {
                    _logger.LogWarning("ConfirmEmail: user {UserId} not found.", userId);
                    return new ValidationResponse("Confirmation failed.");
                }

                if (user.IsEmailVerified)
                {
                    var already = new ValidationResponse();
                    already.Message = "Email already confirmed.";
                    already.IsSuccess = true;
                    return already;
                }

                if (!user.ActivationCode.HasValue || user.ActivationCode.Value != activationCode)
                {
                    _logger.LogWarning("ConfirmEmail: invalid activation code for user {UserId}.", userId);
                    return new ValidationResponse("Invalid activation code.");
                }

                user.IsEmailVerified = true;
                user.ActivationCode = null;
                user.ModifiedOn = DateTime.UtcNow;
                user.ModifiedBy = SystemUser;

                await _context.UserAccount.UpdateEntityAsync(user);
                var save = await _context.SaveChangesAsync();
                if (!save.IsError)
                {
                    save.Message ??= "Email confirmed.";
                }
                return save;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Unhandled exception confirming email for user {UserId}.", userId);
                return new ValidationResponse("Failed to confirm email.");
            }
        }

        /// <summary>
        /// Initiates a password reset. Always returns a generic success response
        /// to avoid account enumeration. If the user exists, a reset code is generated
        /// and persisted for later verification.
        /// </summary>
        /// <param name="email">User email (case-insensitive).</param>
        /// <param name="ct">Cancellation token.</param>
        /// <returns>Validation response (never discloses user existence).</returns>
        public async Task<ValidationResponse> RequestPasswordResetAsync(string email, CancellationToken ct = default)
        {
            var generic = new ValidationResponse();
            generic.Message = "If the account exists, password reset instructions have been sent.";
            generic.IsSuccess = true;

            if (string.IsNullOrWhiteSpace(email))
            {
                return generic; // Maintain enumeration protection
            }

            var normalized = email.Trim().ToLowerInvariant();

            try
            {
                var user = await _context.UserAccount.GetEntityAsync<UserAccount>(u => u.Username == normalized);
                if (user == null)
                {
                    return generic;
                }

                user.ResetPasswordCode = GenerateResetCode();
                user.ModifiedOn = DateTime.UtcNow;
                user.ModifiedBy = SystemUser;

                await _context.UserAccount.UpdateEntityAsync(user);
                var save = await _context.SaveChangesAsync();
                if (save.IsError)
                {
                    // Still return generic message, log error internally.
                    _logger.LogError("Failed to persist reset code for {Email}: {Message}", normalized, save.Message);
                }
                else
                {
                    // TODO: dispatch email/message containing the reset link/token externally.
                    _logger.LogInformation("Password reset code generated for {Email}.", normalized);
                }

                return generic;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Unhandled exception requesting password reset for {Email}.", normalized);
                return generic;
            }
        }

        /// <summary>
        /// Resets a user's password using a previously issued reset code.
        /// </summary>
        /// <param name="email">User email (case-insensitive).</param>
        /// <param name="resetCode">Reset code issued by RequestPasswordReset.</param>
        /// <param name="newPassword">New plaintext password.</param>
        /// <param name="ct">Cancellation token.</param>
        /// <returns>Validation response indicating result.</returns>
        public async Task<ValidationResponse> ResetPasswordAsync(string email, string resetCode, string newPassword, CancellationToken ct = default)
        {
            if (string.IsNullOrWhiteSpace(email) ||
                string.IsNullOrWhiteSpace(resetCode) ||
                string.IsNullOrWhiteSpace(newPassword))
            {
                return new ValidationResponse("Invalid reset request.");
            }

            if (!IsPasswordStrong(newPassword))
            {
                return new ValidationResponse("Password does not meet complexity requirements.");
            }

            var normalized = email.Trim().ToLowerInvariant();
            try
            {
                var user = await _context.UserAccount.GetEntityAsync<UserAccount>(u => u.Username == normalized);
                if (user == null ||
                    string.IsNullOrWhiteSpace(user.ResetPasswordCode) ||
                    !TimeConstantEquals(user.ResetPasswordCode, resetCode))
                {
                    _logger.LogWarning("ResetPassword: invalid reset attempt for {Email}.", normalized);
                    return new ValidationResponse("Invalid reset code.");
                }

                user.Password = _passwordHasher.HashPassword(user, newPassword);
                user.ResetPasswordCode = string.Empty;
                user.ModifiedOn = DateTime.UtcNow;
                user.ModifiedBy = SystemUser;

                await _context.UserAccount.UpdateEntityAsync(user);
                var save = await _context.SaveChangesAsync();
                if (!save.IsError)
                {
                    save.Message ??= "Password reset successfully.";
                }
                return save;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Unhandled exception resetting password for {Email}.", normalized);
                return new ValidationResponse("Password reset failed.");
            }
        }

        /// <summary>
        /// Changes a user's password after validating the current password.
        /// </summary>
        /// <param name="userId">User identifier.</param>
        /// <param name="currentPassword">Existing password (plaintext).</param>
        /// <param name="newPassword">Desired new password (plaintext).</param>
        /// <param name="ct">Cancellation token.</param>
        /// <returns>Validation response indicating success or failure.</returns>
        public async Task<ValidationResponse> ChangePasswordAsync(Guid userId, string currentPassword, string newPassword, CancellationToken ct = default)
        {
            if (userId == Guid.Empty ||
                string.IsNullOrWhiteSpace(currentPassword) ||
                string.IsNullOrWhiteSpace(newPassword))
            {
                return new ValidationResponse("Invalid change password request.");
            }

            if (!IsPasswordStrong(newPassword))
            {
                return new ValidationResponse("New password does not meet complexity requirements.");
            }

            try
            {
                var user = await _context.UserAccount.GetEntityAsync<UserAccount>(u => u.Id == userId);
                if (user == null)
                {
                    _logger.LogWarning("ChangePassword: user {UserId} not found.", userId);
                    return new ValidationResponse("Change password failed.");
                }

                if (!VerifyPassword(user, currentPassword))
                {
                    _logger.LogInformation("ChangePassword: current password mismatch for user {UserId}.", userId);
                    return new ValidationResponse("Current password is incorrect.");
                }

                user.Password = _passwordHasher.HashPassword(user, newPassword);
                user.ModifiedOn = DateTime.UtcNow;
                user.ModifiedBy = SystemUser;

                await _context.UserAccount.UpdateEntityAsync(user);
                var save = await _context.SaveChangesAsync();
                if (!save.IsError)
                {
                    save.Message ??= "Password changed successfully.";
                }
                return save;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Unhandled exception changing password for user {UserId}.", userId);
                return new ValidationResponse("Failed to change password.");
            }
        }

        #region Private Helpers

        /// <summary>
        /// Verifies a password (supports legacy encrypted values, upgrades to hashed if needed).
        /// </summary>
        private bool VerifyPassword(UserAccount user, string providedPassword)
        {
            if (string.IsNullOrEmpty(user.Password))
                return false;

            var result = _passwordHasher.VerifyHashedPassword(user, user.Password, providedPassword);
            if (result == PasswordVerificationResult.Success ||
                result == PasswordVerificationResult.SuccessRehashNeeded)
            {
                if (result == PasswordVerificationResult.SuccessRehashNeeded)
                {
                    user.Password = _passwordHasher.HashPassword(user, providedPassword);
                }
                return true;
            }

            try
            {
                var legacy = EncryptionHelper.Encrypt(providedPassword);
                if (legacy == user.Password)
                {
                    user.Password = _passwordHasher.HashPassword(user, providedPassword);
                    return true;
                }
            }
            catch (Exception ex)
            {
                _logger.LogDebug(ex, "Legacy password verification failed (non-fatal).");
            }

            return false;
        }

        /// <summary>
        /// Generates a cryptographically strong, URL-safe reset code.
        /// </summary>
        private static string GenerateResetCode()
        {
            Span<byte> buffer = stackalloc byte[ResetCodeBytes];
            RandomNumberGenerator.Fill(buffer);
            return Convert.ToBase64String(buffer)
                .Replace('+', '-')
                .Replace('/', '_')
                .TrimEnd('=');
        }

        /// <summary>
        /// Performs constant-time comparison to mitigate timing attacks.
        /// </summary>
        private static bool TimeConstantEquals(string a, string b)
        {
            if (a == null || b == null || a.Length != b.Length) return false;
            var result = 0;
            for (int i = 0; i < a.Length; i++)
            {
                result |= a[i] ^ b[i];
            }
            return result == 0;
        }

        /// <summary>
        /// Basic password complexity rule (adjust as needed).
        /// </summary>
        private static bool IsPasswordStrong(string password)
        {
            if (string.IsNullOrWhiteSpace(password) || password.Length < 8) return false;

            bool hasUpper = false, hasLower = false, hasDigit = false;
            foreach (var c in password)
            {
                if (char.IsUpper(c)) hasUpper = true;
                else if (char.IsLower(c)) hasLower = true;
                else if (char.IsDigit(c)) hasDigit = true;

                if (hasUpper && hasLower && hasDigit)
                    return true;
            }
            return false;
        }

        private static bool IsUnlicensedTenant(Guid? tenantId)
        => tenantId.HasValue && tenantId.Value == DefaultUnlicensedTenantId;

        #endregion
    }
}
