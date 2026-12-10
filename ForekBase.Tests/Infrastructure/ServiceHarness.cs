// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Purpose:         Builds a real service over a real database for the council tests.

#region Usings
using AutoMapper;
using ForekBase.Application.Common.Interfaces;
using ForekBase.Application.Common.Interfaces.Licensing;
using ForekBase.Application.Service;
using ForekBase.Application.Service.Authentication;
using ForekBase.Application.Service.Municipal;
using ForekBase.Application.Service.TradCouncil;
using ForekBase.Application.Service.TraditionalLeaders;
using ForekBase.Application.Service.Community;
using ForekBase.Application.Service.CouncilMembers;
using ForekBase.Application.Service.Permissions;
using ForekBase.Application.Service.Events;
using ForekBase.Application.Service.Initiation;
using ForekBase.Domain.Entities;
using ForekBase.Domain.Entities.Enums;
using ForekBase.Domain.Entities.ViewModels;
using ForekBase.Infrastructure.Data;
using ForekBase.Infrastructure.Repository;

using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using System;
using System.Linq;
using System.Collections.Generic;

using System.Security.Claims;
using System.Threading.Tasks;
#endregion

namespace ForekBase.Tests.Infrastructure
{
    /// <summary>
    /// A traditional council service running against a real, empty database.
    /// </summary>
    /// <remarks>
    /// <para>
    /// A throwaway SQL Server LocalDB database per test, created and dropped by the harness.
    /// Not EF Core's InMemory provider, which <b>does not enforce unique indexes</b> — half
    /// of what these tests are about is unique indexes, and InMemory would let every
    /// duplicate test pass while proving nothing. Not SQLite either: SQLite has no schemas,
    /// so <c>MasterData.Contacts</c> and the other schema-qualified tables collide on the way
    /// in and the model cannot be created at all.
    /// </para>
    /// <para>
    /// The cost is a second or two per test. What it buys is that the unique indexes, the
    /// filtered indexes and the duplicate-key errors the service reads are the real ones.
    /// </para>
    /// <para>
    /// <b>These databases are named <c>tms_test_*</c> and dropped on dispose.</b> The
    /// development database, <c>tms_local</c>, is never opened by this harness.
    /// </para>
    /// </remarks>
    public sealed class ServiceHarness : IDisposable
    {
        /// <summary>The LocalDB instance the throwaway databases are created on.</summary>
        private const string Server = @"(localdb)\MSSQLLocalDB";

        private readonly string _databaseName;
        private readonly FakeCouncilContext _councilContext = new();
        private readonly FakeTenantContext _tenantContext = new(TenantId);
        private bool _disposed;

        /// <summary>The tenant every row in this harness belongs to.</summary>
        public static readonly Guid TenantId = Guid.Parse("11111111-1111-1111-1111-111111111111");

        /// <summary>A municipality the councils can point at.</summary>
        public static readonly Guid MunicipalityId = Guid.Parse("22222222-2222-2222-2222-222222222222");

