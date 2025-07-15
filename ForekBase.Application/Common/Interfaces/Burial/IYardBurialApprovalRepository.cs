// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Created By:      IF Oliphant (on IFOliphantPC)
// Created Date:    15/Jun/2025 17:54 PM
// Purpose:         Defines the IYardBurialApprovalRepository Interface

#region Usings
using ForekBase.Domain.Entities;
using System.Threading.Tasks;
#endregion

namespace ForekBase.Application.Common.Interfaces.Burial
{
    /// <summary>
    /// Represents a repository for managing <see cref="YardBurialApproval"/> entities.
    /// Extends the generic <see cref="IRepository{T}"/> interface for additional operations specific to YardBurialApproval(s).
    /// </summary>
    public interface IYardBurialApprovalRepository : IRepository<YardBurialApproval>
    {
        /// <summary>
        /// Updates an existing <see cref="YardBurialApproval"/> entity in the repository.
        /// </summary>
        /// <param name="yardBurialApproval">
        /// The <see cref="YardBurialApproval"/> entity containing the updated data.
        /// </param>
        Task<YardBurialApproval> Update(YardBurialApproval yardBurialApproval);
    }
}
