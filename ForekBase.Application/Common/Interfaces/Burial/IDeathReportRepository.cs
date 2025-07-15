// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Created By:      IF Oliphant (on IFOliphantPC)
// Created Date:    15/Jun/2025 17:41 PM
// Purpose:         Defines the IDeathReportRepository Interface

#region Usings
using ForekBase.Domain.Entities;
using System.Threading.Tasks;
#endregion

namespace ForekBase.Application.Common.Interfaces.Burial
{
    /// <summary>
    /// Represents a repository for managing <see cref="DeathReport"/> entities.
    /// Extends the generic <see cref="IRepository{T}"/> interface for additional operations specific to DeathReport(s).
    /// </summary>
    public interface IDeathReportRepository : IRepository<DeathReport>
    {
        /// <summary>
        /// Updates an existing <see cref="DeathReport"/> entity in the repository.
        /// </summary>
        /// <param name="deathReport">
        /// The <see cref="DeathReport"/> entity containing the updated data.
        /// </param>
        Task<DeathReport> Update(DeathReport deathReport);
    }
}
