// <copyright file="AuthController.cs" company="Forek ICT Services">
//     Copyright © Forek ICT Services.
// </copyright>
// Created By:      Itumeleng Oliphant - (on DESKTOP-72504AI)
// Created Date:    31/05/2023 20:53 PM
// Purpose:         Defines the AuthController class

#region Usings
using ForekBase.Application.Common.Interfaces;
using ForekBase.Application.Common.Interfaces.Licensing;
using ForekBase.Application.Service.Authentication;
using ForekBase.Domain.Entities;
using ForekBase.Domain.Entities.Enums;
using ForekBase.Domain.Entities.ViewModels.Authentication;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Newtonsoft.Json;
using System.Security.Claims;
#endregion

namespace ForekBase.Web.Controllers.Handlers.Authentication
{
    //[AutoValidateAntiforgeryToken]
    public class AuthController : Controller
    {
        #region Fields
        private readonly IConfiguration _configuration;
        private readonly ILogger<AuthController> _logger;
        private readonly IUserAccountService _userAccountService;
        private readonly IProductKeyService _productKeyService;
        #endregion

        private static class AuthConstants
        {
            internal const string SessionUserKey = "SessionUser";
            internal const string CustomCookieClaim = "TribalAppCookie";
            internal const string CustomCookieClaimValue = "Code";
        }

        public AuthController(IConfiguration configuration, ILogger<AuthController> logger, IUserAccountService userAccountService, IProductKeyService productKeyService)
        {
            _configuration = configuration;
            _logger = logger;
            _userAccountService = userAccountService ?? throw new ArgumentException(nameof(userAccountService));
            _productKeyService = productKeyService ?? throw new ArgumentNullException(nameof(productKeyService));
        }

        [HttpGet]
        [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
        public IActionResult Register() => View();

        [HttpPost]
        public async Task<IActionResult> Register([Bind("Name,LastName,Username,Password")] UserAccountViewModel userAccountViewModel, CancellationToken cancellationToken)
        {
            if (!ModelState.IsValid)
            {
                _logger.LogWarning("Invalid model state during registration attempt. Errors: {Errors}",
                    string.Join("|", ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage)));
                return View(userAccountViewModel);
            }

            try
            {
                var result = await _userAccountService.RegisterAsync(userAccountViewModel);

                if (result.IsError)
                {
                    _logger.LogWarning("Registration failed for {Email}. Message: {Message}",userAccountViewModel.Username, result.Message);
                    ModelState.AddModelError(string.Empty, result.Message ?? "An error occurred during registration.");
                    return View(userAccountViewModel);
                }

                _logger.LogInformation("User registered successfully: {Email}", userAccountViewModel.Username);
                return RedirectToAction(nameof(SignIn));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Unhandled exception during registration for {Email}", userAccountViewModel.Username);
                return StatusCode(StatusCodes.Status500InternalServerError);
            }
        }

        [HttpGet]
        [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
        public IActionResult SignIn(string? returnUrl = null)
        {
            ViewData["ReturnUrl"] = returnUrl;
            return View();
        }

        [HttpPost]
        public async Task<IActionResult> SignIn(string username, string password, string? returnUrl = null, CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(username) || string.IsNullOrWhiteSpace(password))
            {
                _logger.LogWarning("Sign-in attempt with missing username or password.");
                ModelState.AddModelError(string.Empty, "Username and password are required.");
                return View();
            }

            try
            {
                var user = await _userAccountService.SignInAsync(username, password);

                if (user == null)
                {
                    _logger.LogWarning("Sign-in failed (invalid credentials) for username: {Username}", username);
                    ModelState.AddModelError(string.Empty, "Invalid username or password.");
                    return View();
                }

                var licenseResult = await _productKeyService.ValidateTenantLicenseAsync(user.TenantId);
                if ((!licenseResult.IsValid) && user.Role != eRole.SuperAdmin)
                {
                    _logger.LogWarning("Blocked sign-in for {Username}. License issue: {Error}", username, licenseResult.Error);
                    ModelState.AddModelError(string.Empty, licenseResult.Error ?? "License invalid.");
                    return View();
                }

                // Optional: If no license and user is SuperAdmin, you could redirect them directly:
                // if (!hasValidLicense && user.Role == eRole.SuperAdmin)
                //     return RedirectToAction("Activate", "License");

                await SignInUserAsync(user, rememberMe: true, cancellationToken);
                SetUserSession(user);

                _logger.LogInformation("User signed in successfully: {Username}", username);

                return RedirectUserBasedOnRole(user, returnUrl);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Unhandled exception during sign-in for {Username}", username);
                ModelState.AddModelError(string.Empty, "An unexpected error occurred.");
                return View();
            }
        }

        [HttpPost]
        public async Task<IActionResult> SignOut(CancellationToken cancellationToken)
        {
            try
            {
                await _userAccountService.SignOutAsync();
                await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
                HttpContext.Session.Remove(AuthConstants.SessionUserKey);
                _logger.LogInformation("User signed out successfully (UserId: {UserId})",
                    User.FindFirstValue(ClaimTypes.NameIdentifier));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error during sign-out.");
            }
            return RedirectToAction(nameof(SignIn));
        }

