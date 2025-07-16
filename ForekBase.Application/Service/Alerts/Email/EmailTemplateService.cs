using System.IO;

namespace ForekBase.Application.Service.Alerts.Email
{
    public class EmailTemplateService : IEmailTemplateService
    {
        public string GetPopulatedTemplate(string templateHtml, string header, string subject, string message)
        {
            return templateHtml
           .Replace("Forek Online", header)
           .Replace("Your Assessment Schedule is Ready!", subject)
           .Replace("Hi Itumeleng, ...", message);
        }
    }
}
