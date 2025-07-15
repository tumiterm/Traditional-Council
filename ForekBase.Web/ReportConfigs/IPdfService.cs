// <copyright file="IPdfService.cs" company="Forek ICT Services">
//     Copyright © Forek ICT Services.
// </copyright>
// Created By:      Itumeleng Oliphant - (on DESKTOP-72504AI)
// Created Date:    12/Jun/2025 19:43 PM
// Purpose:         Defines the IPdfService service

namespace ForekBase.Web.ReportConfigs
{
    public interface IPdfService
    {
        Task<byte[]> RenderViewToPdfAsync<TModel>(string viewName, TModel model);
    }
}
