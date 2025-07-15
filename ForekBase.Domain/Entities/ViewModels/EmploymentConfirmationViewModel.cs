using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ForekBase.Domain.Entities.ViewModels
{
    public class EmploymentConfirmationViewModel
    {
        public Guid CommunityMemberId { get; set; }
        public string FullName { get; set; }
        public string IdNumber { get; set; }
        public string StreetLine1 { get; set; }
        public string StreetLine2 { get; set; }
        public int PostalCode { get; set; }
        public string Province { get; set; }
        public string Village { get; set; }
        public string ProjectName { get; set; }
        public string Position { get; set; }
        public DateTime StartDate { get; set; }
        public DateTime EndDate { get; set; }
        public string SignedBy { get; set; }
        public string PositionTitle { get; set; }
        public string TraditionalCouncil { get; set; }
        public string Headsmen { get; set; }
        public string ProjectManagerName { get;set ; }
        public string OpportunityName { get; set; }
        public string ProjectManagerContact { get; set; }
        public string ImplementingAgency { get; set; }
             

    }
}
