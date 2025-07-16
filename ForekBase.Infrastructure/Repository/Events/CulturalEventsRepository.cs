//     Copyright © Forek ICT.
// </copyright>
// Created By:      IF Oliphant (on IFOliphantPC)
// Created Date:    16/Jul/2025 15:21 PM
// Purpose:         Defines the CulturalEventsRepository.

#region Usings
using ForekBase.Application.Common.Interfaces.Events;
using ForekBase.Domain.Entities.Events;
using ForekBase.Infrastructure.Data;
using System.Threading.Tasks;
#endregion

namespace ForekBase.Infrastructure.Repository.Events
{
    public class CulturalEventsRepository : Repository<CulturalEvent>, ICulturalEventsRepository
    {
        /// <summary>
        /// The application database context.
        /// </summary>
        private readonly ApplicationDbContext _context;

        public CulturalEventsRepository(ApplicationDbContext context) : base(context)
        {
            _context = context;
        }

        /// <summary>
        /// Updates an existing cultural-event model in the repository.
        /// </summary>
        /// <param name="culturalEvent">The cultural-event model to be updated.</param>
        public async Task<CulturalEvent> Update(CulturalEvent culturalEvent)
        {
            _context.CulturalEvents.Update(culturalEvent);

            await _context.SaveChangesAsync();

            return culturalEvent;
        }
    }
}
