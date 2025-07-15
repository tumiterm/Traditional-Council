// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Created By:      IF Oliphant (on IFOliphantPC)
// Created Date:    21/Jun/2025 02:59 AM
// Purpose:         Defines the IPaymentRepository Interface

#region Usings
using ForekBase.Domain.Entities.Finance;
using System.Threading.Tasks;
#endregion

namespace ForekBase.Application.Common.Interfaces.Finance
{
    /// <summary>
    /// Represents a repository for managing <see cref="Payment"/> entities.
    /// Extends the generic <see cref="IRepository{T}"/> interface for additional operations specific to the Payment.
    /// </summary>
    public interface IPaymentRepository : IRepository<Payment>
    {
        /// <summary>
        /// Updates an existing <see cref="Payment"/> entity in the repository.
        /// </summary>
        /// <param name="payment">
        /// The <see cref="Payment"/> entity containing the updated data.
        /// </param>
        Task<Payment> Update(Payment payment);
    }
}
