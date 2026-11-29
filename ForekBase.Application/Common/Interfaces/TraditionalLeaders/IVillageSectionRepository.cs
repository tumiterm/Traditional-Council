// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Purpose:         Defines the IVillageSectionRepository Interface

#region Usings
using ForekBase.Domain.Entities;
#endregion

namespace ForekBase.Application.Common.Interfaces.TraditionalLeaders
{
    /// <summary>
    /// Represents a repository for managing <see cref="VillageSection"/> entities.
    /// </summary>
    public interface IVillageSectionRepository : IRepository<VillageSection>
    {
    }
}
