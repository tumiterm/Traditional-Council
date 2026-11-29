// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Purpose:         Defines the IHeadmanJurisdictionRepository Interface

#region Usings
using ForekBase.Domain.Entities;
#endregion

namespace ForekBase.Application.Common.Interfaces.TraditionalLeaders
{
    /// <summary>
    /// Represents a repository for managing <see cref="HeadmanJurisdiction"/> entities.
    /// </summary>
    public interface IHeadmanJurisdictionRepository : IRepository<HeadmanJurisdiction>
    {
    }
}
