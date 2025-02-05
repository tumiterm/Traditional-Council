// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Created By:      IF Oliphant (on IFOliphantPC)
// Created Date:    06/12/2024 21:33 PM
// Purpose:         Defines the TraditionalCouncilOffice Class

using ForekBase.Domain.Entities.Common;
using System;
using System.ComponentModel.DataAnnotations.Schema;

namespace ForekBase.Domain.Entities
{
    /// <summary>
    /// Represents a Traditional Council Office that may be associated with a Chief.
    /// </summary>
   
    [Table("TraditionalCouncilOffice", Schema = "MasterData")]
    public class TraditionalCouncilOffice : IEntity
	{
		/// <summary>
		/// Gets or sets the unique identifier for the Traditional Council Office.
		/// </summary>
		public Guid Id { get; set; }

		/// <summary>
		/// Gets or sets the location or address of the Traditional Council Office.
		/// </summary>
		public string Location { get; set; }

		/// <summary>
		/// Gets or sets the Chief associated with this Traditional Council Office.
		/// </summary>
		public Chief Chief { get; set; }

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
