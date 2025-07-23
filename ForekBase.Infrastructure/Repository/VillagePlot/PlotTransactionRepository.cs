//     Copyright © Forek ICT.
// </copyright>
// Created By:      IF Oliphant (on IFOliphantPC)
// Created Date:    24/Jun/2025 00:55 AM
// Purpose:         Defines the PlotTransactionRepository.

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
    /// Represents a repository specifically for performing operations on the plot transaction Repository.
    /// </summary>
    public class PlotTransactionRepository : Repository<PlotTransaction>, IPlotTransactionRepository
    {
        /// <summary>
        /// The application database context.
        /// </summary>
        private readonly ApplicationDbContext _context;

        /// <summary>
        /// Initializes a new instance of the <see cref="PlotTransactionRepository"/> class
        /// with the specified database context.
        /// </summary>
        /// <param name="context">The application's database context used for data operations.</param>
        public PlotTransactionRepository(ApplicationDbContext context) : base(context)
        {
            _context = context ?? throw new ArgumentException(nameof(context));
        }

        /// <summary>
        /// Updates an existing plot-transaction model in the repository.
        /// </summary>
        /// <param name="plotTransaction">The plot-transaction model to be updated.</param>
        public async Task<PlotTransaction> Update(PlotTransaction plotTransaction)
        {
            _context.PlotTransactions.Update(plotTransaction);

            await _context.SaveChangesAsync();

            return plotTransaction;
        }
    }
}
