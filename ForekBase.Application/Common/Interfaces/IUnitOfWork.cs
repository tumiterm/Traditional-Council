// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Created By:      IF Oliphant (on IFOliphantPC)
// Created Date:    06/12/2024 21:33 PM
// Purpose:         Defines the IUnitOfWork Class

#region Usings
using ForekBase.Application.Common.Interfaces.Community;
using ForekBase.Application.Common.Interfaces.Legal;
using ForekBase.Domain.Entities.Common;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
#endregion

namespace ForekBase.Application.Common.Interfaces
{
    /// <summary>
    /// Represents a unit of work that encapsulates the transactional management of repositories.
    /// </summary>
    public interface IUnitOfWork
    {
        /// <summary>
        /// Gets the repository for managing the Chief-related operations.
        /// </summary>
        IChiefRepository Chief { get; }

        /// <summary>
        /// Gets the repository for managing the CommunityMembers-related operations.
        /// </summary>
        ICommunityMembersRepository CommunityMembers { get; }

        /// <summary>
        /// Gets the repository for managing the Familyy-related operations.
        /// </summary>
        IFamilyRepository Family { get; }

        /// <summary>
        /// Gets the repository for managing the Traditional Office operations.
        /// </summary>
        ICouncilOffice Office { get; }

        /// <summary>
        /// Gets the repository for managing question-related operations.
        /// </summary>
        IQuestionRepository Question { get; }

        /// <summary>
        /// Gets the repository for managing survey-related operations.
        /// </summary>
        ISurveyRepository Survey {  get; }

        /// <summary>
        /// Gets the repository for managing traditional council-related operations.
        /// </summary>
        ITraditionalCouncilRepository TraditionalCouncil { get; }

        /// <summary>
        /// Gets the repository for managing the Village-related operations.
        /// </summary>
        IVillageRepository Village { get; }

        /// <summary>
        /// Gets the repository for managing the Dispute-related operations.
        /// </summary>
        IDisputeRepository Dispute { get; }

        /// <summary>
        /// Gets the repository for managing the DisciplinaryAction-related operations.
        /// </summary>
        IDisciplinaryActionRepository DisciplinaryAction { get; }

        /// <summary>
        /// Gets the repository for managing the Hearing-Related operations.
        /// </summary>
        IHearingRepository Hearing { get; }

        /// <summary>
        /// Commits all changes made within the unit of work to the database asynchronously.
        /// </summary>
        /// <returns>
        /// A task representing the asynchronous operation, 
        /// containing a <see cref="ValidationResponse"/> that indicates 
        /// the success or failure of the operation.
        /// </returns>
        Task<ValidationResponse> SaveChangesAsync();

    }
}
