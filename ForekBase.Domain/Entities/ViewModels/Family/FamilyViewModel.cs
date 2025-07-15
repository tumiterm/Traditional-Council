// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Created By:      IF Oliphant (on IFOliphantPC)
// Created Date:    18/04/2025 09:42 AM
// Purpose:         Defines the FamilyViewModel

#region Usings
using System;
using System.Collections.Generic;
#endregion

namespace ForekBase.Domain.Entities.ViewModels.Family
{
    /// <summary>
    /// Represents a family DTO of a village, including genealogical and administrative details.
    /// </summary>
    public record FamilyViewModel
    {
        /// <summary>
        /// Gets or sets the unique identifier for the family.
        /// </summary>
        public Guid Id { get; set; }

        /// <summary>
        /// Gets or sets the surname of the family.
        /// </summary>
        public string Surname { get; set; }

        /// <summary>
        /// Gets or sets a unique identifier for the family, used for referencing and lookups.
        /// </summary>
        public string FamilyIdentifier { get; set; }

        /// <summary>
        /// Gets or sets the unique identifier of the village to which the family belongs.
        /// </summary>
        public Guid VillageId { get; set; }

        public Entities.Village Village { get; set; }


        /// <summary>
        /// Gets or sets the description of the family's ancestral origin, if available.
        /// </summary>
        public string AncestralRoot { get; set; }

        /// <summary>
        /// Gets or sets the traditional title of the family, such as a house or chieftaincy name.
        /// </summary>
        public string TraditionalTitle { get; set; } //AmaDlamini", "House of Nkosi"

        /// <summary>
        /// Indicates whether this family is considered the head family in the community.
        /// </summary>
        public bool IsHeadOfFamily { get; set; }

        /// <summary>
        /// Gets or sets a description or background information about the family.
        /// </summary>
        public string Description { get; set; } //about Family

        /// <summary>
        /// Gets or sets the clan name associated with the family.
        /// </summary>
        public string ClanName { get; set; }

        /// <summary>
        /// Gets or sets the list of community members associated with this family.
        /// </summary>
        public List<CommunityMember> CommunityMembers { get; set; } = new List<CommunityMember>();

    }
}
