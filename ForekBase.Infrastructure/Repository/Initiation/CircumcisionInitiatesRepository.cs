//     Copyright © Forek ICT.
// </copyright>
// Created By:      IF Oliphant (on IFOliphantPC)
// Created Date:    21/Jun/2025 02:39 AM
// Purpose:         Defines the CircumcisionInitiatesRepository.

#region Usings
using ForekBase.Application.Common.Interfaces.Initiation;
using ForekBase.Domain.Entities;
using ForekBase.Infrastructure.Data;
using System.Threading.Tasks;
#endregion

namespace ForekBase.Infrastructure.Repository.Initiation
{
    /// <summary>
    /// Represents a repository specifically for performing operations on the Circumcision-Initiate Repository.
    /// </summary>
    public class CircumcisionInitiatesRepository : Repository<CircumcisionInitiate>, ICircumcisionInitiatesRepository
    {
        /// <summary>
        /// The application database context.
        /// </summary>
        private readonly ApplicationDbContext _context;

        /// <summary>
        /// Initializes a new instance of the <see cref="CircumcisionInitiatesRepository"/> class
        /// with the specified database context.
        /// </summary>
        /// <param name="context">The application's database context used for data operations.</param>
        public CircumcisionInitiatesRepository(ApplicationDbContext context) : base(context)
        {
            _context = context;
        }

        /// <summary>
        /// Updates an existing Circumcision-Initiate model in the repository.
        /// </summary>
        /// <param name="circumcisionInitiate">The Circumcision-Initiate model to be updated.</param>
        public async Task<CircumcisionInitiate> Update(CircumcisionInitiate circumcisionInitiate)
        {
            _context.CircumcisionInitiates.Update(circumcisionInitiate);

            await _context.SaveChangesAsync();

            return circumcisionInitiate;
        }
    }
}
