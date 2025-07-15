// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Created By:      IF Oliphant (on IFOliphantPC)
// Created Date:    21/Jun/2025 04:28 AM
// Purpose:         Defines the CommunityMemberLevyViewModel Class

#region Usings
using ForekBase.Domain.Entities.Finance;
using System;
#endregion

namespace ForekBase.Domain.Entities.ViewModels
{
    /// <summary>
    /// Represents a specific levy assigned to a community member, including payment tracking and due dates.
    /// </summary>
    public record CommunityMemberLevyViewModel
    {

        /// <summary>
        /// The unique identifier for the community member levy record.
        /// </summary>
        public Guid Id { get; set; }

        /// <summary>
        /// The identifier of the community member who is being charged the levy.
        /// </summary>
        public Guid CommunityMemberId { get; set; }

        /// <summary>
        /// The identifier of the levy being assigned.
        /// </summary>
        public Guid LevyId { get; set; }

        /// <summary>
        /// The date the levy is due.
        /// </summary>
        public DateTime DueDate { get; set; }

        /// <summary>
        /// Indicates whether this levy has been fully paid.
        /// </summary>
        public bool IsPaid { get; set; }

        /// <summary>
        /// The date the levy was marked as paid, if applicable.
        /// </summary>
        public DateTime? PaidDate { get; set; }

        /// <summary>
        /// Navigation property to the related community member.
        /// </summary>
        public CommunityMember CommunityMember { get; set; }

        /// <summary>
        /// Navigation property to the related levy definition.
        /// </summary>
        public Levy Levy { get; set; }
    }
}