        /// <summary>Initializes the database, the context and the service under test.</summary>
        /// <param name="signedInUser">The user name the audit columns should record, or null.</param>
        public ServiceHarness(string signedInUser = "clerk@council.test")
        {
            _databaseName = $"tms_test_{Guid.NewGuid():N}";

            var options = new DbContextOptionsBuilder<ApplicationDbContext>()
                .UseSqlServer($"Server={Server};Database={_databaseName};Trusted_Connection=True;TrustServerCertificate=True")
                .Options;

            Context = new ApplicationDbContext(options, _tenantContext, _councilContext);
            Context.Database.EnsureCreated();

            var unitOfWork = new UnitOfWork(Context);
            var mapper = BuildMapper();
            var user = new FakeCurrentUser(signedInUser);

            Service = new TraditionalCouncilService(
                unitOfWork,
                NullLogger<TraditionalCouncilService>.Instance,
                mapper,
                user);

            Villages = new VillageService(
                unitOfWork,
                NullLogger<VillageService>.Instance,
                mapper,
                user);

            Residents = new CommunityMembersService(
                unitOfWork,
                NullLogger<CommunityMembersService>.Instance,
                mapper,
                user);

            // Takes the council context, because whether a provider is shared between
            // councils is a decision a confined user may not make.
            Providers = new ServiceProviderService(
                unitOfWork,
                NullLogger<ServiceProviderService>.Instance,
                mapper,
                user,
                _councilContext);

            // Module 05. None of the three takes the council context: all three derive their
            // council from a row that already has one - an event's and a school's from their
            // village, an initiate's from the resident - so there is no sharing decision for a
            // confined user to be kept out of, and RefuseCouncilEscape is the whole guard.
            Events = new CulturalEventService(
                unitOfWork,
                NullLogger<CulturalEventService>.Instance,
                mapper,
                user);

            // The ceremonies list is the exception to the note above: it is not derived from
            // anything, so whose a new ceremony is has to be decided, and the council context
            // is how the service decides it - a confined clerk's addition is their council's,
            // an administrator's is every council's.
            Ceremonies = new CulturalCeremonyTypeService(
                unitOfWork,
                NullLogger<CulturalCeremonyTypeService>.Instance,
                user,
                _councilContext);

            Schools = new InitiationSchoolService(
                unitOfWork,
                NullLogger<InitiationSchoolService>.Instance,
                mapper,
                user);

            Initiates = new CircumcisionInitiateService(
                unitOfWork,
                NullLogger<CircumcisionInitiateService>.Instance,
                mapper,
                user);

            Municipalities = new MunicipalityService(
                unitOfWork,
                NullLogger<MunicipalityService>.Instance,
                mapper,
                user);

            Wards = new WardService(
                unitOfWork,
                NullLogger<WardService>.Instance,
                mapper,
                user);

            Councillors = new CouncillorService(
                unitOfWork,
                NullLogger<CouncillorService>.Instance,
                mapper,
                user);

            Chiefs = new ChiefService(
                unitOfWork,
                NullLogger<ChiefService>.Instance,
                mapper,
                user);

            CouncilWards = new CouncilMunicipalWardService(
                unitOfWork,
                NullLogger<CouncilMunicipalWardService>.Instance,
                user);

            // Phase G. The cache is counted rather than stubbed into silence: whether a role
            // change invalidates it is the difference between a grant taking effect now and
            // taking effect in up to a minute, and that is a thing to assert, not assume.
            PermissionCache = new CountingPermissionCache();

            // Takes the cache because requirement 52's withdrawal has to bite at once: a
            // membership that ends while the grants it earned stay cached for a minute is a
            // departed member still acting for the council.
            CouncilMembers = new TraditionalCouncilMembersService(
                unitOfWork,
                NullLogger<TraditionalCouncilMembersService>.Instance,
                user,
                _councilContext,
                PermissionCache);

            Headsmen = new HeadsmenService(
                unitOfWork,
                NullLogger<HeadsmenService>.Instance,
                mapper,
                user);

            Positions = new CouncilPositionService(
                unitOfWork,
                NullLogger<CouncilPositionService>.Instance,
                user);

            UserRoles = new UserRoleService(
                unitOfWork,
                NullLogger<UserRoleService>.Instance,
                PermissionCache);

            // Phase F. Takes the council context, because a confined clerk may not establish
            // a committee on another council's behalf.
            Committees = new CouncilCommitteeService(
                unitOfWork,
                NullLogger<CouncilCommitteeService>.Instance,
                user,
                _councilContext);

            Compliance = new CouncilComplianceService(
                unitOfWork,
                NullLogger<CouncilComplianceService>.Instance,
                user,
                _councilContext);

            // Phase H. Only the council assignment is exercised through this, and that path
            // touches neither the mapper's configuration nor licensing - but the constructor
            // insists on both, so a stub licence service stands in rather than the suite
            // growing a dependency on the real one.
            Accounts = new UserAccountService(
                unitOfWork,
                NullLogger<UserAccountService>.Instance,
                mapper,
                new StubProductKeyService(),
                _tenantContext,
                _councilContext);

            // Phase G, requirements 29, 30, 31 and 32. It owns no permission mechanics of its
            // own, so it is given the two services that do - the grant table's and the
            // account's - and the real ones rather than stubs, because what is being asserted
            // is that a membership, an account and a council agree.
            MemberAccess = new CouncilMemberAccountService(
                unitOfWork,
                NullLogger<CouncilMemberAccountService>.Instance,
                user,
                UserRoles,
                Accounts,
                _tenantContext);
        }

        /// <summary>
        /// Gets the member access service. Phase G, requirements 29, 30, 31 and 32.
        /// </summary>
        public ICouncilMemberAccountService MemberAccess { get; }

        /// <summary>Gets the user account service. Phase H uses it to confine an account.</summary>
        public IUserAccountService Accounts { get; }

        /// <summary>Gets the council position and responsibility service.</summary>
        public ICouncilPositionService Positions { get; }

        /// <summary>Gets the user role service. Phase G, requirements 30 and 52.</summary>
        public IUserRoleService UserRoles { get; }

        /// <summary>Gets the permission cache, which counts its own invalidations.</summary>
        public CountingPermissionCache PermissionCache { get; }

        /// <summary>Gets the committee service. Phase F, requirements 22 and 23.</summary>
        public ICouncilCommitteeService Committees { get; }

        /// <summary>Gets the composition requirements and compliance service. Requirement 67.</summary>
        public ICouncilComplianceService Compliance { get; }

        /// <summary>Gets the senior traditional leader service.</summary>
        public IChiefService Chiefs { get; }

        /// <summary>Gets the headman service under test.</summary>
        public IHeadsmenService Headsmen { get; }

        /// <summary>Gets the traditional council membership service.</summary>
        public ITraditionalCouncilMembersService CouncilMembers { get; }

        /// <summary>Gets the councillor service.</summary>
        public ICouncillorService Councillors { get; }

        /// <summary>Gets the service for the municipal wards a council declares.</summary>
        public ICouncilMunicipalWardService CouncilWards { get; }

        /// <summary>
        /// Closes a record by clearing <c>IsActive</c>, as a status change would.
        /// </summary>
        /// <typeparam name="TEntity">The entity type.</typeparam>
        /// <param name="id">The record's identifier.</param>
        /// <remarks>
        /// Clears the change tracker first. The service that created the row is using this
        /// same context, so the row is already tracked, and attaching a second instance with
        /// the same key throws - which is a test-harness problem, not a product one.
        /// </remarks>
        public void GivenTheRecordIsClosed<TEntity>(Guid id)
            where TEntity : class, Domain.Entities.Common.IEntity
        {
            Context.ChangeTracker.Clear();

            var entity = Context.Set<TEntity>().Find(id);

            entity.IsActive = false;

            Context.SaveChanges();
            Context.ChangeTracker.Clear();
        }

