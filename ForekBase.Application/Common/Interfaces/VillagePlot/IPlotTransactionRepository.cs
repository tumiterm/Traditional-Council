// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Created By:      IF Oliphant (on IFOliphantPC)
// Created Date:    24/Jul/2025 00:49 AM
// Purpose:         Defines the IPlotTransactionRepository Interface

#region Usings
using ForekBase.Domain.Entities;
using System.Threading.Tasks;
#endregion

namespace ForekBase.Application.Common.Interfaces.VillagePlot
{
    /// <summary>
    /// Represents a repository for managing <see cref="PlotTransaction"/> entities.
    /// Extends the generic <see cref="IRepository{T}"/> interface for additional operations specific to the PlotTransaction.
    /// </summary>
    public interface IPlotTransactionRepository : IRepository<PlotTransaction>
    {
        /// <summary>
        /// Updates an existing <see cref="PlotTransaction"/> entity in the repository.
        /// </summary>
        /// <param name="plotTransaction">
        /// The <see cref="PlotTransaction"/> entity containing the updated data.
        /// </param>
        Task<PlotTransaction> Update(PlotTransaction plotTransaction);
    }
}
