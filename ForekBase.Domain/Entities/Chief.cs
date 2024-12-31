// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Created By:      IF Oliphant (on IFOliphantPC)
// Created Date:    06/12/2024 21:33 PM
// Purpose:         Defines the Chief Class

#region Using Directive
using System.Collections.Generic;
using System.Linq;
#endregion

namespace ForekBase.Domain.Entities
{
	/// <summary>
	/// Represents a Chief who oversees multiple villages.
	/// </summary>
	public class Chief
	{
		/// <summary>
		/// Gets or sets the unique identifier for the Chief.
		/// </summary>
		public int ChiefId { get; set; }

		/// <summary>
		/// Gets or sets the name of the Chief.
		/// </summary>
		public string Name { get; set; }

		/// <summary>
		/// Gets or sets the collection of villages the Chief oversees.
		/// </summary>
		public List<Village> Villages { get; set; } = new List<Village>();

		/// <summary>
		/// Gets the total hectares of land managed by the Chief across all villages.
		/// </summary>
		public double TotalLandHectares => Villages.Sum(v => v.LandHectares);

		/// <summary>
		/// Gets the total population across all villages the Chief oversees.
		/// </summary>
		public int TotalPopulation => Villages.Sum(v => v.Population);
	}

}
