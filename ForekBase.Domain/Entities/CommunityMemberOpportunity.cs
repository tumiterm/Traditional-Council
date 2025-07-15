// <copyright file="CommunityMemberOpportunity.cs" company="Forek ICT Services">
//     Copyright © Forek ICT Services.
// </copyright>
// Created By:      Itumeleng Oliphant - (on DESKTOP-72504AI)
// Created Date:    11/Jun/2025 12:51 PM
// Purpose:         Defines the CommunityMemberOpportunity class

#region Usings
using ForekBase.Domain.Entities.Common;
using System;
#endregion

namespace ForekBase.Domain.Entities
{
    /// <summary>
    /// Represents the association between a community member and an opportunity assigned within a specific village.
    /// </summary>
    public class CommunityMemberOpportunity : IEntity
    {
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
        public string Role { get; set; }

        /// <summary>
        /// Gets or sets the opportunity associated with this assignment.
        /// </summary>
        public Opportunity Opportunity { get; set; }

        /// <summary>
        /// Gets or sets the community member who is assigned to this opportunity.
        /// </summary>
        public CommunityMember CommunityMember { get; set; }

        #region IEntity

        /// <summary>
        /// Gets or sets the unique identifier for the Village.
        /// </summary>
        public Guid Id { get; set; } = Guid.NewGuid();

        /// <summary>
        /// Gets or sets the name of the Village.
        /// </summary>
        public string Name { get; set; }

        /// <summary>
        /// The username or identifier of the user who created the village record.
        /// </summary>
        public string CreatedBy { get; set; } = "System";

        /// <summary>
        /// The date and time when the village record was created.
        /// </summary>
        public DateTime CreatedOn { get; set; } = DateTime.UtcNow;

        /// <summary>
        /// The username or identifier of the user who last modified the village record.
        /// </summary>
        public string ModifiedBy { get; set; } = "System";

        /// <summary>
        /// The date and time when the village record was last modified.
        /// </summary>

        public DateTime ModifiedOn { get; set; } = DateTime.UtcNow;

        /// <summary>
        /// Indicates whether the village record is currently active.
        /// </summary>
        public bool IsActive { get; set; } = true;

        /// <summary>
        /// The version identifier for tracking changes or updates to the village record.
        /// </summary>
        public string Version { get; set; } = "1.0.0";
        #endregion

    }
}
