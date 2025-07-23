// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Created By:      IF Oliphant (on IFOliphantPC)
// Created Date:    23/Jul/2025 03:10 AM
// Purpose:         Defines the IPlotRepository Interface

#region Usings
using ForekBase.Domain.Entities;
using ForekBase.Domain.Entities.Finance;
using System.Threading.Tasks;
#endregion

namespace ForekBase.Application.Common.Interfaces.VillagePlot
{
    /// <summary>
    /// Represents a repository for managing <see cref="Plot"/> entities.
    /// Extends the generic <see cref="IRepository{T}"/> interface for additional operations specific to the Plot.
    /// </summary>
    public interface IPlotRepository : IRepository<Plot>
    {
        /// <summary>
        /// Updates an existing <see cref="Plot"/> entity in the repository.
        /// </summary>
        /// <param name="plot">
        /// The <see cref="Plot"/> entity containing the updated data.
        /// </param>
        Task<Plot> Update(Plot plot);
    }
}
