using System.Collections.Generic;

namespace ForekBase.Domain.Entities
{
	/// <summary>
	/// Represents a household within a village, containing family members.
	/// </summary>
	public class Household
	{
		/// <summary>
		/// Gets or sets the unique identifier for the Household.
		/// </summary>
		public int HouseholdId { get; set; }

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
	}

}
