//     Copyright © Forek ICT.
// </copyright>
// Created By:      IF Oliphant (on IFOliphantPC)
// Created Date:    15/Jun/2025 17:48 PM
// Purpose:         Defines the DeathReportRepository.

#region Usings
using ForekBase.Application.Common.Interfaces.Burial;
using ForekBase.Domain.Entities;
using ForekBase.Infrastructure.Data;
using System.Threading.Tasks;
#endregion

namespace ForekBase.Infrastructure.Repository.Burial
{
    /// <summary>
    /// Represents a repository specifically for performing operations on the Death-Report Repository.
    /// </summary>
    public class DeathReportRepository : Repository<DeathReport>, IDeathReportRepository
    {
        /// <summary>
        /// The application database context.
        /// </summary>
        private readonly ApplicationDbContext _context;

        public DeathReportRepository(ApplicationDbContext context) : base(context)
        {
            _context = context;
        }

        /// <summary>
        /// Updates an existing deathReport model in the repository.
        /// </summary>
        /// <param name="deathReport">The deathReport model to be updated.</param>
        public async Task<DeathReport> Update(DeathReport deathReport)
        {
            _context.DeathReports.Update(deathReport);

            await _context.SaveChangesAsync();

            return deathReport;
        }
    }
}
