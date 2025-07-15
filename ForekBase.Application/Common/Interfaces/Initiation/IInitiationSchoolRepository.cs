// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Created By:      IF Oliphant (on IFOliphantPC)
// Created Date:    21/Jun/2025 02:47 AM
// Purpose:         Defines the IInitiationSchools Interface

#region Usings
using ForekBase.Domain;
using System.Threading.Tasks;
#endregion

namespace ForekBase.Application.Common.Interfaces.Initiation
{
    /// <summary>
    /// Represents a repository for managing <see cref="InitiationSchool"/> entities.
    /// Extends the generic <see cref="IRepository{T}"/> interface for additional operations specific to the Initiation-School.
    /// </summary>
    public interface IInitiationSchoolRepository : IRepository<InitiationSchool>
    {
        /// <summary>
        /// Updates an existing <see cref="InitiationSchool"/> entity in the repository.
        /// </summary>
        /// <param name="initiationSchool">
        /// The <see cref="InitiationSchool"/> entity containing the updated data.
        /// </param>
        Task<InitiationSchool> Update(InitiationSchool initiationSchool);
    }
}
