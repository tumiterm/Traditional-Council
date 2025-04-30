

#region Usings
using ForekBase.Domain.Entities.Enums;
using System;
#endregion

namespace ForekBase.Domain.Entities.ViewModels
{
    public record DisputeViewModel
    {
        public Guid Id { get; set; }
        public string Name { get; set; }
        public Guid CommunityMemberId { get; set; }
        public string OffenseDescription { get; set; }
        public DateTime DateSummoned { get; set; }
        public DateTime HearingDate { get; set; }
        public eVerdict Verdict { get; set; }
        public string DisciplinaryAction { get; set; }
        public string Notes { get; set; }
        public eStatus Status { get; set; }
    }
}
