using ForekBase.Application.Service.Alerts;
using ForekBase.Domain.Entities.Alerts;
using ForekBase.Web.Models;
using Microsoft.AspNetCore.Mvc;
using System.Diagnostics;

namespace ForekBase.Web.Controllers
{
    public class HomeController : Controller
    {
        private readonly ILogger<HomeController> _logger;
        private readonly INotificationService _notificationService;

        public HomeController(INotificationService notificationService,ILogger<HomeController> logger)
        {
            _logger = logger;
            _notificationService = notificationService;
        }

        public async Task<IActionResult> Index()
        {
            var request = new NotificationRequest
            {
                Subject = "Welcome - Test",
                Message = "Hi there! This is a test notification.",
                Channel = Domain.Entities.Enums.eNotificationChannel.Email,
                Recipients = new List<NotificationRecipient>
                {
                    new NotificationRecipient
                    {
                        Name = "System",
                        EmailAddress = "fortuneismaname@gmail.com",
                        PhoneNumber = "0614422285",
                    }
                }
            };

            await _notificationService.SendNotificationAsync(request);

            return View();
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