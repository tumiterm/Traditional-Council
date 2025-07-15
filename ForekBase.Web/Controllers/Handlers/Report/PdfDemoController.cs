// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Created By:      IF Oliphant (on IFOliphantPC)
// Created Date:    06/Jul/2025 18:49 PM
// Purpose:         Defines the PdfDemoController.

#region Usings
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.Razor;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
#endregion

namespace ForekBase.Web.Controllers.Handlers.Report
{
    /// <summary>
    /// Controller responsible for demonstrating PDF generation using Razor views and IronPDF.
    /// </summary>
    public class PdfDemoController : Controller
    {
        #region Fields
        private readonly IRazorViewEngine _viewEngine;
        private readonly ITempDataProvider _tempDataProvider;
        private readonly IServiceProvider _serviceProvider;
        #endregion

        /// <summary>
        /// Initializes a new instance of the <see cref="PdfDemoController"/> class.
        /// </summary>
        /// <param name="viewEngine">The Razor view engine used to render views to string.</param>
        /// <param name="tempDataProvider">The temp data provider used during view rendering.</param>
        /// <param name="serviceProvider">The application's service provider.</param>
        public PdfDemoController(
            IRazorViewEngine viewEngine,
            ITempDataProvider tempDataProvider,
            IServiceProvider serviceProvider)
        {
            _viewEngine = viewEngine;
            _tempDataProvider = tempDataProvider;
            _serviceProvider = serviceProvider;
        }

        /// <summary>
        /// Generates a PDF file from a Razor view and returns it as a downloadable file.
        /// </summary>
        /// <returns>A PDF file result containing the rendered content.</returns>
        [HttpGet]
        public async Task<IActionResult> ExportToPdf()
        {
            var html = await RenderViewToStringAsync("PdfDemo", "This is IronPDF testing");
            var renderer = new ChromePdfRenderer();
            var pdf = renderer.RenderHtmlAsPdf(html);
            var fileBytes = pdf.BinaryData;

            return File(fileBytes, "application/pdf", "TestExport.pdf");
        }

        /// <summary>
        /// Renders a Razor view to a string using the specified view name and model.
        /// </summary>
        /// <param name="viewName">The name of the view to render.</param>
        /// <param name="model">The model to pass to the view.</param>
        /// <returns>A string containing the rendered HTML of the view.</returns>
        /// <exception cref="InvalidOperationException">Thrown if the view cannot be found.</exception>
        private async Task<string> RenderViewToStringAsync(string viewName, object model)
        {
            var actionContext = new ActionContext(HttpContext, RouteData, ControllerContext.ActionDescriptor);
            using var sw = new StringWriter();
            var viewResult = _viewEngine.FindView(actionContext, viewName, false);

            if (!viewResult.Success)
            {
                throw new InvalidOperationException($"View {viewName} not found.");
            }

            var viewDictionary = new ViewDataDictionary(new EmptyModelMetadataProvider(), new ModelStateDictionary())
            {
                Model = model
            };

            var viewContext = new ViewContext(
                actionContext,
                viewResult.View,
                viewDictionary,
                new TempDataDictionary(HttpContext, _tempDataProvider),
                sw,
                new HtmlHelperOptions()
            );

            await viewResult.View.RenderAsync(viewContext);
            return sw.ToString();
        }
    }
}
