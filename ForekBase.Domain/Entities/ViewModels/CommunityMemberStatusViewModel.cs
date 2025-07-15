// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Created By:      IF Oliphant (on IFOliphantPC)
// Created Date:    30/12/2025 20:48 PM
// Purpose:         Defines the CommunityMemberStatusViewModel.

namespace ForekBase.Domain.Entities.ViewModels
{
    /// <summary>
    /// ViewModel representing a full profile overview for a Community Member.
    /// </summary>
    public record CommunityMemberStatusViewModel
    {
        public string FullName { get; set; }
        public string CreditStanding { get; set; }
        public int PaidLevies { get; set; }
        public int TotalLevies { get; set; }
        public decimal OutstandingAmount { get; set; }
        public int OpenDisputes { get; set; }
        public string LastDisputeRaisedBy { get; set; }
        public string MemberRole { get; set; }
        public bool HasCompletedInitiation { get; set; }
        public int ProfileCompletionPercentage { get; set; }
    }

}
