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
    /// <summary>
    /// Represents a view model containing detailed information about a community member.
    /// </summary>
    public record CommunityMemberDetailsViewModel
    {
        /// <summary>
        /// Gets or sets the community member view model containing core member information.
        /// </summary>
        public CommunityMemberViewModel CommunityMember { get; set; }

        /// <summary>
        /// Gets or sets the unique identifier for the community member.
        /// </summary>
        public Guid CommunityMemberId { get; set; }

        /// <summary>
        /// Gets or sets the full name of the community member.
        /// </summary>
        public string FullName { get; set; }

        /// <summary>
        /// Gets or sets the last name of the community member.
        /// </summary>
        public string LastName { get; set; }

        /// <summary>
        /// Gets or sets the list of opportunities assigned to the community member.
        /// </summary>
        public List<CommunityMemberOpportunityViewModel> AssignedOpportunities { get; set; } = new();

        /// <summary>
        /// Gets or sets the URL of the community member's profile image, if available.
        /// </summary>
        /// <remarks>
        /// This property is nullable, indicating that a profile image may not be provided.
        /// </remarks>
        public string? ProfileImageUrl { get; set; }

        /// <summary>
        /// Gets or sets the number of beneficiaries per member.
        /// </summary>
        public int BeneficiaryCount { get; set; }

        /// <summary>
        /// Gets or sets the beneficiaries.
        /// </summary>
        public ICollection<BeneficiaryViewModel> Beneficiaries { get; set; }
    }
}
