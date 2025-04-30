using Microsoft.AspNetCore.Mvc;

namespace ForekBase.Web.Controllers.Handlers.PlotHandler
{
    public class PlotController : Controller
    {
        [HttpGet]
        public IActionResult PlotRegistration()
        {
            return View();
        }
    }
}
