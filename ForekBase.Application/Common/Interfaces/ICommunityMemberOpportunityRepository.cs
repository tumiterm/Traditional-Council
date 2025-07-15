// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Created By:      IF Oliphant (on IFOliphantPC)
// Created Date:    11/Jub/2025 12:58 PM
// Purpose:         Defines the ICommunityMemberOpportunityRepository Interface

#region Usings
using ForekBase.Domain.Entities;
using System.Threading.Tasks;
#endregion

namespace ForekBase.Application.Common.Interfaces
{
    public interface ICommunityMemberOpportunityRepository : IRepository<CommunityMemberOpportunity>
    {
        /// <summary>
        /// Updates an existing <see cref="communityMemberOpportunity"/> entity in the repository.
        /// </summary>
        /// <param name="communityMemberOpportunity">
        /// The <see cref="CommunityMemberOpportunity"/> entity containing the updated data.
        /// </param>
        Task<CommunityMemberOpportunity> Update(CommunityMemberOpportunity communityMemberOpportunity);
    }
}
