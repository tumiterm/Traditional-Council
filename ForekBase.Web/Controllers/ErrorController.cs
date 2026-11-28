using ForekBase.Application.Common.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace ForekBase.Web.Controllers
{
    public class ErrorController : Controller
    {
        // [AllowAnonymous] alone satisfied the framework but not the database layer, so
        // the error page itself answered 403. [AllowAnonymousDb] covers both.
        [AllowAnonymousDb]
        [Route("Error")]
        public IActionResult Error()
        {
            var exceptionHandlerPathFeature = HttpContext.Features.Get<IExceptionHandlerPathFeature>();

            ViewBag.ExceptionPath = exceptionHandlerPathFeature.Path;

            ViewBag.ExceptionMessage = exceptionHandlerPathFeature.Error.Message;

            ViewBag.StackTrace = exceptionHandlerPathFeature.Error.StackTrace;

            TempData["error"] = $"Error: {exceptionHandlerPathFeature.Error.Message}";

            return View("Error");
        }
    }
}
