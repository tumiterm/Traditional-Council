// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Created By:      IF Oliphant (on IFOliphantPC)
// Created Date:    21/Jun/2025 02:33 AM
// Purpose:         Defines the ICircumcisionInitiatesRepository Interface

#region Usings
using ForekBase.Domain.Entities;
using System.Threading.Tasks;
#endregion

namespace ForekBase.Application.Common.Interfaces.Initiation
{
    /// <summary>
    /// Represents a repository for managing <see cref="CircumcisionInitiate"/> entities.
    /// Extends the generic <see cref="IRepository{T}"/> interface for additional operations specific to the Circumcision-Initiate.
    /// </summary>
    public interface ICircumcisionInitiatesRepository : IRepository<CircumcisionInitiate>
    {
        /// <summary>
        /// Updates an existing <see cref="CircumcisionInitiate"/> entity in the repository.
        /// </summary>
        /// <param name="circumcisionInitiate">
        /// The <see cref="CircumcisionInitiate"/> entity containing the updated data.
        /// </param>
        Task<CircumcisionInitiate> Update(CircumcisionInitiate circumcisionInitiate);
    }
}
