// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Created By:      IF Oliphant (on IFOliphantPC)
// Created Date:    23/Jul/2025 03:17 AM
// Purpose:         Defines the IPlotOccupantsRepository Interface

using ForekBase.Domain.Entities;
using ForekBase.Domain.Entities.Finance;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ForekBase.Application.Common.Interfaces.VillagePlot
{
    /// <summary>
    /// Represents a repository for managing <see cref="PlotOccupant"/> entities.
    /// Extends the generic <see cref="IRepository{T}"/> interface for additional operations specific to the PlotOccupant.
    /// </summary>
    public interface IPlotOccupantsRepository : IRepository<PlotOccupant>
    {
        /// <summary>
        /// Updates an existing <see cref="PlotOccupant"/> entity in the repository.
        /// </summary>
        /// <param name="plotOccupant">
        /// The <see cref="PlotOccupant"/> entity containing the updated data.
        /// </param>
        Task<PlotOccupant> Update(PlotOccupant plotOccupant);
    }
}
