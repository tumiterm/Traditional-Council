using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ForekBase.Domain.Entities.ViewModels.Projects
{
    public record AddListCommunityMemberOpportunityViewModel
    {
        public CommunityMemberOpportunityViewModel CommunityMemberOpportunity{get; set;}
        public List<CommunityMemberOpportunityViewModel> ListCommMembersOpportunity { get; set;}
    }
}
