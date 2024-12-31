// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Created By:      IF Oliphant (on IFOliphantPC)
// Created Date:    06/12/2024 21:33 PM
// Purpose:         Defines the CommunityMember Class

using System;

namespace ForekBase.Domain.Entities
{
	/// <summary>
	/// Represents a member of the community living in a village.
	/// </summary>
	public class CommunityMember
	{
		/// <summary>
		/// Gets or sets the unique identifier for the Community Member.
		/// </summary>
		public int CommunityMemberId { get; set; }

		/// <summary>
		/// Gets or sets the full name of the Community Member.
		/// </summary>
		public string FullName { get; set; }

		/// <summary>
		/// Gets or sets the date of birth of the Community Member.
		/// </summary>
		public DateTime DateOfBirth { get; set; }

		/// <summary>
		/// Gets or sets the relationship of the Community Member to other family members.
		/// </summary>
		public string RelationshipToHeadOfHousehold { get; set; }

		/// <summary>
		/// Gets or sets the Village in which the Community Member resides.
		/// </summary>
		public Village Village { get; set; }

		/// <summary>
		/// Gets or sets the Household the Community Member belongs to.
		/// </summary>
		public Household Household { get; set; }
	}

}
