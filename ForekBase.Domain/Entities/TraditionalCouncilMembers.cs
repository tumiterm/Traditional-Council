// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Created By:      IF Oliphant (on IFOliphantPC)
// Created Date:    20/04/2025 12:25 PM
// Purpose:         Defines the TraditionalCouncilMembers Class

#region Usings
using ForekBase.Domain.Entities.Common;
using ForekBase.Domain.Entities.Enums;
using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
#endregion

namespace ForekBase.Domain.Entities
{
    [Table("CouncilMembers", Schema = "MasterData")]

    public class TraditionalCouncilMembers : IEntity
    {
        /// <summary>
        /// Gets or sets the unique identifier for the Village.
        /// </summary>
        [Key]
        public Guid Id { get; set; }
        public Guid TraditionalCouncilId { get; set; }
        public Guid? CommunityMemberId {  get; set; }
        public TraditionalCouncil TraditionalCouncil { get; set; } 
        public CommunityMember CommunityMember { get; set; }

        /// <summary>
        /// Gets or sets the date when the Traditional Council Member was appointed.
        /// </summary>
        public DateTime AppointmentDate { get; set; }

        /// <summary>
        /// Gets or sets the start date when the Traditional Council Member was appointed.
        /// </summary>
        public DateTime? TermStart {  get; set; }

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

        #region IEntity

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
