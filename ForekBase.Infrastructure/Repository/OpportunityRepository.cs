//     Copyright © Forek ICT.
// </copyright>
// Created By:      IF Oliphant (on IFOliphantPC)
// Created Date:    03/Jun/2025 23:49 PM
// Purpose:         Defines the OpportunityRepository.

using ForekBase.Application.Common.Interfaces;
using ForekBase.Domain.Entities;
using ForekBase.Infrastructure.Data;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ForekBase.Infrastructure.Repository
{
    /// <summary>
    /// Concrete implementation of the <see cref="IOpportunityRepository"/> interface for managing <see cref="Opportunity"/> entities.
    /// Inherits base repository functionality from <see cref="Repository{Opportunity}"/>.
    /// </summary>
    public class OpportunityRepository : Repository<Opportunity>, IOpportunityRepository
    {
        /// <summary>
        /// The application database context.
        /// </summary>
        private readonly ApplicationDbContext _context;

        /// <summary>
        /// Initializes a new instance of the <see cref="OpportunityRepository"/> class with the specified database context.
        /// </summary>
        /// <param name="context">The application's database context.</param>
        public OpportunityRepository(ApplicationDbContext context) : base(context)
        {
            _context = context;
        }

        /// <summary>
        /// Updates the specified <see cref="Opportunity"/> entity in the database.
        /// </summary>
        /// <param name="opportunity">The opportunity entity containing updated values.</param>
        /// <returns>A task that represents the asynchronous operation. 
        /// The task result contains the updated <see cref="Project"/>.</returns>
        public async Task<Opportunity> Update(Opportunity opportunity)
        {
            _context.opportunities.Update(opportunity);

            await _context.SaveChangesAsync();

            return opportunity;
        }
    }
}