        /// <summary>
        /// Opens a second context on the same database with no council context supplied at
        /// all, which is how the EF design-time tooling and the migrations construct one.
        /// </summary>
        /// <returns>A context the caller disposes.</returns>
        /// <remarks>
        /// Not the same as <see cref="Unconfine"/>, which supplies a context that reports no
        /// council. This supplies none, and the distinction is the whole point: if the absent
        /// case were treated as "confined to nothing in particular" it would compare every row
        /// against an empty council, match none, and migrations would run against what looks
        /// like an empty database. A mutation of that default survived until this existed.
        /// </remarks>
        public ApplicationDbContext OpenContextWithoutCouncilContext()
        {
            var options = new DbContextOptionsBuilder<ApplicationDbContext>()
                .UseSqlServer($"Server={Server};Database={_databaseName};Trusted_Connection=True;TrustServerCertificate=True")
                .Options;

            return new ApplicationDbContext(options, new FakeTenantContext(TenantId));
        }

        /// <summary>
        /// Gets the service provider service - the people and businesses offering services.
        /// </summary>
        /// <remarks>
        /// Its read paths map, so they return nothing here: the AutoMapper profiles live in
        /// ForekBase.Web, which this project does not reference, and a service that maps
        /// inside a try returns empty from its own catch. The write paths are what these
        /// tests exercise, and the register is checked over HTTP instead.
        /// </remarks>
        public IServiceProviderService Providers { get; }

        /// <summary>Gets the cultural events register.</summary>
        public ICulturalEventService Events { get; }

        /// <summary>
        /// Gets the ceremonies a council holds - the list that replaced the enum.
        /// </summary>
        /// <remarks>
        /// Its read paths project rather than map, so unlike the other three registers they
        /// can be asserted here: the AutoMapper profiles live in ForekBase.Web, which this
        /// project does not reference.
        /// </remarks>
        public ICulturalCeremonyTypeService Ceremonies { get; }

        /// <summary>Gets the initiation schools register.</summary>
        public IInitiationSchoolService Schools { get; }

        /// <summary>Gets the circumcision initiates register.</summary>
        public ICircumcisionInitiateService Initiates { get; }

        /// <summary>Gets the municipality service.</summary>
        public IMunicipalityService Municipalities { get; }

        /// <summary>Gets the ward service.</summary>
        public IWardService Wards { get; }

        /// <summary>Gets the context, for arranging rows and asserting on them directly.</summary>
        public ApplicationDbContext Context { get; }

        /// <summary>Gets the traditional council service.</summary>
        public ITraditionalCouncilService Service { get; }

        /// <summary>Gets the community member service - the residents' register.</summary>
        public ICommunityMembersService Residents { get; }

        /// <summary>Gets the village service.</summary>
        public IVillageService Villages { get; }

        /// <summary>
        /// Adds a traditional council for villages to hang off.
        /// </summary>
        /// <param name="id">The council's identifier.</param>
        /// <param name="name">The council's name.</param>
        /// <param name="chiefId">
        /// The chief leading it, or null for a council whose leadership position is vacant.
        /// Guid.Empty is treated as vacant: the column became nullable in Chief Phase C and
        /// the foreign key is enforced, so an empty identifier is not a chief that exists.
        /// </param>
        /// <param name="province">The province it is in, which villages read from it.</param>
        /// <returns>The council's identifier.</returns>
        public Guid GivenACouncil(Guid id, string name, Guid? chiefId = null, eProvince province = eProvince.FreeState)
        {
            Context.Add(new Domain.Entities.TraditionalCouncil
            {
                Id = id,
                Name = name,
                ReferenceNumber = $"TC-{name}",
                ChiefId = chiefId == Guid.Empty ? null : chiefId,
                MunicipalityId = MunicipalityId,
                Province = province,
                Region = "Thabo Mofutsanyana",
            });

            Context.SaveChanges();

            return id;
        }

        /// <summary>
        /// Makes sure the harness tenant exists as a row.
        /// </summary>
        /// <remarks>
        /// Every other entity carries the tenant as a shadow column with no foreign key behind
        /// it, so a fixture can invent one freely; <c>UserAccount</c> carries a real
        /// <c>TenantId</c> with a real constraint, and creating an account for a tenant that
        /// was never created fails on it. Phase G needs this on its own as well as through
        /// <see cref="GivenAnAccount"/>, because requirement 29 creates the account through the
        /// account service rather than writing the row.
        /// </remarks>
        public void GivenATenant()
        {
            if (Context.Tenants.Any(t => t.Id == TenantId))
            {
                return;
            }

            Context.Add(new Domain.Entities.Tenant
            {
                Id = TenantId,
                Name = "Harness Tenant",
            });

            Context.SaveChanges();
            Context.ChangeTracker.Clear();
        }

        /// <summary>
        /// Adds a user account, so the council assignment has something to confine.
        /// </summary>
        /// <param name="id">The account's identifier.</param>
        /// <param name="username">The account's username, which is its email address.</param>
        /// <param name="councilId">The council it starts confined to, or null for unconfined.</param>
        /// <returns>The account's identifier.</returns>
        /// <remarks>
        /// The password is a fixed string and never hashed: nothing here signs in, and a hash
        /// in a fixture only invites somebody to treat it as a credential. <c>UserAccount</c> is
        /// exempt from tenant isolation and carries a real <c>TenantId</c>, so this sets it
        /// explicitly rather than relying on the stamping that covers every other entity.
        /// </remarks>
        public Guid GivenAnAccount(Guid id, string username, Guid? councilId = null)
        {
            GivenATenant();

            Context.Add(new Domain.Entities.Authentication.UserAccount
            {
                Id = id,
                Name = "Clerk",
                LastName = "Account",
                Username = username,
                Password = "not-a-credential",
                TenantId = TenantId,
                TraditionalCouncilId = councilId,
                Role = eRole.Admin,
            });

            Context.SaveChanges();
            Context.ChangeTracker.Clear();

            return id;
        }

