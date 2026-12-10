// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Purpose:         Defines the CulturalCeremonyTypeRepository.

#region Usings
using ForekBase.Application.Common.Interfaces.Events;
using ForekBase.Domain.Entities.Events;
using ForekBase.Infrastructure.Data;
#endregion

namespace ForekBase.Infrastructure.Repository.Events
{
    /// <summary>
    /// The repository for the ceremonies a council's villages hold.
    /// </summary>
    public class CulturalCeremonyTypeRepository
        : Repository<CulturalCeremonyType>, ICulturalCeremonyTypeRepository
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="CulturalCeremonyTypeRepository"/> class.
        /// </summary>
        /// <param name="context">The application database context.</param>
        /// <remarks>
        /// <c>useSoftDelete: false</c>, deliberately and unusually. The base repository
        /// defaults to true, and its soft-delete branch has the line that would clear
        /// <c>IsActive</c> commented out - so a "delete" through it updates the row, changes
        /// nothing and reports success. Three services in this module worked that way until
        /// this slice.
        /// <para>
        /// This entity does not need that branch in any case: taking a ceremony out of use is
        /// its own operation, <c>SetCeremonyStandingAsync</c>, which writes <c>IsActive</c>
        /// itself and says so on the screen. A delete here is a real delete, and the service
        /// only reaches it for a row that is not part of the standard list, is not shared with
        /// the other councils, and that no event names.
        /// </para>
        /// </remarks>
        public CulturalCeremonyTypeRepository(ApplicationDbContext context)
            : base(context, useSoftDelete: false)
        {
        }
    }
}
