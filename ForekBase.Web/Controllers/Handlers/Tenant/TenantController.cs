using ForekBase.Application.Common.Interfaces.Licensing;
using ForekBase.Domain.Entities;
using ForekBase.Domain.Entities.Enums;
using Microsoft.AspNetCore.Mvc;

namespace ForekBase.Web.Controllers.Handlers.Tenant
{
    public class TenantController : Controller
    {
        #region Private Fields
        private readonly ITenantService _tenantService;
        private readonly ILogger<TenantController> _logger;
        #endregion

        public TenantController(ITenantService tenantService, ILogger<TenantController> logger)
        {
            _tenantService = tenantService ?? throw new ArgumentNullException(nameof(tenantService));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        }

        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var tenants = await _tenantService.GetAllAsync();
            var ordered = tenants.OrderBy(t => t.Name).ToList();
            return View(ordered);
        }

        [HttpGet]
        public IActionResult Create()
        {
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(string name, string contactEmail)
        {
            if (string.IsNullOrWhiteSpace(name))
            {
                ModelState.AddModelError(nameof(name), "Tenant name is required.");
                return View();
            }

            try
            {
                await _tenantService.CreateAsync(name.Trim(), contactEmail?.Trim(), User?.Identity?.Name ?? "System");
                TempData["success"] = "Tenant created successfully.";
                return RedirectToAction(nameof(Index));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to create tenant.");
                TempData["error"] = ex.Message;
                return View();
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Activate(Guid id)
        {
            if (id == Guid.Empty) return BadRequest();

            await _tenantService.ActivateAsync(id, User?.Identity?.Name ?? "System");
            TempData["success"] = "Tenant activated.";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Suspend(Guid id)
        {
            if (id == Guid.Empty) return BadRequest();

            await _tenantService.SuspendAsync(id, User?.Identity?.Name ?? "System");
            TempData["success"] = "Tenant suspended.";
            return RedirectToAction(nameof(Index));
        }
    }
}