// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Purpose:         Defines the PlotBoundaryPointRepository.

#region Usings
using ForekBase.Application.Common.Interfaces.VillagePlot;
using ForekBase.Domain.Entities;
using ForekBase.Infrastructure.Data;
using System;
#endregion

namespace ForekBase.Infrastructure.Repository.VillagePlot
{
    /// <summary>
    /// Repository for plot boundary beacons.
    /// </summary>
    public class PlotBoundaryPointRepository : Repository<PlotBoundaryPoint>, IPlotBoundaryPointRepository
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="PlotBoundaryPointRepository"/> class.
        /// </summary>
        /// <param name="context">The application's database context.</param>
        /// <remarks>
        /// Passes <c>useSoftDelete: false</c>, so <c>DeleteEntityAsync</c> actually removes the
        /// row. Every other repository takes the default, which marks the entity Modified and
        /// changes nothing — the defect behind the no-op deletes in five earlier slices. A
        /// boundary is replaced wholesale on re-survey, so its beacons have to go.
        /// </remarks>
        public PlotBoundaryPointRepository(ApplicationDbContext context)
            : base(context ?? throw new ArgumentNullException(nameof(context)), useSoftDelete: false)
        {
        }
    }
}
