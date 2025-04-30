
#region Using Directives
using ForekBase.Application.Common.Interfaces;
using ForekBase.Application.Common.Interfaces.Community;
using ForekBase.Application.Common.Interfaces.Legal;
using ForekBase.Domain.Entities.Common;
using ForekBase.Infrastructure.Data;
using ForekBase.Infrastructure.Repository.Community;
using ForekBase.Infrastructure.Repository.Legal;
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
        /// Gets the repository for Chief entities.
        /// </summary>
        public IChiefRepository Chief { get; private set; }

        /// <summary>
        /// Gets the repository for Dispute entities.
        /// </summary>
        public IDisputeRepository Dispute { get; private set; }

        /// <summary>
        /// Gets the repository for Disciplinary Action entities.
        /// </summary>
        public IDisciplinaryActionRepository DisciplinaryAction { get; private set; }

        /// <summary>
        /// Gets the repository for CommunityMember entities.
        /// </summary>
        public ICommunityMembersRepository CommunityMembers { get; private set; }

        /// <summary>
        /// Gets the repository for Hearing entities.
        /// </summary>
        public IHearingRepository Hearing { get; private set; }

        /// <summary>
        /// Gets the repository for Office entities.
        /// </summary>
        public ICouncilOffice Office { get; private set; }

        /// <summary>
        /// Gets the repository for Family entities.
        /// </summary>
        public IFamilyRepository Family { get; private set; }

        /// <summary>
        /// Gets the repository for Question entities.
        /// </summary>
        public IQuestionRepository Question { get; private set; }

        /// <summary>
        /// Gets the repository for Survey entities.
        /// </summary>
        public ISurveyRepository Survey { get; private set; }

        /// <summary>
        /// Gets the repository for Traditional Council entities.
        /// </summary>
        public ITraditionalCouncilRepository TraditionalCouncil { get; private set; }

        /// <summary>
        /// Gets the repository for Village entities.
        /// </summary>
        public IVillageRepository Village { get; private set; }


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
        }

        /// <summary>
        /// Saves all changes made in the unit of work to the database asynchronously.
        /// </summary>
        /// <returns>A <see cref="ValidationResponse"/> indicating the outcome of the save operation.</returns>
        public async Task<ValidationResponse> SaveChangesAsync()
        {
            int resultCode = await _db.SaveChangesAsync();

            //assuming its not successful
            if(resultCode == 0)
            {
                return new ValidationResponse("Error, something unexpected happened. Save failed");
            }

           return new ValidationResponse();
        }

    }
}
