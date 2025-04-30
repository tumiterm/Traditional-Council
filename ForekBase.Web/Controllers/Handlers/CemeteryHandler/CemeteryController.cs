using Microsoft.AspNetCore.Mvc;

namespace ForekBase.Web.Controllers.Handlers.CemeteryHandler
{
    public class CemeteryController : Controller
    {
        public IActionResult CreateCemetery()
        {
            return View();
        }
    }
}
