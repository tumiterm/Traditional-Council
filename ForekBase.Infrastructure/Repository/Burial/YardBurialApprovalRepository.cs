//     Copyright © Forek ICT.
// </copyright>
// Created By:      IF Oliphant (on IFOliphantPC)
// Created Date:    15/Jun/2025 18:01 PM
// Purpose:         Defines the YardBurialApprovalRepository.

#region Usings
using ForekBase.Application.Common.Interfaces.Burial;
using ForekBase.Domain.Entities;
using ForekBase.Infrastructure.Data;
using System.Threading.Tasks;
#endregion

namespace ForekBase.Infrastructure.Repository.Burial
{
    /// <summary>
    /// Represents a repository specifically for performing operations on the Yard-Burial Approvals-Report Repository.
    /// </summary>
    public class YardBurialApprovalRepository : Repository<YardBurialApproval>, IYardBurialApprovalRepository
    {
        /// <summary>
        /// The application database context.
        /// </summary>
        private readonly ApplicationDbContext _context;
        public YardBurialApprovalRepository(ApplicationDbContext context) : base(context)
        {
            _context = context;
        }

        /// <summary>
        /// Updates an existing yardBurialApproval model in the repository.
        /// </summary>
        /// <param name="yardBurialApproval">The yardBurialApproval model to be updated.</param>
        public async Task<YardBurialApproval> Update(YardBurialApproval yardBurialApproval)
        {
            _context.YardBurialApprovals.Update(yardBurialApproval);

            await _context.SaveChangesAsync();

            return yardBurialApproval;
        }
    }
}
