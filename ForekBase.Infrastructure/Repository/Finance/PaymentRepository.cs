//     Copyright © Forek ICT.
// </copyright>
// Created By:      IF Oliphant (on IFOliphantPC)
// Created Date:    21/Jun/2025 03:04 AM
// Purpose:         Defines the PaymentRepository.

#region Usings
using ForekBase.Application.Common.Interfaces.Finance;
using ForekBase.Infrastructure.Data;
using System;
using System.Threading.Tasks;
#endregion

namespace ForekBase.Infrastructure.Repository.Finance
{
    /// <summary>
    /// Represents a repository specifically for performing operations on the Payment Repository.
    /// </summary>
    public class PaymentRepository : Repository<Domain.Entities.Finance.Payment>, IPaymentRepository
    {
        /// <summary>
        /// The application database context.
        /// </summary>
        private readonly ApplicationDbContext _context;

        /// <summary>
        /// Initializes a new instance of the <see cref="PaymentRepository"/> class
        /// with the specified database context.
        /// </summary>
        /// <param name="context">The application's database context used for data operations.</param>
        public PaymentRepository(ApplicationDbContext context) : base(context)
        {
            _context = context ?? throw new ArgumentException(nameof(context));
        }

        /// <summary>
        /// Updates an existing Payment model in the repository.
        /// </summary>
        /// <param name="payment">The Payment model to be updated.</param>
        public async Task<Domain.Entities.Finance.Payment> Update(Domain.Entities.Finance.Payment payment)
        {
            _context.Payments.Update(payment);

            await _context.SaveChangesAsync();

            return payment;
        }
    }
}
