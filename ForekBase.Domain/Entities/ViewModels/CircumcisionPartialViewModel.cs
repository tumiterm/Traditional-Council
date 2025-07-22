using ForekBase.Domain.Entities.Enums;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ForekBase.Domain.Entities.ViewModels
{
    public record CircumcisionPartialViewModel
    {
        public eInitiationOutcomes Status { get; set; }   
        public string FatalityDetail { get; set; }
    }
}
