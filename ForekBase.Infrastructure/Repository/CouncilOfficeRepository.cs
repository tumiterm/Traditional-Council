//     Copyright © Forek ICT.
// </copyright>
// Created By:      IF Oliphant (on IFOliphantPC)
// Created Date:    14/Apr/2025 14:33 PM
// Purpose:         Defines the CouncilOfficeRepository.

#region Usings
using ForekBase.Application.Common.Interfaces;
using ForekBase.Application.Service;
using ForekBase.Domain.Entities;
using ForekBase.Infrastructure.Data;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
#endregion

namespace ForekBase.Infrastructure.Repository
{
    public class CouncilOfficeRepository : Repository<TraditionalCouncilOffice>, ICouncilOffice
    {
        /// <summary>
        /// The application database context.
        /// </summary>
        private readonly ApplicationDbContext _context;

        public CouncilOfficeRepository(ApplicationDbContext context) : base(context)
        {
            _context = context;
        }

        /// <summary>
        /// Updates an existing village model in the repository.
        /// </summary>
        /// <param name="model">The village model to be updated.</param>
        public async Task<TraditionalCouncilOffice> Update(TraditionalCouncilOffice village)
        {
            _context.Offices.Update(village);

            await _context.SaveChangesAsync();

            return village;
        }
    }
}
