// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Created By:      IF Oliphant (on IFOliphantPC)
// Created Date:    06/12/2024 21:33 PM
// Purpose:         Defines the Village Class


using System.Collections.Generic;

namespace ForekBase.Domain.Entities
{
	/// <summary>
	/// Represents a village managed under a Chief's oversight.
	/// </summary>
	public class Village
	{
		/// <summary>
		/// Gets or sets the unique identifier for the Village.
		/// </summary>
		public int VillageId { get; set; }

		/// <summary>
		/// Gets or sets the name of the Village.
		/// </summary>
		public string Name { get; set; }

		/// <summary>
		/// Gets or sets the amount of land (in hectares) for the Village.
		/// </summary>
		public double LandHectares { get; set; }

		/// <summary>
		/// Gets or sets the population of the Village.
		/// </summary>
		public int Population { get; set; }

		/// <summary>
		/// Gets or sets the Headsman appointed to the Village.
		/// </summary>
		public Headsman Headsman { get; set; }

		/// <summary>
		/// Gets or sets the list of community members within the Village.
		/// </summary>
		public List<CommunityMember> CommunityMembers { get; set; } = new List<CommunityMember>();
	}

}
