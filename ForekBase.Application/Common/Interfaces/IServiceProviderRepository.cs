// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Created By:      IF Oliphant (on IFOliphantPC)
// Created Date:    05/04/2025 18:21 PM
// Purpose:         Defines the IServiceProvider Interface

#region Usings
using ForekBase.Domain.Entities;
using System.Threading.Tasks;
#endregion

namespace ForekBase.Application.Common.Interfaces
{
    public interface IServiceProviderRepository : IRepository<ServiceProviders>
    {
        /// <summary>
        /// Updates an existing <see cref="serviceProviders"/> entity in the repository.
        /// </summary>
        /// <param name="serviceProviders">
        /// The <see cref="ServiceProviders"/> entity containing the updated data.
        /// </param>
        Task<ServiceProviders> Update(ServiceProviders serviceProviders);
    }
}
