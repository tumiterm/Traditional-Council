//     Copyright © Forek ICT.
// </copyright>
// Created By:      IF Oliphant (on IFOliphantPC)
// Created Date:    12/Apr/2025 16:41 PM
// Purpose:         Defines the UnitOfWork.

#region Using Directives
using System.Threading;
using ForekBase.Application.Common.Interfaces;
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
using ForekBase.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using ForekBase.Infrastructure.Repository.Authentication;
using ForekBase.Infrastructure.Repository.Burial;
using ForekBase.Infrastructure.Repository.Community;
using ForekBase.Infrastructure.Repository.CouncilMembers;
using ForekBase.Infrastructure.Repository.Events;
using ForekBase.Infrastructure.Repository.Finance;
using ForekBase.Infrastructure.Repository.Initiation;
using ForekBase.Infrastructure.Repository.Legal;
using ForekBase.Infrastructure.Repository.Municipal;
using ForekBase.Infrastructure.Repository.Trading;
using ForekBase.Infrastructure.Repository.TraditionalLeaders;
using ForekBase.Infrastructure.Repository.VillagePlot;
using System.Threading.Tasks;
#endregion

namespace ForekBase.Infrastructure.Repository
{
    public class UnitOfWork : IUnitOfWork
    {
        /// <summary>
        /// The db context for accessing repositories and committing changes.
        /// </summary>
        private readonly ApplicationDbContext _db;

        /// <summary>
        /// Gets the repository for Beneficiary entities.
        /// </summary>
        public IBeneficiaryRepository Beneficiary { get; private set; }

        /// <summary>
        /// Gets the repository for Burial Record entities.
        /// </summary>
        public IBurialRecordRepository BurialRecord { get; private set; }

        /// <summary>
        /// Gets the repository for Burial-Site entities.
        /// </summary>
        public IBurialSiteRepository BurialSite { get; private set; }

        /// <summary>
        /// Gets the repository for Cemetery entities.
        /// </summary>
        public ICemeteryRepository Cemetery { get; private set; }

        /// <summary>
        /// Gets the repository for Chief entities.
        /// </summary>
        public IChiefRepository Chief { get; private set; }

        /// <summary>
        /// Gets the repository for CommunityMember-Levy entities.
        /// </summary>
        public ICommunityMemberLevyRepository CommunityMemberLevy { get; }

        /// <summary>
        /// Gets the repository for CommunityMemberOpportunity entities.
        /// </summary>
        public ICommunityMemberOpportunityRepository CommunityMemberOpportunity { get; }

        /// <summary>
        /// Gets the repository for ControllerAction entities.
        /// </summary>
        public IControllerActionRepository ControllerAction { get; }

        /// <summary>
        /// Gets the repository for Circumcision-Initiates entities.
        /// </summary>
        public ICircumcisionInitiatesRepository CircumcisionInitiates { get; private set; }

        /// <summary>
        /// Gets the repository for CommunityMember entities.
        /// </summary>
        public ICommunityMembersRepository CommunityMembers { get; private set; }

        /// <summary>
        /// Gets the repository for Councillor entities.
        /// </summary>
        public ICouncillorRepository Councillor { get; private set; }

        /// <summary>
        /// Gets the repository for CouncilMembers entities.
        /// </summary>
        public ICouncilMembersRepository CouncilMembers { get; private set; }

        /// <summary>
        /// Gets the repository for CulturalEvents entities.
        /// </summary>
        public ICulturalEventsRepository CulturalEvents { get; private set; }

        /// <summary>
        /// Gets the repository for the ceremonies a council's villages hold.
        /// </summary>
        public ICulturalCeremonyTypeRepository CulturalCeremonyTypes { get; private set; }

        /// <summary>
        /// Gets the repository for Death Report entities.
        /// </summary>
        public IDeathReportRepository DeathReport { get; private set; }

        /// <summary>
        /// Gets the repository for Dispute entities.
        /// </summary>
        public IDisputeRepository Dispute { get; private set; }

        /// <summary>
        /// Gets the repository for Disciplinary Action entities.
        /// </summary>
        public IDisciplinaryActionRepository DisciplinaryAction { get; private set; }

