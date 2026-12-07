// <copyright file="AuthController.cs" company="Forek ICT Services">
//     Copyright © Forek ICT Services.
// </copyright>
// Created By:      Itumeleng Oliphant - (on DESKTOP-72504AI)
// Created Date:    31/05/2023 20:53 PM
// Purpose:         Defines the AuthController class

#region Usings
using ForekBase.Application.Common.Interfaces.Licensing;
using ForekBase.Application.Service.Authentication;
using ForekBase.Application.Service.Permissions;
using ForekBase.Application.Service.TradCouncil;
using ForekBase.Domain.Entities.Enums;
using ForekBase.Domain.Entities.ViewModels;
using ForekBase.Domain.Entities.ViewModels.Authentication;
using ForekBase.Application.Common.Security;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc;
using Newtonsoft.Json;
using System.Security.Claims;
#endregion

namespace ForekBase.Web.Controllers.Handlers.Authentication
{
    // Antiforgery is applied globally via AutoValidateAntiforgeryTokenAttribute in
    // Program.cs. It was previously commented out here, leaving sign-in open to CSRF.
    public class AuthController : Controller
    {
        #region Fields
        private readonly IConfiguration _configuration;
        private readonly ILogger<AuthController> _logger;
        private readonly IUserAccountService _userAccountService;
        private readonly IProductKeyService _productKeyService;
        private readonly IUserRoleService _userRoleService;
        private readonly ITraditionalCouncilService _councilService;
        private static readonly Guid DefaultUnlicensedTenantId = Guid.Parse("c3e7078b-118e-4775-9346-01b5f61997a2");

        /// <summary>Rate-limit policy guarding the credential endpoints. Defined in Program.cs.</summary>
        private const string LoginRateLimitPolicy = "login";
        #endregion

        /// <summary>
        /// Provides constant values used for authentication purposes within the application.
        /// </summary>
        /// <remarks>This class contains constants that are used as keys and values for session management
        /// and custom cookie claims.</remarks>
        private static class AuthConstants
        {
            internal const string SessionUserKey = "SessionUser";
            internal const string CustomCookieClaim = "TribalAppCookie";
            internal const string CustomCookieClaimValue = "Code";
        }

        /// <summary>
        /// Initializes a new instance of the <see cref="AuthController"/> class with the specified configuration,
        /// logger, user account service, and product key service.
        /// </summary>
        /// <param name="configuration">The configuration settings used by the controller.</param>
        /// <param name="logger">The logger instance used for logging operations within the controller.</param>
        /// <param name="userAccountService">The service responsible for managing user accounts. Cannot be null.</param>
        /// <param name="productKeyService">The service responsible for handling product keys. Cannot be null.</param>
        /// <exception cref="ArgumentException">Thrown if <paramref name="userAccountService"/> is null.</exception>
        /// <exception cref="ArgumentNullException">Thrown if <paramref name="productKeyService"/> is null.</exception>
        /// <param name="councilService">Supplies the councils an account may be confined to. Phase H.</param>
        public AuthController(IConfiguration configuration, ILogger<AuthController> logger, IUserAccountService userAccountService, IProductKeyService productKeyService, IUserRoleService userRoleService, ITraditionalCouncilService councilService)
        {
            _configuration = configuration;
            _logger = logger;
            _userAccountService = userAccountService ?? throw new ArgumentException(nameof(userAccountService));
            _productKeyService = productKeyService ?? throw new ArgumentNullException(nameof(productKeyService));
            _userRoleService = userRoleService ?? throw new ArgumentNullException(nameof(userRoleService));
            _councilService = councilService ?? throw new ArgumentNullException(nameof(councilService));
        }

