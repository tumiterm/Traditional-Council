// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Purpose:         Defines the VillageSectionRepository.

#region Usings
using ForekBase.Application.Common.Interfaces.TraditionalLeaders;
using ForekBase.Domain.Entities;
using ForekBase.Infrastructure.Data;
using System;
#endregion

namespace ForekBase.Infrastructure.Repository.TraditionalLeaders
{
    /// <summary>
    /// Repository for VillageSection entities.
    /// </summary>
    public class VillageSectionRepository : Repository<VillageSection>, IVillageSectionRepository
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="VillageSectionRepository"/> class.
        /// </summary>
        /// <param name="context">The application's database context.</param>
        public VillageSectionRepository(ApplicationDbContext context)
            : base(context ?? throw new ArgumentNullException(nameof(context)))
        {
        }
    }
}
