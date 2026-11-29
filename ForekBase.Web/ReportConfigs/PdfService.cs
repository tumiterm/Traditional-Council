// <copyright file="PdfService.cs" company="Forek ICT Services">
//     Copyright © Forek ICT Services.
// </copyright>
// Created By:      Itumeleng Oliphant - (on DESKTOP-72504AI)
// Created Date:    12/Jun/2025 9:45 PM
// Purpose:         Defines the PdfService service

#region Usings
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Razor;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
#endregion

namespace ForekBase.Web.ReportConfigs
{
    public class PdfService : IPdfService
    {
        #region Fields
        private readonly IRazorViewEngine _viewEngine;
        private readonly ITempDataProvider _tempDataProvider;
        private readonly IServiceProvider _serviceProvider;
        private readonly IHttpContextAccessor _httpContextAccessor;
        #endregion

        public PdfService(IRazorViewEngine viewEngine,ITempDataProvider tempDataProvider,IServiceProvider serviceProvider,IHttpContextAccessor httpContextAccessor)
        {
            _viewEngine = viewEngine;
            _tempDataProvider = tempDataProvider;
            _serviceProvider = serviceProvider;
            _httpContextAccessor = httpContextAccessor;
        }
        public async Task<byte[]> RenderViewToPdfAsync<TModel>(string viewName, TModel model)
        {
            var httpContext = _httpContextAccessor.HttpContext ?? throw new InvalidOperationException("No HTTP context");

            var actionContext = new ActionContext(httpContext,httpContext.GetRouteData(),new Microsoft.AspNetCore.Mvc.Abstractions.ActionDescriptor());

            using var sw = new StringWriter();

            var viewResult = _viewEngine.FindView(actionContext, viewName, isMainPage: false);
            if (!viewResult.Success)
                throw new InvalidOperationException($"Could not find view '{viewName}'");

            var viewDictionary = new ViewDataDictionary<TModel>(new EmptyModelMetadataProvider(),new ModelStateDictionary())
            { 
                Model = model
            };

            var viewContext = new ViewContext(actionContext,viewResult.View,viewDictionary,new TempDataDictionary(httpContext, _tempDataProvider),sw,new HtmlHelperOptions());

            await viewResult.View.RenderAsync(viewContext);
            var htmlContent = sw.ToString();

            var renderer = new ChromePdfRenderer();

            string footerHtml = @"
                <div style='background-color: #f0f0f0; text-align: center; padding: 10px; border-top: 1px solid #006400; font-family: Arial, sans-serif; font-size: 10pt;'>
                    <p>Tribal System &copy; 2025 - Page {page} of {total-pages}</p>
                </div>";
            // Set header and footer using HTML (since ChromePdfRenderer uses full HTML control)
            // The options have to be set before the render, not after. This line used to be a
            // first RenderHtmlAsPdf whose result was assigned and then thrown away, so every
            // PDF was rendered twice - two headless Chrome passes, and two charges against the
            // IronPDF licence - and the discarded one was the only one without the footer.

            renderer.RenderingOptions.HtmlFooter = new HtmlHeaderFooter()
            {
                MaxHeight = 15, //millimeters
                HtmlFragment = footerHtml,
                DrawDividerLine = true
            };

            renderer.RenderingOptions.MarginBottom = 25;

            renderer.RenderingOptions.MarginTop = 25;

            //prev: 'RenderHtmlAsPdf'

            return renderer.RenderHtmlAsPdf(htmlContent).BinaryData;
        }
    }
}
