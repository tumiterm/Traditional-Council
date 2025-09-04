using ForekBase.Domain.Entities;
using System;

namespace ForekBase.Application.Events
{
    /// <summary>
    /// Represents an event indicating that a levy has been paid by a member.
    /// </summary>
    public class LevyPaidEvent : DomainEvent
    {
        /// <summary>
        /// Gets the unique identifier of the member who paid the levy.
        /// </summary>
        public Guid MemberId { get; init; }

        /// <summary>
        /// Gets the amount of the levy paid.
        /// </summary>
        public decimal Amount { get; init; }

        /// <summary>
        /// Initializes a new instance of the <see cref="LevyPaidEvent"/> class.
        /// </summary>
        /// <param name="memberId">The unique identifier of the member. Must not be empty.</param>
        /// <param name="amount">The amount paid. Must be non-negative.</param>
        /// <exception cref="ArgumentException">Thrown when <paramref name="memberId"/> is empty or <paramref name="amount"/> is negative.</exception>
        public LevyPaidEvent(Guid memberId, decimal amount)
        {
            if (memberId == Guid.Empty)
            {
                throw new ArgumentException("MemberId cannot be empty.", nameof(memberId));
            }
            if (amount < 0)
            {
                throw new ArgumentException("Amount cannot be negative.", nameof(amount));
            }

            MemberId = memberId;
            Amount = amount;
        }
    }
}
