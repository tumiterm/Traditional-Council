using ForekBase.Application.Service.Municipal;
using ForekBase.Web.Models;
using ForekBase.Application.Common.Security;
using Microsoft.AspNetCore.Mvc;
using System.Diagnostics;

namespace ForekBase.Web.Controllers
{
    public class HomeController : Controller
    {
        private readonly ILogger<HomeController> _logger;
        private readonly IMunicipalityService _municipalityService;

        public HomeController(IMunicipalityService municipalityService, ILogger<HomeController> logger)
        {
            _logger = logger;
            _municipalityService = municipalityService;
        }

        public async Task<IActionResult> Index()
        {
            throw new NotImplementedException();
        }

        // Removed: this built a hardcoded R250.00 "Circumcision Registration" PayFast
        // request with no community member, no levy and no payment record, so any money
        // taken through it was untraceable. Payments go through LevyController, which
        // records them and settles only on a verified gateway notification.

        public IActionResult Default()
        {
            return View();
        }

        public IActionResult Privacy()
        {
            return View();
        }

        [AllowAnonymousDb]
        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }

        [AllowAnonymousDb]
        public IActionResult Welcome()
        {
            return View();
        }
    }
}