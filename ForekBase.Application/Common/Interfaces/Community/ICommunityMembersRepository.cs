// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Created By:      IF Oliphant (on IFOliphantPC)
// Created Date:    21/04/2025 17:39 PM
// Purpose:         Defines the ICommunityMembersRepository Interface

#region Usings
using ForekBase.Domain.Entities;
using System.Threading.Tasks;
#endregion

namespace ForekBase.Application.Common.Interfaces.Community
{
    /// <summary>
    /// Represents a repository for managing <see cref="CommunityMember"/> entities.
    /// Extends the generic <see cref="IRepository{T}"/> interface for additional operations specific to Community Members.
    /// </summary>
    public interface ICommunityMembersRepository : IRepository<CommunityMember>
    {
        /// <summary>
        /// Updates an existing <see cref="CommunityMember"/> entity in the repository.
        /// </summary>
        /// <param name="communityMember">
        /// The <see cref="CommunityMember"/> entity containing the updated data.
        /// </param>
        Task<CommunityMember> Update(CommunityMember communityMember);

    }
}
