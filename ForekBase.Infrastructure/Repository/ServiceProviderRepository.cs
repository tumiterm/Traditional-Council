//     Copyright © Forek ICT.
// </copyright>
// Created By:      IF Oliphant (on IFOliphantPC)
// Created Date:    06/Jun/2025 11:31 PM
// Purpose:         Defines the ServiceProviderRepository.

#region Usings
using ForekBase.Application.Common.Interfaces;
using ForekBase.Domain.Entities;
using ForekBase.Infrastructure.Data;
using System.Threading.Tasks;
#endregion

namespace ForekBase.Infrastructure.Repository
{
    public class ServiceProviderRepository : Repository<ServiceProviders>, IServiceProviderRepository
    {
        /// <summary>
        /// The application database context.
        /// </summary>
        private readonly ApplicationDbContext _context;

        public ServiceProviderRepository(ApplicationDbContext context) : base(context)
        {
            _context = context;
        }

        /// <summary>
        /// Updates an existing serviceProvider model in the repository.
        /// </summary>
        /// <param name="serviceProvider">The serviceProvider model to be updated.</param>
        public async Task<ServiceProviders> Update(ServiceProviders serviceProvider)
        {
            _context.ServiceProviders.Update(serviceProvider);

            await _context.SaveChangesAsync();

            return serviceProvider;
        }
    }
}
