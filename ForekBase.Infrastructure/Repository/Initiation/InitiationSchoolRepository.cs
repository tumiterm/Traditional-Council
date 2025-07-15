//     Copyright © Forek ICT.
// </copyright>
// Created By:      IF Oliphant (on IFOliphantPC)
// Created Date:    21/Jun/2025 02:52 AM
// Purpose:         Defines the InitiationSchoolRepository.

#region Usings
using ForekBase.Application.Common.Interfaces.Initiation;
using ForekBase.Domain;
using ForekBase.Infrastructure.Data;
using System.Threading.Tasks;
#endregion

namespace ForekBase.Infrastructure.Repository.Initiation
{
    /// <summary>
    /// Represents a repository specifically for performing operations on the Initiation-SchoolRepository.
    /// </summary>
    public class InitiationSchoolRepository : Repository<InitiationSchool>, IInitiationSchoolRepository
    {
        /// <summary>
        /// The application database context.
        /// </summary>
        private readonly ApplicationDbContext _context;

        /// <summary>
        /// Initializes a new instance of the <see cref="InitiationSchoolRepository"/> class
        /// with the specified database context.
        /// </summary>
        /// <param name="context">The application's database context used for data operations.</param>
        public InitiationSchoolRepository(ApplicationDbContext context) : base(context)
        {
            _context = context;
        }

        /// <summary>
        /// Updates an existing initiation-School model in the repository.
        /// </summary>
        /// <param name="initiationSchool">The initiation-School model to be updated.</param>
        public async Task<InitiationSchool> Update(InitiationSchool initiationSchool)
        {
            _context.InitiationSchools.Update(initiationSchool);

            await _context.SaveChangesAsync();

            return initiationSchool;
        }
    }
}