        /// <summary>
        /// Adds a headman, so a village can be created with a jurisdiction.
        /// </summary>
        /// <param name="id">The headman's identifier.</param>
        /// <param name="name">The headman's name.</param>
        /// <param name="chiefId">
        /// The chief the headman serves under. Required: Headsman carries a non-nullable
        /// ChiefId with a foreign key behind it.
        /// </param>
        /// <returns>The headman's identifier.</returns>
        /// <param name="status">
        /// The headman's standing. Defaults to Active. <c>IsActive</c> is derived from it
        /// rather than passed in, because the two disagreeing is the defect the headman
        /// standing tests exist to catch - a fixture that could set them independently
        /// would let a test assert against a state the service can no longer produce.
        /// </param>
        /// <param name="idNumber">The headman's identification number, where one matters.</param>
        public Guid GivenAHeadman(
            Guid id,
            string name,
            Guid chiefId,
            eAppointmentStatus status = eAppointmentStatus.Active,
            string idNumber = null)
        {
            var ended = status is eAppointmentStatus.Resigned
                or eAppointmentStatus.Retired
                or eAppointmentStatus.Deceased
                or eAppointmentStatus.Dismissed
                or eAppointmentStatus.TermExpired;

            Context.Add(new Headsman
            {
                Id = id,
                FullName = name,
                LastName = name,
                ChiefId = chiefId,
                IDNumber = idNumber,
                AppointedDate = new DateTime(2019, 4, 1),
                AppointmentStatus = status,
                IsActive = !ended,
            });

            Context.SaveChanges();

            return id;
        }

        /// <summary>Reads a village back from the database, untracked.</summary>
        /// <param name="name">The village's name.</param>
        /// <returns>The stored village.</returns>
        public Domain.Entities.Village ReloadVillage(string name)
            => Context.Villages.AsNoTracking().Single(v => v.Name == name);

        /// <summary>
        /// Adds a village under a traditional council, for the jurisdiction tests.
        /// </summary>
        /// <param name="id">The village's identifier.</param>
        /// <param name="name">The village's name.</param>
        /// <param name="councilId">The council it falls under.</param>
        /// <returns>The village's identifier.</returns>
        /// <remarks>
        /// Arranged on the context rather than through <see cref="Villages"/>: these tests
        /// are about reading the jurisdiction chain, and the village service's own rules are
        /// covered by the village tests.
        /// </remarks>
        /// <summary>
        /// Marks a village inactive, as a council does when a village stops being one of its
        /// own areas while the people living there stay where they are.
        /// </summary>
        /// <param name="villageId">The village.</param>
        public void GivenTheVillageIsInactive(Guid villageId)
        {
            var village = Context.Set<Domain.Entities.Village>().First(v => v.Id == villageId);

            village.IsActive = false;

            Context.SaveChanges();
            Context.ChangeTracker.Clear();
        }

        /// <summary>
        /// Adds a kind of ceremony an event can be registered under.
        /// </summary>
        /// <param name="id">The ceremony's identifier.</param>
        /// <param name="name">The ceremony's name.</param>
        /// <param name="councilId">
        /// The council it belongs to, or <see langword="null"/> for one shared with every
        /// council - which is what the standard list is.
        /// </param>
        /// <param name="isActive">Whether it is still offered on the event form.</param>
        /// <param name="isSystem">
        /// Whether it came from the standard list, which is what makes it un-removable.
        /// </param>
        /// <returns>The ceremony's identifier.</returns>
        /// <remarks>
        /// An event's ceremony used to be an enum member, so a test could name one with a
        /// constant and nothing had to exist. It is a row now, and one has to be arranged -
        /// which is the point: a council that lists no ceremony can register no event, and the
        /// tests say so.
        /// </remarks>
        public Guid GivenACeremonyType(
            Guid id,
            string name,
            Guid? councilId = null,
            bool isActive = true,
            bool isSystem = false)
        {
            Context.Add(new Domain.Entities.Events.CulturalCeremonyType
            {
                Id = id,
                Name = name,
                DisplayOrder = 10,
                IsSystem = isSystem,
                TraditionalCouncilId = councilId,
                IsActive = isActive,
            });

            Context.SaveChanges();
            Context.ChangeTracker.Clear();

            return id;
        }

        /// <summary>
        /// Retires a ceremony, or puts it back, without going through the service.
        /// </summary>
        /// <param name="id">The ceremony.</param>
        /// <param name="isActive">Whether it is offered on the event form.</param>
        /// <remarks>
        /// For arranging the state a test needs rather than for exercising the operation that
        /// reaches it: an event registered while a ceremony was in use, and the ceremony
        /// retired afterwards, is a history no single call can produce.
        /// </remarks>
        public void GivenACeremonyStanding(Guid id, bool isActive)
        {
            var ceremony = Context.Set<Domain.Entities.Events.CulturalCeremonyType>()
                .IgnoreQueryFilters()
                .First(c => c.Id == id);

            ceremony.IsActive = isActive;

            Context.SaveChanges();
            Context.ChangeTracker.Clear();
        }

