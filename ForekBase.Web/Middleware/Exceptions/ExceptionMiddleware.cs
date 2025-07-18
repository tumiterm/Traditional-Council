// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Created By:      IF Oliphant (on IFOliphantPC)
// Created Date:    18/Jul/2025 13:57 PM
// Purpose:         Defines the ExceptionMiddleware Class

using Microsoft.AspNetCore.Mvc.Infrastructure;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ViewFeatures;

namespace ForekBase.Web.Middleware.Exceptions
{
    /// <summary>
    /// Middleware for handling unhandled exceptions in the application, providing user-friendly error messages
    /// via TempData for web requests and JSON responses for API requests, while logging detailed error information.
    /// </summary
    public class ExceptionMiddleware
    {
        private readonly RequestDelegate _next;
        private readonly ILogger<ExceptionMiddleware> _logger;

        /// <summary>
        /// Initializes a new instance of the <see cref="ExceptionMiddleware"/> class.
        /// </summary>
        /// <param name="next">The next middleware in the request pipeline.</param>
        /// <param name="logger">The logger instance for recording exception details.</param>
        public ExceptionMiddleware(RequestDelegate next, ILogger<ExceptionMiddleware> logger)
        {
            _next = next;
            _logger = logger;
        }

        /// <summary>
        /// Processes an HTTP request and catches any unhandled exceptions, rendering an error view for web requests
        /// or returning a JSON error response for API requests.
        /// </summary>
        /// <param name="context">The HTTP context for the current request.</param>
        /// <returns>A task representing the asynchronous operation.</returns>
        public async Task InvokeAsync(HttpContext context)
        {
            try
            {
                await _next(context);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Unhandled exception occurred in {Path}", context.Request.Path);

                if (context.Request.Path.StartsWithSegments("/api"))
                {
                    // Handle API requests
                    context.Response.StatusCode = 500;
                    await context.Response.WriteAsJsonAsync(new { error = "An unexpected error occurred." });
                }
                else
                {
                    // Handle web requests
                    var tempDataFactory = context.RequestServices.GetService<ITempDataDictionaryFactory>();
                    var tempData = tempDataFactory.GetTempData(context);
                    tempData["exception"] = "An unexpected error occurred while processing your request. Our technical team has been notified and is working to resolve the issue. We apologize for any inconvenience.";

                    var errorMessage = $"Exception in {GetControllerAndAction(context)}: {ex.Message}";
                    _logger.LogError(errorMessage);

                    var viewResult = new ViewResult
                    {
                        ViewName = context.Request.Path.Value.TrimStart('/') switch
                        {
                            "" => "Index", // Map root to Index view
                            _ => context.Request.Path.Value.TrimStart('/') // Use path as view name
                        },
                        TempData = tempData
                    };

                    // Execute the result to render the view
                    var executor = context.RequestServices.GetService<IActionResultExecutor<ViewResult>>();
                    var viewContext = new ActionContext(context, new Microsoft.AspNetCore.Routing.RouteData(), new Microsoft.AspNetCore.Mvc.Abstractions.ActionDescriptor());
                    await executor.ExecuteAsync(viewContext, viewResult);
                }
            }
        }

        /// <summary>
        /// Retrieves the controller and action names from the current request's route data.
        /// </summary>
        /// <param name="context">The HTTP context containing route information.</param>
        /// <returns>A string in the format 'Controller.Action' or 'UnknownController.UnknownAction' if route data is unavailable.</returns>
        private string GetControllerAndAction(HttpContext context)
        {
            var routeData = context.GetRouteData();
            var controller = routeData?.Values["controller"]?.ToString() ?? "UnknownController";
            var action = routeData?.Values["action"]?.ToString() ?? "UnknownAction";
            return $"{controller}.{action}";
        }
    }
}
