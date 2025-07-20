// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Created By:      IF Oliphant (on IFOliphantPC)
// Created Date:    25/May/2025 17:05 PM
// Purpose:         Defines the TraditionalCouncilMember ViewModel

#region Usings
using ForekBase.Domain.Entities.Enums;
using System;
#endregion

namespace ForekBase.Domain.Entities.ViewModels
{
    public record TraditionalCouncilMemberViewModel
    {
        public string Name { get; set; }
        public Guid TraditionalCouncilId { get; set; }
        public Guid? CommunityMemberId { get; set; }

        /// <summary>
        /// Gets or sets the date when the Traditional Council Member was appointed.
        /// </summary>
        public DateTime AppointmentDate { get; set; }

        /// <summary>
        /// Gets or sets the start date when the Traditional Council Member was appointed.
        /// </summary>
        public DateTime? TermStart { get; set; }

        /// <summary>
        /// Gets or sets end the date when the Traditional Council Member's tenure.
        /// </summary>
        public DateTime? TermEnd { get; set; }

        /// <summary>
        /// Gets or sets additional notes or remarks about the Traditional Council Member.
        /// </summary>
        public string Notes { get; set; }

        /// <summary>
        /// Gets or sets the position of the Traditional Council Member.
        /// </summary>
        public eTraditionalCouncilMemberPosition Position { get; set; }
        public ContactDetails ContactDetails { get; set; }
        public Address Address { get; set; }
        public CommunityMember CommunityMember { get; set; }


    }
}
