// <copyright file="AuthController.cs" company="Forek ICT Services">
//     Copyright © Forek ICT Services.
// </copyright>
// Created By:      Itumeleng Oliphant - (on DESKTOP-72504AI)
// Created Date:    31/05/2023 20:53 PM
// Purpose:         Defines the AuthController class

#region Usings
using ForekBase.Application.Common.Interfaces;
using ForekBase.Application.Service.Authentication;
using ForekBase.Domain.Entities.ViewModels.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Mvc;
using Newtonsoft.Json;
using System.Security.Claims;
using ForekBase.Domain.Entities.Enums;
#endregion

namespace ForekBase.Web.Controllers.Handlers.Authentication
{
    public class AuthController : Controller
    {
        #region Private Variables
        private IConfiguration _configuration;
        private readonly IUnitOfWork _context;
        private IWebHostEnvironment _hostEnvironment;
        private readonly ILogger<AuthController> _logger;
        private readonly IUserAccountService _userAccountService;
        #endregion
        public AuthController(IConfiguration configuration, IUnitOfWork context, IWebHostEnvironment hostEnvironment, ILogger<AuthController> logger, IUserAccountService userAccountService)
        {
            _configuration = configuration;
            _context = context;
            _hostEnvironment = hostEnvironment;
            _logger = logger;
            _userAccountService = userAccountService;
        }

        public IActionResult Register() => View();

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Register(UserAccountViewModel userAccountViewModel)
        {
            if (!ModelState.IsValid)
            {
                _logger.LogWarning("Invalid model state during registration attempt.");
                return View(userAccountViewModel);
            }

            var user = await _userAccountService.RegisterAsync(userAccountViewModel);

            if (user.IsError)
            {
                _logger.LogError("Registration failed: {ErrorMessage}", user.Message);
                ModelState.AddModelError(string.Empty, user.Message ?? "An error occurred during registration.");
                return View(userAccountViewModel);
            }

            _logger.LogInformation("User registered successfully: {Username}", userAccountViewModel.Username);
            return RedirectToAction(nameof(SignIn));
        }
        public IActionResult SignIn() => View();

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SignIn(string username, string password)
        {
            if (string.IsNullOrWhiteSpace(username) || string.IsNullOrWhiteSpace(password))
            {
                _logger.LogWarning("Sign-in attempt with missing username or password.");
                ModelState.AddModelError(string.Empty, "Username and password are required.");
                return View();
            }

            var user = await _userAccountService.SignInAsync(username, password);

            if (user == null)
            {
                _logger.LogWarning("Sign-in failed for username: {Username}", username);
                ModelState.AddModelError(string.Empty, "Invalid username or password.");
                return View();
            }

            await SignInUserAsync(user, true);
            SetUserSession(user);
            _logger.LogInformation("User signed in successfully: {Username}", username);
            return RedirectUserBasedOnRole(user, null);
        }

        /// <summary>
        /// Sets the user session information after a successful login.
        /// </summary>
        /// <param name="userAccountViewModel">The user information.</param>
        private void SetUserSession(UserAccountViewModel userAccountViewModel)
        {
            var sessionUser = new
            {
                Id = userAccountViewModel.Id,
                Name = userAccountViewModel.Name,
                LastName = userAccountViewModel.LastName,
                Role = userAccountViewModel.Role
            };
            HttpContext.Session.SetString("SessionUser", JsonConvert.SerializeObject(sessionUser));
        }

        /// <summary>
        /// Signs in the user by creating claims and setting authentication cookies.
        /// </summary>
        /// <param name="userAccountViewModel">The user information.</param>
        /// <param name="rememberMe">Indicates whether to persist the login.</param>
        /// <returns>A Task representing the asynchronous operation.</returns>
        private async Task SignInUserAsync(UserAccountViewModel userAccountViewModel, bool rememberMe)
        {
            var claims = new List<Claim>
            {
                new Claim(ClaimTypes.NameIdentifier, userAccountViewModel.Id.ToString()),
                new Claim(ClaimTypes.Name, userAccountViewModel.Name),
                new Claim(ClaimTypes.Surname, userAccountViewModel.LastName),
                new Claim(ClaimTypes.Role, userAccountViewModel.Role.ToString()),
                new Claim("TribalAppCookie", "Code")
            };

            var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);

            var principal = new ClaimsPrincipal(identity);

            await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, principal, new AuthenticationProperties
            {
                IsPersistent = rememberMe
            });

            // await UpdateUserLastLoginAsync(userInfo);

        }

        /// <summary>
        /// Redirects the user to the appropriate page based on their role and active status.
        /// </summary>
        /// <param name="userInfo">The user information containing role and status.</param>
        /// <param name="returnUrl">Optional return URL after login.</param>
        /// <returns>An IActionResult representing the redirect.</returns>
        private IActionResult RedirectUserBasedOnRole(UserAccountViewModel userInfo, string? returnUrl)
        {
            if (userInfo == null)
            {
                _logger.LogError("RedirectUserBasedOnRole called with null userInfo.");
                throw new ArgumentNullException(nameof(userInfo));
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

            _logger.LogWarning("Unknown role for user: {Role}", userInfo.Role);
            return RedirectToAction("AccessDenied", "Global");
        }
    }
}

