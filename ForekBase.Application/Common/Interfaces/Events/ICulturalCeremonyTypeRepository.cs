// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Purpose:         Defines the ICulturalCeremonyTypeRepository Interface

#region Usings
using ForekBase.Domain.Entities.Events;
#endregion

namespace ForekBase.Application.Common.Interfaces.Events
{
    /// <summary>
    /// Represents a repository for managing <see cref="CulturalCeremonyType"/> entities.
    /// </summary>
    /// <remarks>
    /// The generic repository is the whole interface. There is deliberately no
    /// <c>Update</c> here: <see cref="ICulturalEventsRepository.Update"/> and its siblings call
    /// <c>SaveChanges</c> inside the repository, which commits whatever else the unit of work
    /// was holding, and nothing new should take that up.
    /// </remarks>
    public interface ICulturalCeremonyTypeRepository : IRepository<CulturalCeremonyType>
    {
    }
}
