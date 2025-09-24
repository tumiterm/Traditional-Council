using Microsoft.AspNetCore.Mvc;

namespace ForekBase.Web.Controllers.Handlers.Alerts
{
    public class NotificationController : Controller
    {
        public IActionResult SendNotification()
        {
            return View();
        }
    }
}
