// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Purpose:         Defines the IPlotBoundaryPointRepository Interface

#region Usings
using ForekBase.Domain.Entities;
#endregion

namespace ForekBase.Application.Common.Interfaces.VillagePlot
{
    /// <summary>
    /// Represents a repository for managing <see cref="PlotBoundaryPoint"/> entities.
    /// </summary>
    /// <remarks>
    /// Configured for hard delete, unlike its siblings. A boundary is replaced wholesale when a
    /// plot is re-surveyed, and a deactivated beacon left in the table would still have to be
    /// filtered out of every read and would still occupy its position in the unique sequence
    /// index. The plot's history records that the boundary changed; the superseded beacons
    /// themselves are not a record worth keeping.
    /// </remarks>
    public interface IPlotBoundaryPointRepository : IRepository<PlotBoundaryPoint>
    {
    }
}
