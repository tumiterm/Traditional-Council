//     Copyright © Forek ICT.
// </copyright>
// Created By:      IF Oliphant (on IFOliphantPC)
// Created Date:    28/May/2025 16:29 PM
// Purpose:         Defines the WardRepository.

#region Usings
using ForekBase.Application.Common.Interfaces.Municipal;
using ForekBase.Domain.Entities;
using ForekBase.Infrastructure.Data;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
#endregion

namespace ForekBase.Infrastructure.Repository.Municipal
{
    /// <summary>
    /// Represents a repository specifically for performing operations on the Municipality Repository.
    /// </summary>
    public class WardRepository : Repository<Ward>, IWardRepository
    {
        /// <summary>
        /// The application database context.
        /// </summary>
        private readonly ApplicationDbContext _context;

        public WardRepository(ApplicationDbContext context) : base(context)
        {
            _context = context;
        }

        /// <summary>
        /// Updates an existing ward model in the repository.
        /// </summary>
        /// <param name="ward">The ward model to be updated.</param>
        public async Task<Ward> Update(Ward ward)
        {
            _context.Ward.Update(ward);

            await _context.SaveChangesAsync();

            return ward;
        }
    }
}
