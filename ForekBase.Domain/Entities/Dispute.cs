// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Purpose:         Defines the Dispute Class
// Created By:      IF Oliphant (on IFOliphantPC)
// Created Date:    06/12/2024 21:33 PM
// Purpose:         Defines the Dispute Class

#region Usings
using ForekBase.Domain.Entities.Common;
using ForekBase.Domain.Entities.Enums;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations.Schema;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
#endregion

namespace ForekBase.Domain.Entities
{
    [Table("Dispute", Schema = "Legal")]

    /// <summary>
    /// Represents a disciplinary dispute involving a community member.
    /// </summary>
    public class Dispute : IEntity
    {
        /// <summary>
        /// Gets or sets the unique identifier of the community member involved in the dispute.
        /// </summary>
        public Guid CommunityMemberId { get; set; }

        /// <summary>
        /// Gets or sets the description of the offense committed by the community member.
        /// </summary>
        public string OffenseDescription { get; set; }

        /// <summary>
        /// Gets or sets the date the community member was summoned for the dispute.
        /// </summary>
        public DateTime DateSummoned { get; set; }

        /// <summary>
        /// Gets or sets the date the hearing for the dispute is scheduled to take place.
        /// </summary>
        public DateTime HearingDate { get; set; }

        /// <summary>
        /// Gets or sets the verdict given in the dispute.
        /// </summary>
        public eVerdict Verdict { get; set; }

        /// <summary>
        /// Gets or sets the disciplinary action taken as a result of the dispute.
        /// </summary>
        public string DisciplinaryAction { get; set; }

        /// <summary>
        /// Gets or sets any additional notes regarding the dispute.
        /// </summary>
        public string Notes { get; set; }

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
