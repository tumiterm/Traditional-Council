// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Created By:      IF Oliphant (on IFOliphantPC)
// Created Date:    15/06/2025 14:00 PM
// Purpose:         Defines the IBurialRecordRepository Interface

#region Usings
using ForekBase.Domain.Entities;
using System.Threading.Tasks;
#endregion

namespace ForekBase.Application.Common.Interfaces.Burial
{
    /// <summary>
    /// Represents a repository for managing <see cref="BurialRecord"/> entities.
    /// Extends the generic <see cref="IRepository{T}"/> interface for additional operations specific to Burial-Records.
    /// </summary>
    public interface IBurialRecordRepository : IRepository<BurialRecord>
    {
        /// <summary>
        /// Updates an existing <see cref="BurialRecord"/> entity in the repository.
        /// </summary>
        /// <param name="burialRecord">
        /// The <see cref="BurialRecord"/> entity containing the updated data.
        /// </param>
        Task<BurialRecord> Update(BurialRecord burialRecord);
    }
}