        public Guid GivenAVillage(Guid id, string name, Guid councilId)
        {
            Context.Add(new Domain.Entities.Village
            {
                Id = id,
                Name = name,
                TraditionalCouncilId = councilId,
                IsActive = true,
            });

            Context.SaveChanges();
            Context.ChangeTracker.Clear();

            return id;
        }

        /// <summary>
        /// Adds a registered community member, with the graph their record requires.
        /// </summary>
        /// <param name="id">The member's identifier.</param>
        /// <param name="firstName">The member's given name.</param>
        /// <param name="surname">The member's surname.</param>
        /// <param name="idNumber">The member's South African identification number.</param>
        /// <param name="villageId">The village they live in.</param>
        /// <returns>The member's identifier.</returns>
        /// <remarks>
        /// <c>CommunityMember</c> has five required relationships - contact details, a
        /// qualification, an address, a ward and a village - so appointing "an existing
        /// community member" cannot be arranged in one row. Built here once rather than in
        /// every test.
        /// </remarks>
        public Guid GivenACommunityMember(
            Guid id,
            string firstName,
            string surname,
            string idNumber,
            Guid villageId,
            eGender gender = eGender.Male,
            bool isDisabled = false,
            eSouthAfricanRace race = default,
            DateTime? dateOfBirth = null,
            int yearOfDwellership = 2000)
        {
            var wardId = Guid.NewGuid();
            var contactId = Guid.NewGuid();
            var qualificationId = Guid.NewGuid();
            var addressId = Guid.NewGuid();

            // A ward is identified by its number, unique within its municipality, so each
            // resident the harness builds gets the next free one.
            Context.Add(new Domain.Entities.Ward
            {
                Id = wardId,
                Number = Context.Set<Domain.Entities.Ward>().Count() + 500,
                Description = $"Ward for {firstName}",
                MunicipalityId = MunicipalityId,
            });

            Context.Add(new Domain.Entities.ContactDetails
            {
                Id = contactId,
                PrimaryCellphoneNumber = "0820000000",
                Email = $"{firstName.ToLowerInvariant()}@residents.test",
            });

            Context.Add(new Domain.Entities.Qualification
            {
                Id = qualificationId,
                Name = $"Qualification for {firstName}",
            });

            Context.Add(new Domain.Entities.Address
            {
                Id = addressId,
                StreetLine = "1 Main Road",
                city = "Phuthaditjhaba",
                Province = eProvince.FreeState,
                PostalCode = 9866,
                AddressType = eAddressType.Residential,
            });

            Context.SaveChanges();

            Context.Add(new Domain.Entities.CommunityMember
            {
                Id = id,
                Name = $"{firstName} {surname}",
                FullName = firstName,
                LastName = surname,
                IDNumber = idNumber,
                Title = eTitle.Mr,
                Gender = gender,
                IsDisabled = isDisabled,
                Race = race,
                ContactDetailsId = contactId,
                QualificationId = qualificationId,
                AddressId = addressId,
                WardId = wardId,
                VillageId = villageId,
                DateOfBirth = dateOfBirth ?? new DateTime(1980, 1, 1),
                YearOfDwellership = yearOfDwellership,
            });

            Context.SaveChanges();
            Context.ChangeTracker.Clear();

            return id;
        }

        /// <summary>
        /// Seeds the seven standard council positions, as the migration and the startup
        /// seeder do.
        /// </summary>
        /// <returns>The positions by their enum member, for a test that needs one by name.</returns>
        /// <remarks>
        /// The harness builds its database with <c>EnsureCreated</c> rather than by migrating,
        /// so nothing seeds these. They are read from <see cref="CouncilPositionRules"/>, the
        /// same list the migration and the seeder work from, which is what keeps the three in
        /// step.
        /// </remarks>
        public Dictionary<eTraditionalCouncilMemberPosition, Guid> GivenTheCouncilPositions()
        {
            var map = new Dictionary<eTraditionalCouncilMemberPosition, Guid>();

            foreach (var (position, name, order) in CouncilPositionRules.SeededPositions)
            {
                var id = Guid.NewGuid();

                Context.Add(new CouncilPosition
                {
                    Id = id,
                    Name = name,
                    IsSingleOccupant = position.IsSingleOccupant(),
                    DisplayOrder = order,
                    IsSystem = true,
                    LegacyOrdinal = (int)position,
                    IsActive = true,
                });

                map[position] = id;
            }

            Context.SaveChanges();
            Context.ChangeTracker.Clear();

            return map;
        }

        /// <summary>Adds a council position a council created for itself.</summary>
        /// <param name="name">The position's name.</param>
        /// <param name="isSingleOccupant">Whether only one member may hold it.</param>
        /// <returns>The position's identifier.</returns>
        /// <remarks>
        /// No legacy ordinal, because requirement 9 positions have no enum member - which is
        /// the whole reason they can only be held as additional positions.
        /// </remarks>
        public Guid GivenACouncilPosition(string name, bool isSingleOccupant = false)
        {
            var id = Guid.NewGuid();

            Context.Add(new CouncilPosition
            {
                Id = id,
                Name = name,
                IsSingleOccupant = isSingleOccupant,
                DisplayOrder = 500,
                IsSystem = false,
                LegacyOrdinal = null,
                IsActive = true,
            });

            Context.SaveChanges();
            Context.ChangeTracker.Clear();

            return id;
        }

