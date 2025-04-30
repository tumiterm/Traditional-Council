using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ForekBase.Domain.Entities.ViewModels.Legal
{
    public record HearingViewModel
    {
        public DateTime HearingDate { get; set; }
        public string Outcome { get; set; }
        public Guid DisputeId { get; set; }
    }
}
