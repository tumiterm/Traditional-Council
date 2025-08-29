// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Created By:      IF Oliphant (on IFOliphantPC)
// Created Date:    12/Jun/2025 02:13 PM
// Purpose:         Defines the CommunityMemberDetailsViewModel Class

#region Usings
using ForekBase.Domain.Entities.ViewModels.Projects;
using System;
using System.Collections.Generic;
#endregion

namespace ForekBase.Domain.Entities.ViewModels.Community
{
    public record CommunityMemberDetailsViewModel
    {
        public CommunityMemberViewModel CommunityMember { get; set; }
        public Guid CommunityMemberId { get; set; }
        public string FullName { get; set; }
        public List<CommunityMemberOpportunityViewModel> AssignedOpportunities { get; set; } = new();
        public string? ProfileImageUrl { get; set; }    
    }
}
