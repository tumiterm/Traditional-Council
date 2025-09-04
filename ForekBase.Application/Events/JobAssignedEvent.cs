using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ForekBase.Application.Events
{
    public class JobAssignedEvent
    {
        public Guid MemberId { get; }
        public string JobTitle { get; }

        public JobAssignedEvent(Guid memberId, string jobTitle)
        {
            MemberId = memberId;
            JobTitle = jobTitle;
        }
    }
}
