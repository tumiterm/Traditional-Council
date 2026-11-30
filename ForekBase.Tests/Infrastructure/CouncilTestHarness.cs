// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Purpose:         Builds a real service over a real database for the council tests.

#region Usings
using AutoMapper;
using ForekBase.Application.Common.Interfaces;
using ForekBase.Application.Service.TradCouncil;
using ForekBase.Domain.Entities;
using ForekBase.Domain.Entities.Enums;
using ForekBase.Infrastructure.Data;
using ForekBase.Infrastructure.Repository;

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using System;

using System.Security.Claims;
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
    public sealed class CouncilTestHarness : IDisposable
    {
        /// <summary>The LocalDB instance the throwaway databases are created on.</summary>
        private const string Server = @"(localdb)\MSSQLLocalDB";

        private readonly string _databaseName;

        /// <summary>The tenant every row in this harness belongs to.</summary>
        public static readonly Guid TenantId = Guid.Parse("11111111-1111-1111-1111-111111111111");

        /// <summary>A municipality the councils can point at.</summary>
        public static readonly Guid MunicipalityId = Guid.Parse("22222222-2222-2222-2222-222222222222");

        /// <summary>Initializes the database, the context and the service under test.</summary>
        /// <param name="signedInUser">The user name the audit columns should record, or null.</param>
        public CouncilTestHarness(string signedInUser = "clerk@council.test")
        {
            _databaseName = $"tms_test_{Guid.NewGuid():N}";

            var options = new DbContextOptionsBuilder<ApplicationDbContext>()
                .UseSqlServer($"Server={Server};Database={_databaseName};Trusted_Connection=True;TrustServerCertificate=True")
                .Options;

            Context = new ApplicationDbContext(options, new FakeTenantContext(TenantId));
            Context.Database.EnsureCreated();

            Service = new TraditionalCouncilService(
                new UnitOfWork(Context),
                NullLogger<TraditionalCouncilService>.Instance,
                BuildMapper(),
                new FakeCurrentUser(signedInUser));
        }

        /// <summary>Gets the context, for arranging rows and asserting on them directly.</summary>
        public ApplicationDbContext Context { get; }

        /// <summary>Gets the service under test.</summary>
        public ITraditionalCouncilService Service { get; }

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
            Context.Add(new Municipality { Id = MunicipalityId, Name = "Maluti-a-Phofung" });
            Context.SaveChanges();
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
            => new MapperConfiguration(cfg => cfg.CreateMap<Domain.Entities.TraditionalCouncil, Domain.Entities.ViewModels.TradCouncil.TraditionalCouncilViewModel>()
                .ForMember(d => d.LogoFile, o => o.Ignore())
                .ForMember(d => d.PostalCode, o => o.Ignore())
                .ForMember(d => d.StreetLine, o => o.Ignore())
                .ForMember(d => d.PhoneNumber, o => o.Ignore())
                .ForMember(d => d.Email, o => o.Ignore()))
                .CreateMapper();

        /// <summary>Supplies a fixed tenant, as the request-scoped one would.</summary>
        private sealed class FakeTenantContext : ITenantContext
        {
            private readonly Guid _tenantId;

            public FakeTenantContext(Guid tenantId) => _tenantId = tenantId;

            public Guid? CurrentTenantId => _tenantId;

            public bool IsFilterSuppressed => false;

            public IDisposable SuppressFilter() => new NoOp();

            private sealed class NoOp : IDisposable
            {
                public void Dispose()
                {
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
