using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Created By:      IF Oliphant (on IFOliphantPC)
// Created Date:    18/04/2025 09:42 AM
// Purpose:         Defines the FamilyViewModel

namespace ForekBase.Domain.Entities.ViewModels.Family
{
    public record FamilyViewModel
    {
        public Guid Id { get; set; }
        public string Surname { get; set; }
        public string FamilyIdentifier { get; set; }
        public Guid VillageId { get; set; }
        public string AncestralRoot { get; set; }
        public string TraditionalTitle { get; set; } //AmaDlamini", "House of Nkosi"
        public bool IsHeadOfFamily { get; set; }
        public string Description { get; set; } //about Family

        public string ClanName { get; set; }
        public List<CommunityMember> CommunityMembers { get; set; } = new List<CommunityMember>();

    }
}