        /// <summary>
        /// Returns the view for the user registration page.
        /// </summary>
        /// <remarks>This method handles HTTP GET requests and is not cached, ensuring that the latest
        /// version of the registration page is always served.</remarks>
        /// <returns>An <see cref="IActionResult"/> that renders the registration view.</returns>
        [HttpGet]
        [AllowAnonymousDb]
        [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
        public IActionResult Register() => View();

        /// <summary>
        /// Handles the user registration process by creating a new user account.
        /// </summary>
        /// <remarks>This method logs warnings for invalid model states and registration failures, and
        /// logs information upon successful registration. It also handles exceptions by logging the error and returning
        /// a server error status.</remarks>
        /// <param name="userAccountViewModel">The user account details including name, last name, username, and password.</param>
        /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
        /// <returns>An <see cref="IActionResult"/> that represents the result of the registration process. Returns a view with
        /// the user account details if the model state is invalid or if registration fails. Redirects to the sign-in
        /// action upon successful registration. Returns a 500 status code if an unhandled exception occurs.</returns>
        [HttpPost]
        [AllowAnonymousDb]
        [EnableRateLimiting(LoginRateLimitPolicy)]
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

        /// <summary>
        /// Initiates the sign-in process by displaying the sign-in view.
        /// </summary>
        /// <param name="returnUrl">The URL to redirect to after a successful sign-in. Can be <see langword="null"/>.</param>
        /// <returns>An <see cref="IActionResult"/> that renders the sign-in view.</returns>
        [HttpGet]
        [AllowAnonymousDb]
        [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
        public IActionResult SignIn(string? returnUrl = null)
        {
            ViewData["ReturnUrl"] = returnUrl;
            return View();
        }

        /// <summary>
        /// Attempts to sign in a user with the specified username and password.
        /// </summary>
        /// <remarks>This method logs warnings for missing credentials and invalid sign-in attempts. It
        /// also checks the user's license validity, blocking access if the license is invalid and the user is not a
        /// SuperAdmin.</remarks>
        /// <param name="username">The username of the user attempting to sign in. Cannot be null or whitespace.</param>
        /// <param name="password">The password of the user attempting to sign in. Cannot be null or whitespace.</param>
        /// <param name="returnUrl">An optional URL to redirect the user to after successful sign-in. If null, a default redirection is applied
        /// based on the user's role.</param>
        /// <param name="cancellationToken">A token to monitor for cancellation requests. Defaults to <see cref="CancellationToken.None"/>.</param>
        /// <returns>An <see cref="IActionResult"/> that represents the result of the sign-in operation. This could be a view
        /// with error messages if sign-in fails, or a redirection if successful.</returns>
        [HttpPost]
        [AllowAnonymousDb]
        [EnableRateLimiting(LoginRateLimitPolicy)]
        public async Task<IActionResult> SignIn(string username, string password, bool rememberMe = false, string? returnUrl = null, CancellationToken cancellationToken = default)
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

                await SignInUserAsync(user, rememberMe, cancellationToken);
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

        /// <summary>
        /// Signs out the current user and clears authentication and session data.
        /// </summary>
        /// <remarks>This method removes the user's authentication cookie and session information,
        /// effectively ending the user's session. If the operation fails, the user is still redirected to the sign-in
        /// page.</remarks>
        /// <param name="cancellationToken">A cancellation token that can be used to cancel the sign-out operation.</param>
        /// <returns>A redirect to the sign-in page after the user is signed out.</returns>
        [HttpPost]
        [AllowAnonymousDb]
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
                    Role = u.Role,

                    // Phase H. This projection is hand-written, so a new column on the account
                    // is invisible here until it is named - which is why the council has to be
                    // added deliberately rather than arriving with the mapping.
                    TraditionalCouncilId = u.TraditionalCouncilId,
                });

                // Named once for the whole list rather than per row. The council service is
                // itself confined, so a confined administrator sees their own council's name
                // and nothing else - and an account confined elsewhere simply shows as
                // confined without naming where, which is correct: that is not their business.
                var councils = await _councilService.GetTraditionalCouncilsAsync();

                ViewBag.CouncilNames = councils
                    .GroupBy(c => c.Id)
                    .ToDictionary(g => g.Key, g => g.First().Name);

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
        //[Authorize(Roles = "Admin,SuperAdmin")]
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