        /// <summary>
        /// Gets the repository for Family entities.
        /// </summary>
        public IFamilyRepository Family { get; private set; }

        /// <summary>
        /// Gets the repository for Hearing entities.
        /// </summary>
        public IHearingRepository Hearing { get; private set; }

        /// <summary>
        /// Gets the repository for Headsmen entities.
        /// </summary>
        public IHeadsmenRepository Headsmen { get; private set; }

        /// <summary>
        /// Gets the repository for village subdivisions.
        /// </summary>
        public IVillageSectionRepository VillageSection { get; private set; }

        /// <summary>
        /// Gets the repository for headman jurisdictions.
        /// </summary>
        public IHeadmanJurisdictionRepository HeadmanJurisdiction { get; private set; }

        /// <summary>
        /// Gets the repository for Initiation-School entities.
        /// </summary>
        public IInitiationSchoolRepository InitiationSchool { get; private set; }

        /// <summary>
        /// Gets the repository for Office entities.
        /// </summary>
        public ICouncilOffice Office { get; private set; }

        /// <summary>
        /// Gets the repository for Opportunity entities.
        /// </summary>
        public IOpportunityRepository Opportunity { get; private set; }

        /// <summary>
        /// Gets the repository for the Payment entities.
        /// </summary>
        public IPaymentRepository Payment { get; private set; }

        /// <summary>
        /// Gets the repository for Project entities.
        /// </summary>
        public IProjectRepository Project { get; private set; }

        /// <summary>
        /// Gets the repository for Project Sub-contractor entities.
        /// </summary>
        public IProjectSubcontractorRepository ProjectSubcontractor { get; private set; }

        /// <summary>
        /// Gets the repository for the Role.
        /// </summary>
        public IRoleRepository Role { get; private set; }

        /// <summary>
        /// Gets the repository for the Trading entities.
        /// </summary>
        public ISpazaHawkerRepository SpazaHawker { get; private set; }

        /// <summary>
        /// Gets the repository for the Trading entities.
        /// </summary>
        public IUserRoleRepository UserRole { get; private set; }

        /// <summary>
        /// Gets the repository for Levy entities.
        /// </summary>
        public ILevyRepository Levy { get; private set; }

        /// <summary>
        /// Gets the repository for Municipality entities.
        /// </summary>
        public IMunicipalityRepository Municipality { get; private set; }

        /// <summary>
        /// Gets the repository for Plot entities.
        /// </summary>
        public IPlotRepository Plot { get; private set; }

        /// <summary>
        /// Gets the repository for PlotDocument entities.
        /// </summary>
        public IPlotDocumentRepository PlotDocument { get; private set; }

        /// <summary>
        /// Gets the repository for PlotHistory entities.
        /// </summary>
        public IPlotHistoryRepository PlotHistory { get; private set; }

        /// <summary>
        /// Gets the repository for plot boundary beacons.
        /// </summary>
        public IPlotBoundaryPointRepository PlotBoundaryPoint { get; private set; }

        /// <summary>
        /// Gets the repository for PlotOccupants entities.
        /// </summary>
        public IPlotOccupantsRepository PlotOccupants { get; private set; }

        /// <summary>
        /// Gets the repository for PlotTransaction entities.
        /// </summary>
        public IPlotTransactionRepository PlotTransaction { get; private set; }

        /// <summary>
        /// Gets the repository for ProductKey entities.
        /// </summary>
        public IProductKeyRepository ProductKey { get; private set; }

        /// <summary>
        /// Gets the repository for Question entities.
        /// </summary>
        public IQuestionRepository Question { get; private set; }

        /// <summary>
        /// Gets the repository for RolePermission entities.
        /// </summary>
        public IRolePermissionRepository RolePermission { get; private set; }

        /// <summary>
        /// Gets the repository for ServiceProvider entities.
        /// </summary>
        public IServiceProviderRepository ServiceProvider { get; private set; }

        /// <summary>
        /// Gets the repository for Survey entities.
        /// </summary>
        public ISurveyRepository Survey { get; private set; }

        /// <summary>
        /// Gets the repository for Tenant entities.
        /// </summary>
        public ITenantRepository Tenant { get; private set; }

