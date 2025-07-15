//     Copyright © Forek ICT.
// </copyright>
// Created By:      IF Oliphant (on IFOliphantPC)
// Created Date:    15/Jun/2025 14:03 PM
// Purpose:         Defines the BurialRecordRepository.

#region Usings
using ForekBase.Application.Common.Interfaces.Burial;
using ForekBase.Domain.Entities;
using ForekBase.Infrastructure.Data;
using System.Threading.Tasks;
#endregion

namespace ForekBase.Infrastructure.Repository.Burial
{
    public class BurialRecordRepository : Repository<BurialRecord>, IBurialRecordRepository
    {
        /// <summary>
        /// The application database context.
        /// </summary>
        private readonly ApplicationDbContext _context;

        public BurialRecordRepository(ApplicationDbContext context) : base(context)
        {
            _context = context;
        }

        /// <summary>
        /// Updates an existing burialRecord model in the repository.
        /// </summary>
        /// <param name="burialRecord">The burialRecord model to be updated.</param>
        public async Task<BurialRecord> Update(BurialRecord burialRecord)
        {
            _context.BurialRecords.Update(burialRecord);

            await _context.SaveChangesAsync();

            return burialRecord;
        }
    }
}