        /// <summary>Reads a member's position holdings as they are stored.</summary>
        /// <param name="memberId">The membership.</param>
        /// <returns>The holdings, oldest first.</returns>
        public List<CouncilMemberPosition> ReloadHoldings(Guid memberId)
        {
            Context.ChangeTracker.Clear();

            return Context.Set<CouncilMemberPosition>()
                .Where(h => h.TraditionalCouncilMemberId == memberId)
                .OrderBy(h => h.HeldFrom)
                .ThenBy(h => h.CreatedOn)
                .ToList();
        }

        /// <summary>
        /// Reloads a council membership from the database, bypassing the change tracker.
        /// </summary>
        /// <param name="id">The membership's identifier.</param>
        /// <returns>The membership as it is stored.</returns>
        public Domain.Entities.TraditionalCouncilMembers ReloadMember(Guid id)
        {
            Context.ChangeTracker.Clear();

            return Context.Set<Domain.Entities.TraditionalCouncilMembers>()
                .Single(m => m.Id == id);
        }

        /// <summary>
        /// Adds a section or traditional ward to a village.
        /// </summary>
        /// <param name="id">The section's identifier.</param>
        /// <param name="villageId">The village it divides.</param>
        /// <param name="name">The section's name.</param>
        /// <param name="sectionType">Whether it is a plain section or a traditional ward.</param>
        /// <returns>The section's identifier.</returns>
        public Guid GivenASection(
            Guid id,
            Guid villageId,
            string name,
            eVillageSectionType sectionType = eVillageSectionType.Section)
        {
            Context.Add(new VillageSection
            {
                Id = id,
                VillageId = villageId,
                SectionName = name,
                Name = name,
                SectionType = sectionType,
                IsActive = true,
            });

            Context.SaveChanges();
            Context.ChangeTracker.Clear();

            return id;
        }

        /// <summary>
        /// Gives a headman a jurisdiction over a village, or over one section of it.
        /// </summary>
        /// <param name="headsmanId">The headman.</param>
        /// <param name="villageId">The village.</param>
        /// <param name="villageSectionId">The section, where the jurisdiction is narrower.</param>
        /// <returns>The jurisdiction's identifier.</returns>
        public Guid GivenAHeadmanJurisdiction(Guid headsmanId, Guid villageId, Guid? villageSectionId = null)
        {
            var id = Guid.NewGuid();

            Context.Add(new HeadmanJurisdiction
            {
                Id = id,
                HeadsmanId = headsmanId,
                VillageId = villageId,
                VillageSectionId = villageSectionId,
                Name = "Jurisdiction",
                IsActive = true,
            });

            Context.SaveChanges();
            Context.ChangeTracker.Clear();

            return id;
        }

        /// <summary>Reads a council back from the database, untracked, by identifier.</summary>
        /// <param name="id">The council's identifier.</param>
        /// <returns>The stored council.</returns>
        public Domain.Entities.TraditionalCouncil ReloadCouncil(Guid id)
            => Context.TraditionalCouncil.AsNoTracking().Single(c => c.Id == id);

        /// <summary>
        /// Adds a chief, so a council has someone to be led by.
        /// </summary>
        /// <param name="id">The chief's identifier.</param>
        /// <param name="name">The chief's name.</param>
        /// <returns>The chief's identifier, for convenience.</returns>
        public Guid GivenAChief(Guid id, string name)
        {
            Context.Add(new Chief
            {
                Id = id,
                Name = name,
                FullName = name,
                LastName = name,
                InstalledDate = new DateTime(2015, 3, 1),
                Title = eTitle.Chief,
            });

            Context.SaveChanges();

            return id;
        }

        /// <summary>Adds the municipality every council in these tests points at.</summary>
        public void GivenAMunicipality()
        {
            Context.Add(new Municipality
            {
                Id = MunicipalityId,
                Name = "Maluti-a-Phofung",
                Code = "FS194",
            });

            Context.SaveChanges();
        }

        /// <summary>
        /// Adds a ward to a municipality.
        /// </summary>
        /// <param name="id">The ward's identifier.</param>
        /// <param name="number">The ward number.</param>
        /// <param name="municipalityId">The municipality it belongs to.</param>
        /// <returns>The ward's identifier.</returns>
        public Guid GivenAWard(Guid id, int number, Guid municipalityId)
        {
            Context.Add(new Ward
            {
                Id = id,
                Number = number,
                Description = $"Ward {number}",
                MunicipalityId = municipalityId,
            });

            Context.SaveChanges();

            return id;
        }

        /// <summary>Adds a Traditional Council Office to a council.</summary>
        /// <param name="id">The office's identifier.</param>
        /// <param name="councilId">The council it belongs to.</param>
        /// <param name="name">The office's name.</param>
        /// <returns>The office's identifier.</returns>
        /// <remarks>Requirement 25.</remarks>
        public Guid GivenAnOffice(Guid id, Guid councilId, string name)
        {
            Context.Add(new TraditionalCouncilOffice
            {
                Id = id,
                TraditionalCouncilId = councilId,
                Name = name,
                IsActive = true,
            });

            Context.SaveChanges();
            Context.ChangeTracker.Clear();

            return id;
        }

        /// <summary>Reads a council back from the database, untracked.</summary>
        /// <param name="name">The council's name.</param>
        /// <returns>The stored council, or null.</returns>
        public Domain.Entities.TraditionalCouncil Reload(string name)
            => Context.TraditionalCouncil.AsNoTracking().Single(c => c.Name == name);

