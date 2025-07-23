// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Created By:      IF Oliphant (on IFOliphantPC)
// Created Date:    23/Jul/2025 03:13 AM
// Purpose:         Defines the IPlotDocumentRepository Interface

#region Usings
using ForekBase.Domain.Entities;
using ForekBase.Domain.Entities.Finance;
using System.Threading.Tasks;
#endregion

namespace ForekBase.Application.Common.Interfaces.VillagePlot
{
    /// <summary>
    /// Represents a repository for managing <see cref="PlotDocument"/> entities.
    /// Extends the generic <see cref="IRepository{T}"/> interface for additional operations specific to the PlotDocument.
    /// </summary>
    public interface IPlotDocumentRepository : IRepository<PlotDocument>
    {
        /// <summary>
        /// Updates an existing <see cref="PlotDocument"/> entity in the repository.
        /// </summary>
        /// <param name="plotDocument">
        /// The <see cref="PlotDocument"/> entity containing the updated data.
        /// </param>
        Task<PlotDocument> Update(PlotDocument plotDocument);
    }
}