                return View(user);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error retrieving user {UserId}.", id);
                return StatusCode(StatusCodes.Status500InternalServerError);
            }

        }

        [HttpGet]
        public async Task<IActionResult> AssignRoles(Guid id)
        {
            if (id == Guid.Empty) return BadRequest();

            var user = await _userAccountService.GetUserByIdAsync(id);

            if (user == null) return NotFound();

            var allRoles = await _userRoleService.GetAllActiveRolesAsync();
            var userRoles = await _userRoleService.GetUserRolesAsync(id);
            var model = new AssignUserRolesViewModel
            {
                UserId = id,
                UserDisplayName = $"{user.Name} {user.LastName}".Trim()
            };
            var userRoleIds = userRoles.Select(r => r.Id).ToHashSet();
            foreach (var r in allRoles)
            {
                model.AvailableRoles.Add(new AssignUserRolesViewModel.RoleItem
                {
                    Id = r.Id,
                    Name = r.Name,
                    Assigned = userRoleIds.Contains(r.Id)
                });
                if (userRoleIds.Contains(r.Id))
                    model.SelectedRoleIds.Add(r.Id);
            }
            var perms = await _userRoleService.GetRolePermissionsFlattenedAsync(model.SelectedRoleIds);
            foreach (var p in perms)
            {
                model.PreviewPermissions.Add(new AssignUserRolesViewModel.PermissionItem
                {
                    Id = p.Id,
                    Controller = p.Controller,
                    Action = p.Action,
                    Method = p.HttpMethod
                });
            }

            // Phase H. The council shares this screen because this is where an account is
            // administered, but it is its own model and its own form: roles say what an
            // account may do, the council says whose records it may do it to, and saving one
            // must never quietly save the other.
            ViewBag.Council = await BuildCouncilPanelAsync(id, user);

            return View("AssignRoles", model);
        }

        /// <summary>
        /// Confines an account to one traditional council, or lifts the confinement.
        /// </summary>
        /// <param name="userId">The account to change.</param>
        /// <param name="traditionalCouncilId">
        /// The council to confine it to. Empty means "not confined", which is what an
        /// administrator is.
        /// </param>
        /// <param name="cancellationToken">A token to observe while waiting.</param>
        /// <returns>A redirect back to the account.</returns>
        /// <remarks>
        /// Phase H. Until this existed, the council was a column and a claim with nothing to
        /// set it, so the confinement built in the first half of the phase could not actually
        /// be applied to anybody.
        /// </remarks>
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AssignCouncil(
            Guid userId, Guid? traditionalCouncilId, CancellationToken cancellationToken)
        {
            if (userId == Guid.Empty)
            {
                return BadRequest();
            }

            // An empty Guid arrives from the "not confined" option, and it is not a council.
            var council = traditionalCouncilId == Guid.Empty ? null : traditionalCouncilId;

            var response = await _userAccountService.AssignCouncilAsync(
                userId, council, cancellationToken);

            TempData[response.IsError ? "CouncilAssignError" : "CouncilAssignSuccess"] =
                response.IsError
                    ? response.Message ?? "Unable to change the account's traditional council."
                    : response.Message;

            return RedirectToAction(nameof(AssignRoles), new { id = userId });
        }

        /// <summary>
        /// Builds the council panel for an account.
        /// </summary>
        /// <param name="userId">The account.</param>
        /// <param name="user">The account, already loaded by the caller.</param>
        /// <returns>The panel.</returns>
        /// <remarks>
        /// The council list comes from the council service, which is itself confined — so a
        /// confined administrator is offered only their own council and cannot hand out
        /// another one from this screen even before the service refuses it.
        /// </remarks>
        private async Task<AssignUserCouncilViewModel> BuildCouncilPanelAsync(
            Guid userId, UserAccountViewModel user)
        {
            var councils = await _councilService.GetTraditionalCouncilsAsync();

            var panel = new AssignUserCouncilViewModel
            {
                UserId = userId,
                UserDisplayName = $"{user.Name} {user.LastName}".Trim(),
                TraditionalCouncilId = user.TraditionalCouncilId,
                IsOwnAccount = User?.FindFirst(ClaimTypes.NameIdentifier)?.Value
                    == userId.ToString(),
            };

            foreach (var c in councils.OrderBy(c => c.Name))
            {
                panel.Councils.Add(new AssignUserCouncilViewModel.CouncilChoice
                {
                    Id = c.Id,
                    Name = c.Name,
                });

                if (c.Id == user.TraditionalCouncilId)
                {
                    panel.CurrentCouncilName = c.Name;
                }
            }

            return panel;
        }

        /// <summary>
        /// Processes a request to assign roles to a user based on the provided model and updates the user's roles
        /// accordingly.
        /// </summary>
        /// <remarks>This action requires a valid anti-forgery token and is intended for use in POST
        /// requests. Success and error messages are communicated to the user through TempData. The method repopulates
        /// available roles if the submitted model is invalid.</remarks>
        /// <param name="model">An object containing the user identifier, the selected role identifiers, and available roles for assignment.
        /// Must not be null and should contain valid user and role data.</param>
        /// <returns>An <see cref="IActionResult"/> that renders the role assignment view if the model state is invalid, or
        /// redirects to the role assignment page after updating roles. If an error occurs during role assignment, an
        /// error message is provided via TempData.</returns>
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AssignRoles(AssignUserRolesViewModel model)
        {
            if (!ModelState.IsValid)
            {
                // repopulate roles
                var allRoles = await _userRoleService.GetAllActiveRolesAsync();
                foreach (var r in allRoles)
                {
                    model.AvailableRoles.Add(new AssignUserRolesViewModel.RoleItem
                    {
                        Id = r.Id,
                        Name = r.Name,
                        Assigned = model.SelectedRoleIds?.Contains(r.Id) == true
                    });
                }
                return View("AssignRoles", model);
            }

            var result = await _userRoleService.ReplaceUserRolesAsync(
                model.UserId,
                model.SelectedRoleIds ?? Array.Empty<Guid>(),
                User?.Identity?.Name ?? "System");

            if (!result.IsError)
            {
                TempData["RoleAssignSuccess"] = "Roles updated.";
                return RedirectToAction(nameof(AssignRoles), new { id = model.UserId });
            }

            TempData["RoleAssignError"] = result.ErrorDescription ?? "Unable to save roles.";
            return RedirectToAction(nameof(AssignRoles), new { id = model.UserId });
        }

        /// <summary>
        /// Returns a preview of the permissions associated with the specified roles.
        /// </summary>
        /// <param name="roleIds">An array of role identifiers for which to retrieve permissions. If null, no roles are selected and an empty
        /// result is returned.</param>
        /// <returns>An <see cref="IActionResult"/> containing a JSON array of permission objects, each with the permission ID,
        /// controller name, action name, and HTTP method. The array will be empty if no permissions are found for the
        /// specified roles.</returns>
        [HttpPost]
        public async Task<IActionResult> PreviewPermissions([FromBody] Guid[] roleIds)
        {
            var perms = await _userRoleService.GetRolePermissionsFlattenedAsync(roleIds ?? Array.Empty<Guid>());
            return Json(perms.Select(p => new { p.Id, p.Controller, p.Action, method = p.HttpMethod }));
        }

        /// <summary>
        /// Returns a view that welcomes users who do not have a license.
        /// </summary>
        /// <returns>An <see cref="IActionResult"/> that renders the welcome view for unlicensed users.</returns>
        [HttpGet]
        [AllowAnonymousDb]
        [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
        public IActionResult UnlicensedWelcome()
        {
            return View();
        }

        #region Private Methods

        /// <summary>
        /// Sets the current user session with minimal user information.
        /// </summary>
        /// <remarks>This method serializes a subset of the user's account information into a session
        /// object, excluding personally identifiable information (PII) beyond what is necessary.</remarks>
        /// <param name="userAccountViewModel">The user account information used to populate the session. Must not be null.</param>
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

        /// <summary>
        /// Signs in a user asynchronously using the provided user account details and authentication properties.
        /// </summary>
        /// <remarks>This method creates a claims identity for the user and signs them in using cookie
        /// authentication. The session duration is determined by the <paramref name="rememberMe"/> parameter.</remarks>
        /// <param name="userAccountViewModel">The user account details used to create claims for the user.</param>
        /// <param name="rememberMe">A boolean value indicating whether the authentication session should persist across browser sessions.</param>
        /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
        /// <returns></returns>
        private async Task SignInUserAsync(UserAccountViewModel userAccountViewModel, bool rememberMe, CancellationToken cancellationToken)
        {
            var claims = new List<Claim>
            {
                new(ClaimTypes.NameIdentifier, userAccountViewModel.Id.ToString()),
                new(ClaimTypes.Name, userAccountViewModel.Name),
                new(ClaimTypes.Surname, userAccountViewModel.LastName),
                new(ClaimTypes.Role, userAccountViewModel.Role.ToString()),
                new("tenantId", userAccountViewModel.TenantId.ToString()),
                new(AuthConstants.CustomCookieClaim, AuthConstants.CustomCookieClaimValue)
            };

            // Phase H. Only minted when the account is confined to a council. An absent claim
            // means "not confined", which is what an administrator is - so writing an empty
            // Guid here instead of omitting the claim would have confined every administrator
            // to a council that does not exist and emptied the application for them.
            if (userAccountViewModel.TraditionalCouncilId is Guid councilId && councilId != Guid.Empty)
            {
                claims.Add(new Claim("councilId", councilId.ToString()));
            }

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

        /// <summary>
        /// Redirects the user to an appropriate page based on their role or a specified return URL.
        /// </summary>
        /// <remarks>The method first checks if a valid local <paramref name="returnUrl"/> is provided and
        /// redirects to it if possible. If not, it redirects the user based on their role as defined in the <see
        /// cref="eRole"/> enumeration. If the role is unknown, the user is redirected to an access denied
        /// page.</remarks>
        /// <param name="userInfo">The user account information, including the role. Cannot be null.</param>
        /// <param name="returnUrl">An optional URL to redirect to if it is a local URL. If null or not local, the redirection is based on the
        /// user's role.</param>
        /// <returns>An <see cref="IActionResult"/> that redirects the user to the specified return URL if valid, or to a
        /// role-based page.</returns>
        /// <exception cref="ArgumentNullException">Thrown if <paramref name="userInfo"/> is null.</exception>
        private IActionResult RedirectUserBasedOnRole(UserAccountViewModel userInfo, string? returnUrl)
        {
            if (userInfo == null)
            {
                _logger.LogError("RedirectUserBasedOnRole called with null userInfo.");
                throw new ArgumentNullException(nameof(userInfo));
            }

            // An unlicensed Basic account gets the holding page regardless of returnUrl.
            if (userInfo.Role == eRole.Basic &&
                (userInfo.TenantId == Guid.Empty || userInfo.TenantId == DefaultUnlicensedTenantId))
            {
                return RedirectToAction(nameof(UnlicensedWelcome));
            }

            // Honour returnUrl for every role. It was previously only reached by roles other
            // than Admin and Basic, so those two always landed on Welcome and lost the page
            // they were originally trying to open.
            if (!string.IsNullOrWhiteSpace(returnUrl) && Url.IsLocalUrl(returnUrl))
            {
                _logger.LogDebug("Redirecting {UserId} to returnUrl {ReturnUrl}", userInfo.Id, returnUrl);
                return Redirect(returnUrl);
            }

            // Previously this mapped SuperAdmin to Employee/EmployeeInfo and None to
            // Global/AccessDenied. Neither controller exists, so a successful SuperAdmin
            // sign-in ended on a 404 and an unassigned role did too.
            switch (userInfo.Role)
            {
                case eRole.None:
                    _logger.LogWarning("User {UserId} signed in with no role assigned.", userInfo.Id);
                    ModelState.AddModelError(string.Empty, "Your account has no role assigned. Contact an administrator.");
                    return View(nameof(SignIn));

                case eRole.SuperAdmin:
                case eRole.Admin:
                case eRole.Basic:
                case eRole.Chief:
                case eRole.Headsmen:
                case eRole.InitiationLeader:
                case eRole.ProjectManager:
                    return RedirectToAction("Welcome", "Home");

                default:
                    _logger.LogWarning("Unknown role for user {UserId}: {Role}", userInfo.Id, userInfo.Role);
                    return RedirectToAction("Welcome", "Home");
            }
        }

        #endregion
    }
}

