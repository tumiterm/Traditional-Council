using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ForekBase.Domain.Entities.ViewModels.Authentication
{
    public record ProductKeyDto
    {
        public string Key { get; set; }
        public DateTime? ExpirationDate { get; set; }
        public bool IsValid { get; set; }
    }
}
