using ForekBase.Application.Service.Alerts;
using ForekBase.Application.Service.Municipal;
using ForekBase.Domain.Entities.Alerts;
using ForekBase.Web.Models;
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

        public IActionResult Default()
        {
            return View();
        }

        public IActionResult Privacy()
        {
            return View();
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }
    }
}