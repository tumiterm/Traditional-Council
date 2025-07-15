// <copyright file="CommunityMemberOpportunityViewModel.cs" company="Forek ICT Services">
//     Copyright © Forek ICT Services.
// </copyright>
// Created By:      Itumeleng Oliphant - (on DESKTOP-72504AI)
// Created Date:    11/Jun/2025 13:36 PM
// Purpose:         Defines the CommunityMemberOpportunityViewModel class

#region Usings
using System;
#endregion

namespace ForekBase.Domain.Entities.ViewModels.Projects
{
    /// <summary>
    /// Represents the association between a community member and an opportunity assigned within a specific village.
    /// </summary>
    public record CommunityMemberOpportunityViewModel
    {
        /// <summary>
        /// Gets or sets the unique identifier for this CommunityMemberOpportunity record.
        /// </summary>
        public Guid Id { get; set; }

        /// <summary>
        /// Gets or sets the unique identifier of the associated opportunity.
        /// </summary>
        public Guid OpportunityId { get; set; }

        /// <summary>
        /// Gets or sets the unique identifier of the community member to whom the opportunity is assigned.
        /// </summary>
        public Guid CommunityMemberId { get; set; }

        /// <summary>
        /// Gets or sets the role of the community member.
        /// </summary>
        public string Role {  get; set; }

        /// <summary>
        /// Gets or sets the opportunity associated with this assignment.
        /// </summary>
        public Opportunity Opportunity { get; set; }

        /// <summary>
        /// Gets or sets the community member who is assigned to this opportunity.
        /// </summary>
        public CommunityMember CommunityMember { get; set; }
    }
}
