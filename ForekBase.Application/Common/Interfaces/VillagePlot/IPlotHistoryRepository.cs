// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Created By:      IF Oliphant (on IFOliphantPC)
// Created Date:    23/Jul/2025 03:15 AM
// Purpose:         Defines the IPlotHistoryRepository Interface

#region Usings
using ForekBase.Domain.Entities;
using ForekBase.Domain.Entities.Finance;
using System.Threading.Tasks;
#endregion

namespace ForekBase.Application.Common.Interfaces.VillagePlot
{
    /// <summary>
    /// Represents a repository for managing <see cref="PlotHistory"/> entities.
    /// Extends the generic <see cref="IRepository{T}"/> interface for additional operations specific to the PlotHistory.
    /// </summary>
    public interface IPlotHistoryRepository : IRepository<PlotHistory>
    {
        /// <summary>
        /// Updates an existing <see cref="PlotHistory"/> entity in the repository.
        /// </summary>
        /// <param name="plotHistory">
        /// The <see cref="PlotHistory"/> entity containing the updated data.
        /// </param>
        Task<PlotHistory> Update(PlotHistory plotHistory);
    }
}