        /// <summary>
        /// Retrieves all users. Restricted to administrative roles.
        /// </summary>
        /// <param name="ct">Cancellation token.</param>
        /// <returns>JSON payload containing a sanitized list of users.</returns>
        //[Authorize(Roles = "Admin,SuperAdmin")]
        //[HttpGet]
        //[Route("auth/users")]
        public async Task<IActionResult> GetAllUsers(CancellationToken ct)
        {
            try
            {
                var users = await _userAccountService.GetAllUsersAsync(ct);
                var result = users?.Select(u => new UserAccountViewModel
                {
                    Name = u.Name,
                    LastName = u.LastName,
                    Id = u.Id,
                    Username = u.Username,
                    Tenant = u.Tenant,
                    LastLoginDate = u.LastLoginDate,
                    IsActive = u.IsActive,
                    Role = u.Role
                });

                _logger.LogInformation("Fetched {Count} users.", result.Count());
                return View(result);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error retrieving all users.");
                return StatusCode(StatusCodes.Status500InternalServerError);
            }
        }

        /// <summary>
        /// Retrieves a single user by ID. Restricted to administrative roles.
        /// </summary>
        /// <param name="id">The user identifier.</param>
        /// <param name="ct">Cancellation token.</param>
        /// <returns>JSON payload with the user or 404 if not found.</returns>
        [Authorize(Roles = "Admin,SuperAdmin")]
        [HttpGet]
        [Route("auth/users/{id:guid}")]
        public async Task<IActionResult> GetUserById(Guid id, CancellationToken ct)
        {
            if (id == Guid.Empty)
            {
                return BadRequest("Invalid user id.");
            }

            try
            {
                var user = await _userAccountService.GetUserByIdAsync(id, ct);
                if (user == null)
                {
                    _logger.LogInformation("User {UserId} not found.", id);
                    return NotFound();
                }

                return Ok(new
                {
                    user.Id,
                    user.Name,
                    user.LastName,
                    user.Username,
                    Role = user.Role.ToString()
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error retrieving user {UserId}.", id);
                return StatusCode(StatusCodes.Status500InternalServerError);
            }

        }

        #region Private Methods
        private void SetUserSession(UserAccountViewModel userAccountViewModel)
        {
            // Keep payload minimal (avoid PII beyond what you need)
            var sessionUser = new
            {
                userAccountViewModel.Id,
                userAccountViewModel.Name,
                userAccountViewModel.LastName,
                Role = userAccountViewModel.Role.ToString()
            };

            HttpContext.Session.SetString(AuthConstants.SessionUserKey, JsonConvert.SerializeObject(sessionUser));
        }

        private async Task SignInUserAsync(UserAccountViewModel userAccountViewModel, bool rememberMe, CancellationToken cancellationToken)
        {
            var claims = new List<Claim>
            {
                new(ClaimTypes.NameIdentifier, userAccountViewModel.Id.ToString()),
                new(ClaimTypes.Name, userAccountViewModel.Name),
                new(ClaimTypes.Surname, userAccountViewModel.LastName),
                new(ClaimTypes.Role, userAccountViewModel.Role.ToString()),
                new(AuthConstants.CustomCookieClaim, AuthConstants.CustomCookieClaimValue)
            };

            var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
            var principal = new ClaimsPrincipal(identity);

            var authProps = new AuthenticationProperties
            {
                IsPersistent = rememberMe,
                AllowRefresh = true,
                IssuedUtc = DateTimeOffset.UtcNow,
                ExpiresUtc = rememberMe ? DateTimeOffset.UtcNow.AddHours(8) : DateTimeOffset.UtcNow.AddMinutes(30)
            };

            await HttpContext.SignInAsync(
                CookieAuthenticationDefaults.AuthenticationScheme,
                principal,
                authProps);
        }

        private IActionResult RedirectUserBasedOnRole(UserAccountViewModel userInfo, string? returnUrl)
        {
            if (userInfo == null)
            {
                _logger.LogError("RedirectUserBasedOnRole called with null userInfo.");
                throw new ArgumentNullException(nameof(userInfo));
            }

            // Safe local return URL support
            if (!string.IsNullOrWhiteSpace(returnUrl) && Url.IsLocalUrl(returnUrl))
            {
                _logger.LogDebug("Redirecting {UserId} to returnUrl {ReturnUrl}", userInfo.Id, returnUrl);
                return Redirect(returnUrl);
            }

            var roleRedirectMap = new Dictionary<eRole, Func<IActionResult>>
            {
                { eRole.None, () => RedirectToAction("AccessDenied", "Global") },
                { eRole.Basic, () => RedirectToAction("AdminPanel", "Home") },
                { eRole.Admin, () => RedirectToAction("AdminPanel", "Home") },
                { eRole.SuperAdmin, () => RedirectToAction("EmployeeInfo", "Employee") }
            };

            if (roleRedirectMap.TryGetValue(userInfo.Role, out var redirectAction))
            {
                return redirectAction();
            }

            _logger.LogWarning("Unknown role for user {UserId}: {Role}", userInfo.Id, userInfo.Role);
            return RedirectToAction("AccessDenied", "Global");
        }
        #endregion
    }
}

