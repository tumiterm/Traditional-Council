// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Created By:      IF Oliphant (on IFOliphantPC)
// Created Date:    06/12/2024 21:33 PM
// Purpose:         Defines the Headsman Class


using System;

namespace ForekBase.Domain.Entities
{
	/// <summary>
	/// Represents the Headsman appointed to manage a village.
	/// </summary>
	public class Headsman
	{
		/// <summary>
		/// Gets or sets the unique identifier for the Headsman.
		/// </summary>
		public Guid HeadsmanId { get; set; }

		/// <summary>
		/// Gets or sets the name of the Headsman.
		/// </summary>
		public string Name { get; set; }

		/// <summary>
		/// Gets or sets the village the Headsman manages.
		/// </summary>
		public Village Village { get; set; }
	}

}
