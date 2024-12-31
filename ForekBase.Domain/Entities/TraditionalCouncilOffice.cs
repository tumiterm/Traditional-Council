// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Created By:      IF Oliphant (on IFOliphantPC)
// Created Date:    06/12/2024 21:33 PM
// Purpose:         Defines the TraditionalCouncilOffice Class

namespace ForekBase.Domain.Entities
{
	/// <summary>
	/// Represents a Traditional Council Office that may be associated with a Chief.
	/// </summary>
	public class TraditionalCouncilOffice
	{
		/// <summary>
		/// Gets or sets the unique identifier for the Traditional Council Office.
		/// </summary>
		public int OfficeId { get; set; }

		/// <summary>
		/// Gets or sets the location or address of the Traditional Council Office.
		/// </summary>
		public string Location { get; set; }

		/// <summary>
		/// Gets or sets the Chief associated with this Traditional Council Office.
		/// </summary>
		public Chief Chief { get; set; }
	}

}