        /// <inheritdoc />
        /// <remarks>
        /// Drops the throwaway database. Named explicitly in the log line below so that if a
        /// run is killed mid-test and leaves one behind, it is obvious what it was and that
        /// it is safe to remove.
        /// </remarks>
        public void Dispose()
        {
            // Idempotent: a test that disposes explicitly as well as through `using` would
            // otherwise reach a disposed context here and fail in teardown rather than on
            // the thing it was testing.
            if (_disposed)
            {
                return;
            }

            _disposed = true;

            try
            {
                Context.Database.EnsureDeleted();
            }
            finally
            {
                Context.Dispose();
            }
        }

        /// <summary>
        /// The one mapping the service uses on its read paths.
        /// </summary>
        private static IMapper BuildMapper()
            => new MapperConfiguration(cfg =>
            {
                cfg.CreateMap<Domain.Entities.TraditionalCouncil, Domain.Entities.ViewModels.TradCouncil.TraditionalCouncilViewModel>()
                    .ForMember(d => d.LogoFile, o => o.Ignore())
                    .ForMember(d => d.PostalCode, o => o.Ignore())
                    .ForMember(d => d.StreetLine, o => o.Ignore())
                    .ForMember(d => d.PhoneNumber, o => o.Ignore())
                    .ForMember(d => d.Email, o => o.Ignore());

                // The same two village maps the application registers, so the tests exercise
                // the real shapes rather than ones invented here.
                // The same ignores the application registers for the chief map: the view
                // model carries a TribalAuthorityId and a TraditionalCouncil that the
                // entity has no counterpart for.
                cfg.CreateMap<Chief, Domain.Entities.ViewModels.ChiefViewModel>()
                    .ForMember(d => d.TribalAuthorityId, o => o.Ignore())
                    .ForMember(d => d.TraditionalCouncil, o => o.Ignore());

                // The account map, exactly as the application registers it in
                // MappingProfiles. Without it the account read path returns null from inside
                // its own catch, which looks like a missing row rather than a missing map.
                cfg.CreateMap<Domain.Entities.ViewModels.Authentication.UserAccountViewModel, Domain.Entities.Authentication.UserAccount>()
                    .ReverseMap();

                cfg.CreateMap<Domain.Entities.Village, Domain.Entities.ViewModels.Village.VillageViewModel>();
                cfg.CreateMap<Domain.Entities.ViewModels.Village.CreateVillageViewModel, Domain.Entities.Village>();
            })
            .CreateMapper();

        /// <summary>
        /// Confines everything that follows to one council, as a signed-in clerk with a
        /// <c>councilId</c> claim is confined.
        /// </summary>
        /// <param name="councilId">The council to confine to.</param>
        /// <remarks>
        /// Separate from the constructor because a test has to seed both councils' records
        /// before it can show that one of them becomes unreachable, and seeding runs as an
        /// administrator would. The context reads this on every query and every save, so the
        /// switch takes effect immediately and no new context is needed.
        /// </remarks>
        public void ConfineTo(Guid councilId) => _councilContext.CouncilId = councilId;

        /// <summary>
        /// Lifts the confinement, leaving the harness acting as an unconfined administrator.
        /// </summary>
        public void Unconfine() => _councilContext.CouncilId = null;

        /// <summary>
        /// Suppresses council filtering until the handle is disposed, as seeding and the
        /// migrations do.
        /// </summary>
        public IDisposable SuppressCouncilFiltering() => _councilContext.SuppressFilter();

        /// <summary>
        /// Suppresses tenant filtering until the handle is disposed, as sign-in does when it
        /// has to find a user before any tenant is known.
        /// </summary>
        public IDisposable SuppressTenantFiltering() => _tenantContext.SuppressFilter();

        /// <summary>
        /// Stands in for the licence service, which the account service's constructor requires
        /// and the council assignment never calls.
        /// </summary>
        /// <remarks>
        /// Every member throws rather than returning a plausible-looking nothing. A stub that
        /// quietly answers "no licence" would let a test pass through a licensing path without
        /// anybody noticing it had been exercised at all; this way, the first test that reaches
        /// one fails and says so.
        /// </remarks>
        /// <summary>
        /// A permission cache that counts the times it was told to invalidate.
        /// </summary>
        /// <remarks>
        /// Not a silent stub. The invalidation in <c>ReplaceUserRolesAsync</c> was commented
        /// out, the cache keys a user's grants on a generation only that call bumps behind a
        /// sixty-second expiry, and the symptom was a role grant that appeared to need a
        /// restart. A stub that accepted the call and did nothing would let that regress
        /// without a word, so the count is here to be asserted on. The members the
        /// authorization pipeline uses throw, because no test should be reaching them through
        /// this.
        /// </remarks>
        public sealed class CountingPermissionCache : IPermissionCache
        {
            /// <summary>Gets how many times the cache has been invalidated.</summary>
            public int Invalidations { get; private set; }

            /// <inheritdoc />
            public void Invalidate() => Invalidations++;

            /// <inheritdoc />
            public Task EnsureInitializedAsync() => Task.CompletedTask;

            /// <inheritdoc />
            public Task<bool> AuthorizeAsync(HttpContext httpContext)
                => throw new NotSupportedException(
                    "The harness does not authorize requests; it exercises services directly.");

            /// <inheritdoc />
            public void OnReload(Action callback)
            {
                // Nothing reloads in a test.
            }
        }

        private sealed class StubProductKeyService : IProductKeyService
        {
            public Task<ProductKeyActivationResult> ActivateWithResultAsync(string key, Guid tenantId, string user)
                => throw new NotSupportedException(NotUsed);

            public Task<ProductKey> GetActiveAsync() => throw new NotSupportedException(NotUsed);

