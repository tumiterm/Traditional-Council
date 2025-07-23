//     Copyright © Forek ICT.
// </copyright>
// Created By:      IF Oliphant (on IFOliphantPC)
// Created Date:    23/Jun/2025 03:33 AM
// Purpose:         Defines the PlotOccupantsRepository.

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
    /// Represents a repository specifically for performing operations on the plot-occupants Repository.
    /// </summary>
    public class PlotOccupantsRepository : Repository<PlotOccupant>, IPlotOccupantsRepository
    {
        /// <summary>
        /// The application database context.
        /// </summary>
        private readonly ApplicationDbContext _context;

        /// <summary>
        /// Initializes a new instance of the <see cref="PlotOccupantsRepository"/> class
        /// with the specified database context.
        /// </summary>
        /// <param name="context">The application's database context used for data operations.</param>
        public PlotOccupantsRepository(ApplicationDbContext context) : base(context)
        {
            _context = context ?? throw new ArgumentException(nameof(context));
        }

        /// <summary>
        /// Updates an existing plot-occupant model in the repository.
        /// </summary>
        /// <param name="plotOccupant">The plot-occupant model to be updated.</param>
        public async Task<PlotOccupant> Update(PlotOccupant plotOccupant)
        {
            _context.PlotOccupants.Update(plotOccupant);

            await _context.SaveChangesAsync();

            return plotOccupant;
        }
    }
}
