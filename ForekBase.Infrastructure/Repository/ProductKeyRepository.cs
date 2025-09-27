//     Copyright © Forek ICT.
// </copyright>
// Created By:      IF Oliphant (on IFOliphantPC)
// Created Date:    27/Sept/2025 13:01 PM
// Purpose:         Defines the ProductKeyRepository.

#region Usings
using ForekBase.Application.Common.Interfaces;
using ForekBase.Domain.Entities;
using ForekBase.Infrastructure.Data;
using System.Threading.Tasks;
#endregion

namespace ForekBase.Infrastructure.Repository
{
    /// <summary>
    /// Represents a repository specifically for performing operations on the ProductKey Repository.
    /// </summary>
    public class ProductKeyRepository : Repository<ProductKey>, IProductKeyRepository
    {
        /// <summary>
        /// The application database context.
        /// </summary>
        private readonly ApplicationDbContext _context;

        public ProductKeyRepository(ApplicationDbContext context) : base(context)
        {
            _context = context;
        }

        /// <summary>
        /// Updates an existing productKey model in the repository.
        /// </summary>
        /// <param name="productKey">The productKey model to be updated.</param>
        public async Task<ProductKey> Update(ProductKey productKey)
        {
            _context.ProductKeys.Update(productKey);

            await _context.SaveChangesAsync();

            return productKey;
        }
    }
}
