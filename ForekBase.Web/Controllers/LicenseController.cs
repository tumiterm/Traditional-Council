// <copyright file="LicenseController.cs" company="Forek ICT Services">
//     Copyright © Forek ICT Services.
// </copyright>
// Created By:      Itumeleng Oliphant - (on DESKTOP-72504AI)
// Created Date:    31/05/2023 20:53 PM
// Purpose:         Defines the LicenseController class

#region Usings
using ForekBase.Application.Common.Interfaces.Licensing;
using ForekBase.Domain.Entities.ViewModels.Authentication;
using Microsoft.AspNetCore.Mvc;
#endregion

namespace ForekBase.Web.Controllers
{
    /// <summary>
    /// Provides actions for activating, viewing, and generating product license keys for tenants within the
    /// application.
    /// </summary>
    /// <remarks>This controller manages license key workflows, including activation and status display for
    /// end users, as well as license key generation for administrators. Most actions require appropriate user
    /// authentication and may require additional authorization depending on application configuration. The controller
    /// relies on injected services for product key and tenant management, and logs relevant operations for auditing and
    /// troubleshooting purposes.</remarks>
    public class LicenseController : Controller
    {
        #region Fields
        private readonly IProductKeyService _productKeyService;
        private readonly ITenantService _tenantService;
        private readonly ILogger<LicenseController> _logger;
        #endregion

        /// <summary>
        /// Initializes a new instance of the LicenseController class with the specified product key service, tenant
        /// service, and logger.
        /// </summary>
        /// <param name="productKeyService">The service used to manage and validate product keys.</param>
        /// <param name="tenantService">The service used to manage tenant information and operations.</param>
        /// <param name="logger">The logger used to record diagnostic and operational information for the LicenseController.</param>
        /// <exception cref="ArgumentNullException">Thrown if productKeyService, tenantService, or logger is null.</exception>
        public LicenseController(IProductKeyService productKeyService, ITenantService tenantService, ILogger<LicenseController> logger)
        {
            _productKeyService = productKeyService ?? throw new ArgumentNullException(nameof(productKeyService));
            _tenantService = tenantService ?? throw new ArgumentNullException(nameof(tenantService));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        }

        /// <summary>
        /// Displays the license activation page with the current active product key and available tenants.
        /// </summary>
        /// <remarks>Use this action to view the current license status and select a tenant for license
        /// activation. The view model includes a list of tenants and the active product key, if one exists.</remarks>
        /// <returns>An <see cref="IActionResult"/> that renders the activation view populated with license and tenant
        /// information.</returns>
        [HttpGet]
        public async Task<IActionResult> Activate()
        {
            var tenants = await _tenantService.GetAllAsync();
            var active = await _productKeyService.GetActiveAsync();

            var vm = new ActivateLicenseViewModel
            {
                Tenants = tenants.Select(t => new TenantOptionViewModel { Id = t.Id, Name = t.Name }).ToList(),

                ActiveKey = active == null ? null : new ProductKeyDto
                {
                    Key = active.Key,
                    ExpirationDate = active.ExpirationDate,
                    IsValid = active.IsValid
                }
            };

            return View(vm);
        }

        /// <summary>
        /// Processes a license activation request and returns the activation result view.
        /// </summary>
        /// <remarks>If the model state is invalid, the method redisplays the form with validation errors.
        /// On successful activation, the view model is updated with the activation result and any relevant
        /// messages.</remarks>
        /// <param name="vm">The view model containing license activation data and form input values. Must not be null.</param>
        /// <returns>A task that represents the asynchronous operation. The task result contains an <see cref="IActionResult"/>
        /// that renders the activation view with the updated model.</returns>
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Activate(ActivateLicenseViewModel vm)
        {
            vm.Tenants = (await _tenantService.GetAllAsync())
         .Select(t => new TenantOptionViewModel { Id = t.Id, Name = t.Name }).ToList();

            if (!ModelState.IsValid)
                return View(vm);

            var result = await _productKeyService.ActivateWithResultAsync(vm.Key, vm.TenantId, User?.Identity?.Name ?? "System");
            vm.Success = result.Success;
            vm.Message = result.Message;
            if (result.Entity != null)
            {
                vm.ActiveKey = new ProductKeyDto
                {
                    Key = result.Entity.Key,
                    ExpirationDate = result.Entity.ExpirationDate,
                    IsValid = result.Entity.IsValid
                };
            }
            return View(vm);
        }

        /// <summary>
        /// Handles HTTP GET requests to display the current status of active product keys.
        /// </summary>
        /// <returns>An <see cref="IActionResult"/> that renders the view displaying the active product keys.</returns>
        [HttpGet]
        public async Task<IActionResult> Status()
        {
            var active = await _productKeyService.GetActiveAsync();
            return View(active);
        }

        /// <summary>
        /// Generates a new product key for the specified tenant and redirects to the activation page.
        /// </summary>
        /// <remarks>This action is intended for administrative use and should be protected to restrict
        /// access to authorized users only. The generated product key is stored in temporary data for use on the
        /// activation page.</remarks>
        /// <param name="tenantId">The unique identifier of the tenant for whom the product key is generated.</param>
        /// <param name="durationDays">The number of days the generated product key will remain valid. Defaults to 30 days.</param>
        /// <param name="price">The price associated with the generated product key. Defaults to 0.</param>
        /// <returns>A redirect to the activation page after the product key is generated.</returns>
        // Admin-only (add [Authorize(Roles="Admin")] as needed)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Generate(Guid tenantId, int durationDays = 30, decimal price = 0)
        {
            var key = await _productKeyService.GenerateAsync(tenantId, durationDays, price, User?.Identity?.Name ?? "System");
            TempData["GenKey"] = key.Key;
            return RedirectToAction(nameof(Activate));
        }
    }
}