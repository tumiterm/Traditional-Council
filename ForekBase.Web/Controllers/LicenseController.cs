using ForekBase.Application.Common.Interfaces.Licensing;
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

        public LicenseController(IProductKeyService productKeyService,
                                 ITenantService tenantService,
                                 ILogger<LicenseController> logger)
        {
            _productKeyService = productKeyService;
            _tenantService = tenantService;
            _logger = logger;
        }

        [HttpGet]
        public async Task<IActionResult> Activate()
        {
            var tenants = await _tenantService.GetAllAsync();
            ViewBag.Tenants = tenants.Select(t => new { t.Id, t.Name }).ToList();
            var active = await _productKeyService.GetActiveAsync();
            if (active != null && active.IsValid)
            {
                ViewBag.ActiveKey = active;
            }
            return View(new ActivateProductKeyViewModel());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Activate(ActivateProductKeyViewModel vm)
        {
            var tenants = await _tenantService.GetAllAsync();
            ViewBag.Tenants = tenants.Select(t => new { t.Id, t.Name }).ToList();

            if (!ModelState.IsValid)
                return View(vm);

            var (success, error, entity) = await _productKeyService.ActivateAsync(vm.Key, vm.TenantId, User?.Identity?.Name ?? "System");
            vm.Success = success;
            vm.Message = success ? "Product key activated." : error;

            if (success)
            {
                ViewBag.ActiveKey = entity;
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