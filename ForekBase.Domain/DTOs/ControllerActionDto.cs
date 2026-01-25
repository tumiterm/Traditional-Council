using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ForekBase.Domain.DTOs
{
    public class ControllerActionDto
    {
        public Guid Id { get; set; }
        public string Controller { get; set; }
        public string Action { get; set; }
        public string HttpMethod { get; set; }
        public string Composite => $"{HttpMethod} {Controller}.{Action}";
    }
}