            public Task<bool> HasValidActiveAsync() => throw new NotSupportedException(NotUsed);

            public Task<ProductKey> FindByKeyAsync(string key) => throw new NotSupportedException(NotUsed);

            public Task<(bool Success, string Error, ProductKey Entity)> ActivateAsync(string key, Guid tenantId, string user)
                => throw new NotSupportedException(NotUsed);

            public Task<ProductKey> GenerateAsync(Guid tenantId, int durationInDays, decimal price, string user)
                => throw new NotSupportedException(NotUsed);

            public Task RevokeAsync(Guid id, string user) => throw new NotSupportedException(NotUsed);

            public Task<IEnumerable<ProductKey>> GetTenantKeysAsync(Guid tenantId)
                => throw new NotSupportedException(NotUsed);

            public Task ExpireIfNeededAsync() => throw new NotSupportedException(NotUsed);

            public Task<bool> HasValidActiveAsync(Guid tenantId) => throw new NotSupportedException(NotUsed);

            /// <summary>Answers that the tenant is licensed, with room for the seat.</summary>
            /// <param name="tenantId">The tenant, which this stub does not look at.</param>
            /// <param name="projectedUserCount">The seats wanted, which it always has.</param>
            /// <returns>A valid licence.</returns>
            /// <remarks>
            /// The one licensing path the suite genuinely reaches. Phase G's requirement 29
            /// creates a member's account through the account service, which checks the
            /// licensed-seat count before activating it - correctly, since a member's login is
            /// a seat. Whether an over-subscribed tenant gets an inactive account is the
            /// account service's own behaviour and has its own place to be tested; what the
            /// council member tests are about is the membership, the account and the grants,
            /// so this answers yes rather than making every one of them a licensing test.
            /// </remarks>
            public Task<LicenseValidationResult> ValidateTenantLicenseAsync(Guid tenantId, int projectedUserCount = 0)
                => Task.FromResult(new LicenseValidationResult(
                    IsValid: true,
                    Error: null,
                    ActiveKey: null,
                    ActiveUserCount: 0,
                    MaxAllowedUsers: int.MaxValue));

            private const string NotUsed =
                "The test harness's licence service is a stub. A test reached a licensing path, " +
                "which means it needs the real service rather than this.";
        }

        /// <summary>Supplies a fixed tenant, as the request-scoped one would.</summary>
        /// <remarks>
        /// Suppression is counted, as the request-scoped one is. It was a no-op, which meant
        /// a test could not tell apart "the tenant filter was lifted" from "the tenant filter
        /// never applied" — and Phase H needs exactly that distinction to show that lifting
        /// the tenant filter leaves a council confinement standing.
        /// </remarks>
        private sealed class FakeTenantContext : ITenantContext
        {
            private readonly Guid _tenantId;
            private int _suppressionDepth;

            public FakeTenantContext(Guid tenantId) => _tenantId = tenantId;

            public Guid? CurrentTenantId => _tenantId;

            public bool IsFilterSuppressed => _suppressionDepth > 0;

            public IDisposable SuppressFilter()
            {
                _suppressionDepth++;
                return new Handle(this);
            }

            private sealed class Handle : IDisposable
            {
                private readonly FakeTenantContext _owner;
                private bool _disposed;

                public Handle(FakeTenantContext owner) => _owner = owner;

                public void Dispose()
                {
                    if (_disposed)
                    {
                        return;
                    }

                    _disposed = true;

                    if (_owner._suppressionDepth > 0)
                    {
                        _owner._suppressionDepth--;
                    }
                }
            }
        }

        /// <summary>
        /// Supplies the council a confined user is held to, and lets a test change it.
        /// </summary>
        /// <remarks>
        /// Suppression is real here, and counted as the request-scoped one is. It was a no-op
        /// at first, on the reasoning that a test suppressing its way past the confinement
        /// would be testing nothing — which was wrong twice over: it left the suppression
        /// path itself untested, and it left untested the claim that suppressing the tenant
        /// filter does not lift the council confinement. Two mutations survived on that, and
        /// both are now caught.
        /// </remarks>
        private sealed class FakeCouncilContext : ICouncilContext
        {
            private int _suppressionDepth;

            public Guid? CouncilId { get; set; }

            public Guid? CurrentCouncilId => CouncilId;

            public bool IsCouncilScoped => CouncilId != null;

            public bool IsFilterSuppressed => _suppressionDepth > 0;

            public IDisposable SuppressFilter()
            {
                _suppressionDepth++;
                return new Handle(this);
            }

            private sealed class Handle : IDisposable
            {
                private readonly FakeCouncilContext _owner;
                private bool _disposed;

                public Handle(FakeCouncilContext owner) => _owner = owner;

                public void Dispose()
                {
                    if (_disposed)
                    {
                        return;
                    }

                    _disposed = true;

                    if (_owner._suppressionDepth > 0)
                    {
                        _owner._suppressionDepth--;
                    }
                }
            }
        }

        /// <summary>Supplies a signed-in user name, or none.</summary>
        private sealed class FakeCurrentUser : ICurrentUserContext
        {
            private readonly string _name;

            public FakeCurrentUser(string name) => _name = name;

            public Guid GetUserId() => Guid.Empty;

            public ClaimsPrincipal Principal => _name == null
                ? new ClaimsPrincipal(new ClaimsIdentity())
                : new ClaimsPrincipal(new ClaimsIdentity(new[] { new Claim(ClaimTypes.Name, _name) }, "Test"));

            public bool IsAuthenticated => _name != null;
        }
    }
}
