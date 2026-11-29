// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Purpose:         Defines the HeadmanJurisdictionRepository.

#region Usings
using ForekBase.Application.Common.Interfaces.TraditionalLeaders;
using ForekBase.Domain.Entities;
using ForekBase.Infrastructure.Data;
using System;
#endregion

namespace ForekBase.Infrastructure.Repository.TraditionalLeaders
{
    /// <summary>
    /// Repository for HeadmanJurisdiction entities.
    /// </summary>
    public class HeadmanJurisdictionRepository : Repository<HeadmanJurisdiction>, IHeadmanJurisdictionRepository
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="HeadmanJurisdictionRepository"/> class.
        /// </summary>
        /// <param name="context">The application's database context.</param>
        public HeadmanJurisdictionRepository(ApplicationDbContext context)
            : base(context ?? throw new ArgumentNullException(nameof(context)))
        {
        }
    }
}
