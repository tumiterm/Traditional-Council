using ForekBase.Application.Common.Interfaces.Licensing;
using ForekBase.Domain.Entities.ViewModels.Authentication;
using ForekBase.Web.Models.Licensing;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using System;
using System.Linq;
using System.Threading.Tasks;

namespace ForekBase.Web.Controllers
{
    public class LicenseController : Controller
    {
        private readonly IProductKeyService _productKeyService;
        private readonly ITenantService _tenantService;
        private readonly ILogger<LicenseController> _logger;

        public LicenseController(IProductKeyService productKeyService, ITenantService tenantService, ILogger<LicenseController> logger)
        {
            _productKeyService = productKeyService;
            _tenantService = tenantService;
            _logger = logger;
        }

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

        [HttpGet]
        public async Task<IActionResult> Status()
        {
            var active = await _productKeyService.GetActiveAsync();
            return View(active);
        }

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