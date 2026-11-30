// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Created By:      IF Oliphant (on IFOliphantPC)
// Created Date:    20/04/2025 18:31 PM
// Purpose:         Defines the ITraditionalCouncilRepository Interface

#region Usings
using ForekBase.Domain.Entities;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
#endregion

namespace ForekBase.Application.Common.Interfaces
{

    /// <summary>
    /// Represents a repository for managing <see cref="ITraditionalCouncilRepository"/> entities.
    /// Extends the generic <see cref="IRepository{T}"/> interface for additional operations specific to Traditional Councils.
    /// </summary>
    /// <remarks>
    /// Carries no members of its own. It used to declare an <c>Update</c> that did exactly
    /// what the generic <c>UpdateEntityAsync&lt;T&gt;</c> does - a second way to save the same
    /// entity, with its own save call - and its one caller has moved to the generic member.
    /// The interface stays so the registration and the unit of work keep their shape.
    /// </remarks>
    public interface ITraditionalCouncilRepository : IRepository<Domain.Entities.TraditionalCouncil>
    {
    }
}
