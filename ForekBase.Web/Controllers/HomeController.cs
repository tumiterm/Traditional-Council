using ForekBase.Application.Service.Finance.Payfast;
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
        private readonly IPayfastService _payfastService;

        public HomeController(IMunicipalityService municipalityService, ILogger<HomeController> logger, IPayfastService payfastService)
        {
            _logger = logger;
            _municipalityService = municipalityService;
            _payfastService = payfastService;
        }

        public async Task<IActionResult> Index()
        {
            throw new NotImplementedException();
        }

        public IActionResult Pay()
        {
            var formData = _payfastService.GeneratePaymentData("Circumcision Registration", 250.00m);
            ViewBag.PayFastUrl = _payfastService.GetPayFastUrl();

            return View(formData);
        }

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