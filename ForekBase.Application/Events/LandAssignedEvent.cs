using ForekBase.Domain.Entities;
using System;


namespace ForekBase.Application.Events
{
    public class LandAssignedEvent : DomainEvent
    {
        public Guid MemberId { get; }
        public string PlotNumber { get; }

        public LandAssignedEvent(Guid memberId, string plotNumber)
        {
            MemberId = memberId;
            PlotNumber = plotNumber;
        }
    }
}
