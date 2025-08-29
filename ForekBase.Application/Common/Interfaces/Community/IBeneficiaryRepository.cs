// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Created By:      IF Oliphant (on IFOliphantPC)
// Created Date:    23/08/2025 14:07 PM
// Purpose:         Defines the IBeneficiaryRepository Interface

#region Usings
using ForekBase.Domain.Entities;
using System.Threading.Tasks;
#endregion

namespace ForekBase.Application.Common.Interfaces.Community
{
    /// <summary>
    /// Represents a repository for managing <see cref="Beneficiary"/> entities.
    /// Extends the generic <see cref="IRepository{T}"/> interface for additional operations specific to Beneficiaries.
    /// </summary>
    public interface IBeneficiaryRepository : IRepository<Beneficiary>
    {
        /// <summary>
        /// Updates an existing <see cref="Beneficiary"/> entity in the repository.
        /// </summary>
        /// <param name="beneficiary">
        /// The <see cref="Beneficiary"/> entity containing the updated data.
        /// </param>
        Task<Beneficiary> Update(Beneficiary beneficiary);
    }
}
