// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Created By:      IF Oliphant (on IFOliphantPC)
// Created Date:    21/Jun/2025 03:27 AM
// Purpose:         Defines the ICommunityMemberLevy Interface

#region Usings
using ForekBase.Domain.Entities.Finance;
using System.Threading.Tasks;
#endregion

namespace ForekBase.Application.Common.Interfaces.Finance
{
    /// <summary>
    /// Represents a repository for managing <see cref="CommunityMemberLevy"/> entities.
    /// Extends the generic <see cref="IRepository{T}"/> interface for additional operations specific to the Community-Member Levy.
    /// </summary>
    public interface ICommunityMemberLevyRepository : IRepository<CommunityMemberLevy>
    {
        /// <summary>
        /// Updates an existing <see cref="CommunityMemberLevy"/> entity in the repository.
        /// </summary>
        /// <param name="communityMemberLevy">
        /// The <see cref="CommunityMemberLevy"/> entity containing the updated data.
        /// </param>
        Task<CommunityMemberLevy> Update(CommunityMemberLevy communityMemberLevy);
    }
}
