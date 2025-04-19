// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Created By:      IF Oliphant (on IFOliphantPC)
// Created Date:    19/04/2025 14:02 PM
// Purpose:         Defines the Family Class

#region Usings
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations.Schema;
#endregion

namespace ForekBase.Domain.Entities
{
    [Table("Families", Schema = "MasterData")]

    /// <summary>
    /// Represents a family within a village, including genealogical and administrative details.
    /// </summary>
    public class Family
    {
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

        /// <summary>
        /// Gets or sets the <see cref="Village"/> entity associated with the family.
        /// </summary>
        public Village Village { get; set; }

        /// <summary>
        /// Gets or sets the list of community members associated with this family.
        /// </summary>
        public List<CommunityMember> CommunityMembers { get; set; } = new List<CommunityMember>();

        /// <summary>
        /// Gets or sets the description of the family's ancestral origin, if available.
        /// </summary>
        public string? AncestralRoot {  get; set; }

        /// <summary>
        /// Gets or sets the traditional title of the family, such as a house or chieftaincy name.
        /// </summary>
        public string TraditionalTitle { get; set; } //AmaDlamini", "House of Nkosi"

        /// <summary>
        /// Indicates whether this family is considered the head family in the community.
        /// </summary>
        public bool IsHeadOfFamily { get; set; }

        /// <summary>
        /// Gets or sets the clan name associated with the family.
        /// </summary>
        public string ClanName { get; set; }

        /// <summary>
        /// Gets or sets a description or background information about the family.
        /// </summary>
        public string Description { get; set; } //about Family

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
