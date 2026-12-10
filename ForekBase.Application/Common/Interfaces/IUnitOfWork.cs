// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Created By:      IF Oliphant (on IFOliphantPC)
// Created Date:    06/12/2024 21:33 PM
// Purpose:         Defines the IUnitOfWork Class

#region Usings
using ForekBase.Application.Common.Interfaces.Authentication;
using ForekBase.Application.Common.Interfaces.Burial;
using ForekBase.Application.Common.Interfaces.Community;
using ForekBase.Application.Common.Interfaces.CouncilMembers;
using ForekBase.Application.Common.Interfaces.Events;
using ForekBase.Application.Common.Interfaces.Finance;
using ForekBase.Application.Common.Interfaces.Initiation;
using ForekBase.Application.Common.Interfaces.Legal;
using ForekBase.Application.Common.Interfaces.Municipal;
using ForekBase.Application.Common.Interfaces.Trading;
using ForekBase.Application.Common.Interfaces.TraditionalLeaders;
using ForekBase.Application.Common.Interfaces.VillagePlot;
using ForekBase.Domain.Entities.Common;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading;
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
        /// Gets the repository for managing the beneficiary-related operations.
        /// </summary>
        IBeneficiaryRepository Beneficiary { get; }

        /// <summary>
        /// Gets the repository for managing the BurialRecord-related operations.
        /// </summary>
        IBurialRecordRepository BurialRecord { get; }

        /// <summary>
        /// Gets the repository for managing the BurialSite-related operations.
        /// </summary>
        IBurialSiteRepository BurialSite { get; }

        /// <summary>
        /// Gets the repository for managing the Cemetery-related operations.
        /// </summary>
        ICemeteryRepository Cemetery { get; }

        /// <summary>
        /// Gets the repository for managing the Chief-related operations.
        /// </summary>
        IChiefRepository Chief { get; }

        /// <summary>
        /// Gets the repository for managing the Circumcision-Initiates related operations.
        /// </summary>
        ICircumcisionInitiatesRepository CircumcisionInitiates { get; }

        /// <summary>
        /// Gets the repository for managing the CommunityMembers Levy-related operations.
        /// </summary>
        ICommunityMemberLevyRepository CommunityMemberLevy { get; }

        /// <summary>
        /// Gets the repository for managing the CommunityMembers Opportunities-related operations.
        /// </summary>
        ICommunityMemberOpportunityRepository CommunityMemberOpportunity { get; }

        /// <summary>
        /// Gets the repository for managing the CommunityMembers-related operations.
        /// </summary>
        ICommunityMembersRepository CommunityMembers { get; }

        /// <summary>
        /// Gets the repository for managing the Councillor-related operations.
        /// </summary>
        ICouncillorRepository Councillor { get; }

        /// <summary>
        /// Gets the repository for managing the CouncilMembers-related operations.
        /// </summary>
        ICouncilMembersRepository CouncilMembers { get; }

        /// <summary>
        /// Gets the repository for managing the Cutural-Events related operations.
        /// </summary>
        ICulturalEventsRepository CulturalEvents { get; }

        /// <summary>
        /// Gets the repository for the ceremonies a council's villages hold.
        /// </summary>
        ICulturalCeremonyTypeRepository CulturalCeremonyTypes { get; }

        /// <summary>
        /// Gets the repository for managing the Death-Report related operations.
        /// </summary>
        IDeathReportRepository DeathReport { get; }

        /// <summary>
        /// Gets the repository for managing the DisciplinaryAction-related operations.
        /// </summary>
        IDisciplinaryActionRepository DisciplinaryAction { get; }

        /// <summary>
        /// Gets the repository for managing the Dispute-related operations.
        /// </summary>
        IDisputeRepository Dispute { get; }

        /// <summary>
        /// Gets the repository for managing the Familyy-related operations.
        /// </summary>
        IFamilyRepository Family { get; }

        /// <summary>
        /// Gets the repository for managing the Headsmen-related operations.
        /// </summary>
        IHeadsmenRepository Headsmen { get; }

        /// <summary>
        /// Gets the repository for village subdivisions - sections and traditional wards.
        /// </summary>
        IVillageSectionRepository VillageSection { get; }

        /// <summary>
        /// Gets the repository for the areas each headman is responsible for.
        /// </summary>
        IHeadmanJurisdictionRepository HeadmanJurisdiction { get; }

        /// <summary>
        /// Gets the repository for managing the Hearing-Related operations.
        /// </summary>
        IHearingRepository Hearing { get; }

        /// <summary>
        /// Gets the repository for managing the Initiation-School related operations.
        /// </summary>
        IInitiationSchoolRepository InitiationSchool { get; }

        /// <summary>
        /// Gets the repository for managing the Levy related operations.
        /// </summary>
        ILevyRepository Levy { get; }

        /// <summary>
        /// Gets the repository for managing the Municpality operations.
        /// </summary>
        IMunicipalityRepository Municipality { get; }

        /// <summary>
        /// Gets the repository for managing the Traditional Office operations.
        /// </summary>
        ICouncilOffice Office { get; }

        /// <summary>
        /// Gets the repository for managing the Traditional Office operations.
        /// </summary>
        IOpportunityRepository Opportunity { get; }

        /// <summary>
        /// Gets the repository for managing a payment the system.
        /// </summary>
        IPaymentRepository Payment { get; }

        /// <summary>
        /// Gets the repository for managing a plot in a village.
        /// </summary>
        IPlotRepository Plot { get; }

        /// <summary>
        /// Gets the repository for managing the plot document.
        /// </summary>
        IPlotDocumentRepository PlotDocument { get; }

        /// <summary>
        /// Gets the repository for managing the plot history.
        /// </summary>
        IPlotHistoryRepository PlotHistory { get; }

        /// <summary>
        /// Gets the repository for plot boundary beacons.
        /// </summary>
        IPlotBoundaryPointRepository PlotBoundaryPoint { get; }

        /// <summary>
        /// Gets the repository for managing the plot occupants.
        /// </summary>
        IPlotOccupantsRepository PlotOccupants { get; }

        /// <summary>
        /// Gets the repository for managing the plot transaction.
        /// </summary>
        IPlotTransactionRepository PlotTransaction { get; }

        /// <summary>
        /// Gets the repository for managing a project in a village.
        /// </summary>
        IProjectRepository Project { get; }

        /// <summary>
        /// Gets the repository for managing the project sub-contractor.
        /// </summary>
        IProjectSubcontractorRepository ProjectSubcontractor { get; }

        /// <summary>
        /// Gets the repository for managing question-related operations.
        /// </summary>
        IQuestionRepository Question { get; }

        /// <summary>
        /// Gets the repository for managing service provider-related operations.
        /// </summary>
        IServiceProviderRepository ServiceProvider { get; }

        /// <summary>
        /// Gets the repository for managing trading-related operations.
        /// </summary>
        ISpazaHawkerRepository SpazaHawker { get; }

        /// <summary>
        /// Gets the repository for managing survey-related operations.
        /// </summary>
        ISurveyRepository Survey {  get; }

        /// <summary>
        /// Gets the repository for managing traditional council-related operations.
        /// </summary>
        ITraditionalCouncilRepository TraditionalCouncil { get; }

        /// <summary>
        /// Gets the repository for managing traditional user-account operations.
        /// </summary>
        IUserAccountRepository UserAccount { get; }

        /// <summary>
        /// Gets the repository for managing the Village-related operations.
        /// </summary>
        IVillageRepository Village { get; }

        /// <summary>
        /// Gets the repository for managing the Ward-related operations.
        /// </summary>
        IWardRepository Ward { get; }

        /// <summary>
        /// Gets the repository for councillor ward assignments, past and present.
        /// </summary>
        IRepository<Domain.Entities.CouncillorWard> CouncillorWard { get; }

        /// <summary>Gets the repository for recorded councillor changes.</summary>
        IRepository<Domain.Entities.CouncillorChange> CouncillorChange { get; }

        /// <summary>Gets the repository for recorded traditional leader changes.</summary>
        IRepository<Domain.Entities.ChiefChange> ChiefChange { get; }

        /// <summary>Gets the repository for recorded headman changes.</summary>
        IRepository<Domain.Entities.HeadsmanChange> HeadsmanChange { get; }

        /// <summary>Gets the repository for traditional leadership successions.</summary>
        IRepository<Domain.Entities.ChiefSuccession> ChiefSuccession { get; }

        /// <summary>Gets the repository for a council leadership position changing hands.</summary>
        IRepository<Domain.Entities.CouncilLeadershipChange> CouncilLeadershipChange { get; }

        /// <summary>Gets the repository for recorded council membership changes.</summary>
        IRepository<Domain.Entities.CouncilMembershipChange> CouncilMembershipChange { get; }

        /// <summary>Gets the repository for configurable council positions.</summary>
        IRepository<Domain.Entities.CouncilPosition> CouncilPosition { get; }

        /// <summary>Gets the repository for positions held by members.</summary>
        IRepository<Domain.Entities.CouncilMemberPosition> CouncilMemberPosition { get; }

        /// <summary>Gets the repository for position and member responsibilities.</summary>
        IRepository<Domain.Entities.CouncilResponsibility> CouncilResponsibility { get; }

        /// <summary>Gets the repository for a council's committees. Requirement 22.</summary>
        IRepository<Domain.Entities.CouncilCommittee> CouncilCommittee { get; }

        /// <summary>Gets the repository for committee seats. Requirements 22 and 23.</summary>
        IRepository<Domain.Entities.CouncilCommitteeMember> CouncilCommitteeMember { get; }

        /// <summary>Gets the repository for a council's composition requirements.</summary>
        IRepository<Domain.Entities.CouncilCompositionRule> CouncilCompositionRule { get; }

        /// <summary>
        /// Gets the repository for the municipal wards a traditional council declares.
        /// </summary>
        IRepository<Domain.Entities.TraditionalCouncilMunicipalWard> TraditionalCouncilMunicipalWard { get; }

        /// <summary>
        /// Gets the repository for the permits held for an initiation school.
        /// </summary>
        /// <remarks>
        /// A permit hangs off a school rather than off a council, so it is reached through an
        /// entity the council filter already confines - which is why it needs no council column
        /// of its own, and why the download action looks the permit up by its own identifier and
        /// lets the school's filter answer.
        /// </remarks>
        IRepository<Domain.Entities.InitiationSchoolPermitDocument> InitiationSchoolPermitDocument { get; }

        /// <summary>
        /// Gets the repository for managing the Yard Burial-Approval related operations.
        /// </summary>
        IYardBurialApprovalRepository YardBurialApproval { get; }

        /// <summary>
        /// Gets the repository for managing role-related operations.
        /// </summary>
        IRoleRepository Role { get; }

        /// <summary>
        /// Gets the repository for managing role permission-related operations.
        /// </summary>
        IRolePermissionRepository RolePermission { get; }

        /// <summary>
        /// Gets the repository for managing user role-related operations.
        /// </summary>
        IUserRoleRepository UserRole { get; }

        /// <summary>
        /// Gets the repository for managing controller action-related operations.
        /// </summary>
        IControllerActionRepository ControllerAction { get; }

        /// <summary>
        /// Gets the repository for managing the product key.
        /// </summary>
        IProductKeyRepository ProductKey { get; }

        /// <summary>
        /// Gets the repository for managing the tenant.
        /// </summary>
        ITenantRepository Tenant { get; }

        /// <summary>
        /// Commits all changes made within the unit of work to the database asynchronously.
        /// </summary>
        /// <returns>
        /// A task representing the asynchronous operation, 
        /// containing a <see cref="ValidationResponse"/> that indicates 
        /// the success or failure of the operation.
        /// </returns>
        /// <param name="cancellationToken">A token to observe while waiting.</param>
        Task<ValidationResponse> SaveChangesAsync(CancellationToken cancellationToken = default);

    }
}
