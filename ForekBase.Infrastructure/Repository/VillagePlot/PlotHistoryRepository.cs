//     Copyright © Forek ICT.
// </copyright>
// Created By:      IF Oliphant (on IFOliphantPC)
// Created Date:    23/Jun/2025 03:30 AM
// Purpose:         Defines the PlotHistoryRepository.

#region Usings
using ForekBase.Application.Common.Interfaces.VillagePlot;
using ForekBase.Domain.Entities;
using ForekBase.Infrastructure.Data;
using System;
using System.Threading.Tasks;
#endregion

namespace ForekBase.Infrastructure.Repository.VillagePlot
{
    /// <summary>
    /// Represents a repository specifically for performing operations on the plot-history Repository.
    /// </summary>
    public class PlotHistoryRepository : Repository<PlotHistory>, IPlotHistoryRepository
    {
        /// <summary>
        /// The application database context.
        /// </summary>
        private readonly ApplicationDbContext _context;

        /// <summary>
        /// Initializes a new instance of the <see cref="PlotHistoryRepository"/> class
        /// with the specified database context.
        /// </summary>
        /// <param name="context">The application's database context used for data operations.</param>
        public PlotHistoryRepository(ApplicationDbContext context) : base(context)
        {
            _context = context ?? throw new ArgumentException(nameof(context));
        }

        /// <summary>
        /// Updates an existing plot-history model in the repository.
        /// </summary>
        /// <param name="plotHistory">The plot-history model to be updated.</param>
        public async Task<PlotHistory> Update(PlotHistory plotHistory)
        {
            _context.PlotHistory.Update(plotHistory);

            await _context.SaveChangesAsync();

            return plotHistory;
        }
    }
}
