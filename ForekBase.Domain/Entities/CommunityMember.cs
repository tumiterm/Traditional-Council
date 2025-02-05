// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Created By:      IF Oliphant (on IFOliphantPC)
// Created Date:    06/12/2024 21:33 PM
// Purpose:         Defines the CommunityMember Class

using ForekBase.Domain.Entities.Common;
using System;
using System.ComponentModel.DataAnnotations.Schema;

namespace ForekBase.Domain.Entities
{
    /// <summary>
    /// Represents a member of the community living in a village.
    /// </summary>
    /// 
    [Table("CommunityMember", Schema = "MasterData")]
    public class CommunityMember : IEntity
	{
		/// <summary>
		/// Gets or sets the unique identifier for the Community Member.
		/// </summary>
		public Guid Id { get; set; }

        /// <summary>
        /// Gets or sets the Foreign key for Household.
        /// </summary>
        public Guid HouseholdId { get; set; }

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
