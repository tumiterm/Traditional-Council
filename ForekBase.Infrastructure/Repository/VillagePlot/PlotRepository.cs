//     Copyright © Forek ICT.
// </copyright>
// Created By:      IF Oliphant (on IFOliphantPC)
// Created Date:    23/Jun/2025 03:25 AM
// Purpose:         Defines the PlotRepository.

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
    /// Represents a repository specifically for performing operations on the plot Repository.
    /// </summary>
    public class PlotRepository : Repository<Plot>, IPlotRepository
    {
        /// <summary>
        /// The application database context.
        /// </summary>
        private readonly ApplicationDbContext _context;

        /// <summary>
        /// Initializes a new instance of the <see cref="PlotRepository"/> class
        /// with the specified database context.
        /// </summary>
        /// <param name="context">The application's database context used for data operations.</param>
        public PlotRepository(ApplicationDbContext context) : base(context)
        {
            _context = context ?? throw new ArgumentException(nameof(context));
        }

        /// <summary>
        /// Updates an existing plot model in the repository.
        /// </summary>
        /// <param name="plot">The plot model to be updated.</param>
        public async Task<Plot> Update(Plot plot)
        {
            _context.Plots.Update(plot);

            await _context.SaveChangesAsync();

            return plot;
        }
    }
}
