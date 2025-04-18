using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations.Schema;

namespace ForekBase.Domain.Entities
{
    [Table("Families", Schema = "MasterData")]

    public class Family
    {
        public string Surname { get; set; }
        public string FamilyIdentifier { get; set; }
        public Guid VillageId { get; set; }
        public Village Village { get; set; }
        public List<CommunityMember> CommunityMembers { get; set; } = new List<CommunityMember>();

        public string? AncestralRoot {  get; set; } 
        public string TraditionalTitle { get; set; } //AmaDlamini", "House of Nkosi"
        public bool IsHeadOfFamily { get; set; }

        public string ClanName { get; set; }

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
