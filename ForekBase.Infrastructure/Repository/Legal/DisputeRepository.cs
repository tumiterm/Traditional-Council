//     Copyright © Forek ICT.
// </copyright>
// Created By:      IF Oliphant (on IFOliphantPC)
// Created Date:    29/Apr/2025 13:41 PM
// Purpose:         Defines the DisputeRepository.

#region Usings
using ForekBase.Application.Common.Interfaces;
using ForekBase.Application.Common.Interfaces.Legal;
using ForekBase.Domain.Entities;
using ForekBase.Infrastructure.Data;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
#endregion

namespace ForekBase.Infrastructure.Repository.Legal
{
    /// <summary>
    /// Represents a repository specifically for performing operations on the Chief Repository.
    /// </summary>
    public class DisputeRepository : Repository<Dispute>, IDisputeRepository
    {
        /// <summary>
        /// The application database context.
        /// </summary>
        private readonly ApplicationDbContext _context;

        public DisputeRepository(ApplicationDbContext context) : base(context)
        {
            _context = context;
        }

        /// <summary>
        /// Updates an existing dispute model in the repository.
        /// </summary>
        /// <param name="dispute">The dispute model to be updated.</param>
        public async Task<Dispute> Update(Dispute dispute)
        {
            _context.Disputes.Update(dispute);

            await _context.SaveChangesAsync();

            return dispute;
        }
    }
}
