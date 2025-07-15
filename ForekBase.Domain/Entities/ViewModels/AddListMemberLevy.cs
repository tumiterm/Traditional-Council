// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Created By:      IF Oliphant (on IFOliphantPC)
// Created Date:    23/Jun/2025 23:18 AM
// Purpose:         Defines the AddListMemberLevy Class

using System.Collections.Generic;

namespace ForekBase.Domain.Entities.ViewModels
{
    /// <summary>
    /// Represents a model for adding a levy associated with a community member,
    /// along with a list of existing levies for reference or selection.
    /// </summary>
    public record AddListMemberLevy
    {
        /// <summary>
        /// Gets or sets the levy details for the individual community member being added or edited.
        /// </summary>
        public CommunityMemberLevyViewModel CommunityMemberLevy { get; set; } = new();

        /// <summary>
        /// Gets or sets the list of existing levies for all community members.
        /// Typically used to display or select from existing data.
        /// </summary>
        public List<CommunityMemberLevyViewModel> CommunityMembersLevies { get; set; } = new();
    }

}
