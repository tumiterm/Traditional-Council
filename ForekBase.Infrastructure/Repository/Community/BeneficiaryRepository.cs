//     Copyright © Forek ICT.
// </copyright>
// Created By:      IF Oliphant (on IFOliphantPC)
// Created Date:    23/Aug/2025 17:21 PM
// Purpose:         Defines the Beneficiary.

#region Usings
using ForekBase.Application.Common.Interfaces.Community;
using ForekBase.Domain.Entities;
using ForekBase.Infrastructure.Data;
using System.Threading.Tasks;
#endregion

namespace ForekBase.Infrastructure.Repository.Community
{
    /// <summary>
    /// Represents a repository specifically for performing operations on the Beneficiary Repository.
    /// </summary>
    public class BeneficiaryRepository : Repository<Beneficiary>, IBeneficiaryRepository
    {
        /// <summary>
        /// The application database context.
        /// </summary>
        private readonly ApplicationDbContext _context;

        public BeneficiaryRepository(ApplicationDbContext context) : base(context)
        {
            _context = context;
        }

        /// <summary>
        /// Updates an existing beneficiary model in the repository.
        /// </summary>
        /// <param name="beneficiary">The beneficiary model to be updated.</param>
        public async Task<Beneficiary> Update(Beneficiary beneficiary)
        {
            _context.Beneficiary.Update(beneficiary);

            await _context.SaveChangesAsync();

            return beneficiary;
        }
    }
}
