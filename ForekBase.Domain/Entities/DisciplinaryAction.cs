// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Created By:      IF Oliphant (on IFOliphantPC)
// Created Date:    06/12/2024 21:33 PM
// Purpose:         Defines the DisciplinaryAction Class

#region Usings
using System.ComponentModel.DataAnnotations.Schema;
using ForekBase.Domain.Entities.Common;
using System;
#endregion

namespace ForekBase.Domain.Entities
{
    [Table("DisciplinaryAction", Schema = "Legal")]

    /// <summary>
    /// Represents a disciplinary action taken against a community member following a hearing.
    /// </summary>
    public class DisciplinaryAction : IEntity
    {
        /// <summary>
        /// Gets or sets the description of the action taken as a result of the disciplinary hearing.
        /// </summary>
        public string ActionTaken { get; set; }

        /// <summary>
        /// Gets or sets the date the disciplinary action was officially imposed.
        /// </summary>
        public DateTime DateImposed { get; set; }

        /// <summary>
        /// Gets or sets the unique identifier of the hearing associated with this disciplinary action.
        /// </summary>
        public Guid HearingId { get; set; }

        /// <summary>
        /// Gets or sets the hearing associated with this disciplinary action.
        /// </summary>
        public Hearing Hearing { get; set; }

        /// <summary>
        /// Gets or sets the unique identifier of the community member subjected to the disciplinary action.
        /// </summary>
        public Guid CommunityMemberId { get; set; }

        /// <summary>
        /// Gets or sets the community member associated with this disciplinary action.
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
