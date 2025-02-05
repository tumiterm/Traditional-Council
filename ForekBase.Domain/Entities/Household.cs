using ForekBase.Domain.Entities.Common;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations.Schema;

namespace ForekBase.Domain.Entities
{
    /// <summary>
    /// Represents a household within a village, containing family members.
    /// </summary>
    
    [Table("Household", Schema = "MasterData")]
    public class Household : IEntity
	{
		/// <summary>
		/// Gets or sets the unique identifier for the Household.
		/// </summary>
		public Guid Id { get; set; }

        /// <summary>
        /// Gets or sets the Foreign key for HeadOfHousehold.
        /// </summary>
        public Guid HeadOfHouseholdId { get; set; } // Foreign key for HeadOfHousehold


        /// <summary>
        /// Gets or sets the head of the Household.
        /// </summary>
        public CommunityMember HeadOfHousehold { get; set; }

		/// <summary>
		/// Gets or sets the list of family members in the Household.
		/// </summary>
		public List<CommunityMember> FamilyMembers { get; set; } = new List<CommunityMember>();

		/// <summary>
		/// Gets or sets the village where the Household is located.
		/// </summary>
		public Village Village { get; set; }

        #region IEntity
        public string CreatedBy { get; set; }
        public DateTime CreatedOn { get; set; }
        public string ModifiedBy { get; set; }
        public DateTime ModifiedOn { get; set; }
        public bool IsActive { get; set; }
        public string Version { get; set; }

        #endregion
    }

}
