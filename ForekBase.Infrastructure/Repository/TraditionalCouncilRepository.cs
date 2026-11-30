//     Copyright © Forek ICT.
// </copyright>
// Created By:      IF Oliphant (on IFOliphantPC)
// Created Date:    20/Apr/2025 18:41 PM
// Purpose:         Defines the TraditionalCouncilRepository.


#region Usings
using ForekBase.Application.Common.Interfaces;
using ForekBase.Infrastructure.Data;
using System.Threading.Tasks;
#endregion

namespace ForekBase.Infrastructure.Repository
{
    /// <summary>
    /// Represents a repository specifically for performing operations on the Chief Repository.
    /// </summary>
    public class TraditionalCouncilRepository : Repository<Domain.Entities.TraditionalCouncil>, ITraditionalCouncilRepository
    {
        public TraditionalCouncilRepository(ApplicationDbContext context) : base(context)
        {
        }
    }
}
