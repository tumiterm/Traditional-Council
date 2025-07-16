namespace ForekBase.Application.Service.Alerts.Email
{
    public interface IEmailTemplateService
    {
        string GetPopulatedTemplate(string templateHtml, string header, string subject, string message);
    }
}