        /// <summary>
        /// Gets the repository for Traditional Council entities.
        /// </summary>
        public ITraditionalCouncilRepository TraditionalCouncil { get; private set; }

        /// <summary>
        /// Gets the repository for Village entities.
        /// </summary>
        public IVillageRepository Village { get; private set; }

        /// <summary>
        /// Gets the repository for the UserAccount entity.
        /// </summary>
        public IUserAccountRepository UserAccount { get; private set; }

        /// <summary>
        /// Gets the repository for Ward entities.
        /// </summary>
        public IWardRepository Ward { get; private set; }

        public IRepository<Domain.Entities.CouncillorWard> CouncillorWard { get; private set; }

        public IRepository<Domain.Entities.CouncillorChange> CouncillorChange { get; private set; }

        public IRepository<Domain.Entities.ChiefChange> ChiefChange { get; private set; }

        public IRepository<Domain.Entities.HeadsmanChange> HeadsmanChange { get; private set; }

        public IRepository<Domain.Entities.ChiefSuccession> ChiefSuccession { get; private set; }

        public IRepository<Domain.Entities.CouncilLeadershipChange> CouncilLeadershipChange { get; private set; }

        public IRepository<Domain.Entities.CouncilMembershipChange> CouncilMembershipChange { get; private set; }

        public IRepository<Domain.Entities.CouncilPosition> CouncilPosition { get; private set; }

        public IRepository<Domain.Entities.CouncilMemberPosition> CouncilMemberPosition { get; private set; }

        public IRepository<Domain.Entities.CouncilResponsibility> CouncilResponsibility { get; private set; }

        public IRepository<Domain.Entities.CouncilCommittee> CouncilCommittee { get; private set; }

        public IRepository<Domain.Entities.CouncilCommitteeMember> CouncilCommitteeMember { get; private set; }

        /// <inheritdoc />
        public IRepository<Domain.Entities.InitiationSchoolPermitDocument> InitiationSchoolPermitDocument { get; private set; }

        public IRepository<Domain.Entities.CouncilCompositionRule> CouncilCompositionRule { get; private set; }

        public IRepository<Domain.Entities.TraditionalCouncilMunicipalWard> TraditionalCouncilMunicipalWard { get; private set; }

        /// <summary>
        /// Gets the repository for Yard-Burial Approval entities.
        /// </summary>
        public IYardBurialApprovalRepository YardBurialApproval { get; private set; }

