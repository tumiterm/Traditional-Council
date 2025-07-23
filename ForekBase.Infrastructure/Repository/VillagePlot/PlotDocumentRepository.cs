//     Copyright © Forek ICT.
// </copyright>
// Created By:      IF Oliphant (on IFOliphantPC)
// Created Date:    23/Jun/2025 03:37 AM
// Purpose:         Defines the PlotDocumentRepository.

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
    /// Represents a repository specifically for performing operations on the plot-document Repository.
    /// </summary>
    public class PlotDocumentRepository : Repository<PlotDocument>, IPlotDocumentRepository
    {
        /// <summary>
        /// The application database context.
        /// </summary>
        private readonly ApplicationDbContext _context;

        /// <summary>
        /// Initializes a new instance of the <see cref="PlotDocumentRepository"/> class
        /// with the specified database context.
        /// </summary>
        /// <param name="context">The application's database context used for data operations.</param>
        public PlotDocumentRepository(ApplicationDbContext context) : base(context)
        {
            _context = context ?? throw new ArgumentException(nameof(context));
        }

        /// <summary>
        /// Updates an existing plot-document model in the repository.
        /// </summary>
        /// <param name="plotDocument">The plot-document model to be updated.</param>
        public async Task<PlotDocument> Update(PlotDocument plotDocument)
        {
            _context.PlotDocuments.Update(plotDocument);

            await _context.SaveChangesAsync();

            return plotDocument;
        }
    }
}