        /// <summary>
        /// Initializes a new instance of the <see cref="UnitOfWork"/> class.
        /// This class encapsulates the transaction logic and the repositories needed for Survey and Question entities.
        /// </summary>
        /// <param name="db">The database context.</param>
        public UnitOfWork(ApplicationDbContext db)
        {
            _db = db;
            Survey = new SurveyRepository(_db);
            Question = new QuestionRepository(_db);
            Family = new FamilyRepository(_db);
            Village = new VillageRepository(_db);
            Chief = new ChiefRepository(_db);
            Office = new CouncilOfficeRepository(_db);
            TraditionalCouncil = new TraditionalCouncilRepository(_db);
            CommunityMembers = new CommunityMemberRepository(_db);
            Dispute = new DisputeRepository(_db);
            DisciplinaryAction = new DisiplinaryActionRepository(_db);
            Hearing = new HearingRepository(_db);
            CouncilMembers = new TraditionaCouncilMembersRepository(_db);
            Municipality = new MunicipalityRepository(_db);
            Councillor = new CouncillorRepository(_db);
            Ward = new WardRepository(_db);
            CouncillorWard = new Repository<Domain.Entities.CouncillorWard>(_db);
            CouncillorChange = new Repository<Domain.Entities.CouncillorChange>(_db);
            ChiefChange = new Repository<Domain.Entities.ChiefChange>(_db);
            HeadsmanChange = new Repository<Domain.Entities.HeadsmanChange>(_db);
            ChiefSuccession = new Repository<Domain.Entities.ChiefSuccession>(_db);
            CouncilLeadershipChange = new Repository<Domain.Entities.CouncilLeadershipChange>(_db);
            CouncilMembershipChange = new Repository<Domain.Entities.CouncilMembershipChange>(_db);
            CouncilPosition = new Repository<Domain.Entities.CouncilPosition>(_db);
            CouncilMemberPosition = new Repository<Domain.Entities.CouncilMemberPosition>(_db);
            CouncilResponsibility = new Repository<Domain.Entities.CouncilResponsibility>(_db);
            CouncilCommittee = new Repository<Domain.Entities.CouncilCommittee>(_db);
            CouncilCommitteeMember = new Repository<Domain.Entities.CouncilCommitteeMember>(_db);
            InitiationSchoolPermitDocument = new Repository<Domain.Entities.InitiationSchoolPermitDocument>(_db);
            CouncilCompositionRule = new Repository<Domain.Entities.CouncilCompositionRule>(_db);
            TraditionalCouncilMunicipalWard = new Repository<Domain.Entities.TraditionalCouncilMunicipalWard>(_db);
            Headsmen = new HeadsmenRepository(db);
            VillageSection = new VillageSectionRepository(db);
            HeadmanJurisdiction = new HeadmanJurisdictionRepository(db);
            UserAccount = new UserAccountRepository(_db);
            Project = new ProjectRepository(_db);
            Opportunity = new OpportunityRepository(_db);
            ServiceProvider = new ServiceProviderRepository(_db);
            ProjectSubcontractor = new ProjectSubcontractorRepository(_db);
            CommunityMemberOpportunity = new CommunityMemberOpportunityRepository(_db);
            Cemetery = new CemeteryRepository(_db);
            BurialRecord = new BurialRecordRepository(_db); 
            BurialSite = new BurialSiteRepository(_db);
            DeathReport = new DeathReportRepository(_db);
            YardBurialApproval = new YardBurialApprovalRepository(_db);
            CircumcisionInitiates = new CircumcisionInitiatesRepository(_db);
            InitiationSchool = new InitiationSchoolRepository(_db);
            Payment = new PaymentRepository(_db);
            Levy = new LevyRepository(_db);
            CommunityMemberLevy = new CommunityMemberLevyRepository(_db);
            SpazaHawker = new SpazaHawkerRepository(_db);
            CulturalEvents = new CulturalEventsRepository(_db);
            CulturalCeremonyTypes = new CulturalCeremonyTypeRepository(_db);
            Plot = new PlotRepository(_db);
            PlotDocument = new PlotDocumentRepository(_db);
            PlotHistory = new PlotHistoryRepository(_db);
            PlotBoundaryPoint = new PlotBoundaryPointRepository(_db);
            PlotOccupants = new PlotOccupantsRepository(_db);
            PlotTransaction = new PlotTransactionRepository(_db);
            Beneficiary = new BeneficiaryRepository(_db); 
            Role = new RoleRepository(_db);
            UserRole = new UserRoleRepository(_db);
            RolePermission = new RolePermissionRepository(_db);
            ControllerAction = new ControllerActionRepository(_db);
            Tenant = new TenantRepository(_db);
            ProductKey = new ProductKeyRepository(_db); 
        }

        /// <summary>
        /// Saves all changes made in the unit of work to the database asynchronously.
        /// </summary>
        /// <returns>A <see cref="ValidationResponse"/> indicating the outcome of the save operation.</returns>
        /// <summary>
        /// Commits all pending changes in the unit of work.
        /// </summary>
        /// <returns>
        /// A successful <see cref="ValidationResponse"/>. Failures surface as exceptions
        /// from the provider (for example <see cref="DbUpdateException"/>).
        /// </returns>
        /// <remarks>
        /// This previously reported an error whenever <c>SaveChanges</c> returned 0. Zero is
        /// the normal, successful result when there is nothing pending — an idempotent
        /// operation that found no work to do, or an update whose values were unchanged — so
        /// callers were told "Save failed" for operations that had in fact succeeded.
        /// A genuine failure throws rather than returning 0.
        /// </remarks>
        public async Task<ValidationResponse> SaveChangesAsync(CancellationToken cancellationToken = default)
        {
            await _db.SaveChangesAsync(cancellationToken);

            return new ValidationResponse();
        }

    }
}
