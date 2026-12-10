// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Created By:      IF Oliphant (on IFOliphantPC)
// Created Date:    01/01/2025 14:33 PM
// Purpose:         Defines the ApplicationDbContext Class

#region Usings
using ForekBase.Domain;
using ForekBase.Domain.Entities;
using ForekBase.Domain.Entities.Authentication;
using ForekBase.Domain.Entities.Enums;
using ForekBase.Domain.Entities.Events;
using ForekBase.Domain.Entities.Finance;
using ForekBase.Domain.Entities.Permissions;
using ForekBase.Domain.Entities.Trading;
using ForekBase.Application.Common.Interfaces;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
#endregion

namespace ForekBase.Infrastructure.Data
{
    public class ApplicationDbContext : DbContext, ITenantFilterSource, ICouncilFilterSource
    {
        private readonly ITenantContext _tenantContext;
        private readonly ICouncilContext _councilContext;

        /// <summary>
        /// Initializes a new instance of the <see cref="ApplicationDbContext"/> class.
        /// </summary>
        /// <param name="options">The context options.</param>
        /// <param name="tenantContext">
        /// Supplies the tenant whose rows this context may see. Optional so the EF design-time
        /// tooling and migrations can construct the context without a request in scope; when it
        /// is absent, tenant filtering is suppressed rather than matching nothing.
        /// </param>
        /// <param name="councilContext">
        /// Supplies the council a confined user is held to. Optional for the same reason, and
        /// when it is absent the operation is treated as not confined to one council — which is
        /// the right default here, unlike the tenant, because confinement is opt-in per account.
        /// </param>
        public ApplicationDbContext(
            DbContextOptions<ApplicationDbContext> options,
            ITenantContext tenantContext = null,
            ICouncilContext councilContext = null) : base(options)
        {
            _tenantContext = tenantContext;
            _councilContext = councilContext;
        }

        /// <summary>
        /// Gets the tenant the global query filters compare against. <see cref="Guid.Empty"/>
        /// matches no rows, which is the safe answer when no tenant is in scope.
        /// </summary>
        public Guid TenantId => _tenantContext?.CurrentTenantId ?? Guid.Empty;

        /// <summary>
        /// Gets a value indicating whether tenant filtering is suppressed for this operation.
        /// </summary>
        /// <remarks>
        /// Also true when no tenant context was supplied at all, which is the design-time and
        /// migration case. A request always has one, so a signed-in user can never reach this.
        /// </remarks>
        public bool IsSuppressed => _tenantContext == null || _tenantContext.IsFilterSuppressed;

        /// <summary>
        /// Gets the council a confined user is held to. Only read when <see cref="IsScoped"/>
        /// is true, so it never has to stand in for "no council".
        /// </summary>
        public Guid CouncilId => _councilContext?.CurrentCouncilId ?? Guid.Empty;

        /// <summary>
        /// Gets a value indicating whether this operation is confined to one council.
        /// </summary>
        /// <remarks>
        /// False when no council context was supplied, and false for an account with no
        /// council. Both are "not confined", which is what an administrator is.
        /// <para>
        /// The <c>?? false</c> is belt to the braces below and no test can tell the
        /// difference: when there is no council context, <c>ICouncilFilterSource.IsSuppressed</c>
        /// is already true and satisfies the filter on its own. A mutation to <c>?? true</c>
        /// therefore survives, and it survives because it is equivalent rather than because
        /// anything is untested. It is left as <c>false</c> because that is what the absent
        /// case means, and a reader should not have to work out that the other guard happens
        /// to cover it.
        /// </para>
        /// </remarks>
        public bool IsScoped => _councilContext?.IsCouncilScoped ?? false;

        /// <summary>
        /// Gets a value indicating whether council filtering is suppressed for this operation.
        /// </summary>
        /// <remarks>
        /// Implemented explicitly, and separately from <see cref="IsSuppressed"/>, so that the
        /// two scopes cannot be lifted by accident together: a seeding path that suppresses the
        /// tenant filter to write across tenants has no business also lifting the council
        /// confinement, and one shared property would have done exactly that.
        /// </remarks>
        bool ICouncilFilterSource.IsSuppressed
            => _councilContext == null || _councilContext.IsFilterSuppressed;

        #region DbSets

        /// <summary>
        /// Represents the collection of addresses in the database.
        /// </summary>
        public DbSet<Address> addresses { get; set; }

        /// <summary>
        /// Represents the collection of contact details for community members or service providers.
        /// </summary>
        public DbSet<ContactDetails> Contacts { get; set; }

        /// <summary>
        /// Represents the collection of municipalities.
        /// </summary>
        public DbSet<Municipality> Municipalities { get; set; }

        /// <summary>
        /// Represents the collection of surveys conducted in the community.
        /// </summary>
        public DbSet<Survey> Surveys { get; set; }

        /// <summary>
        /// Represents the collection of survey questions.
        /// </summary>
        public DbSet<Question> Questions { get; set; }

        /// <summary>
        /// Represents the collection of traditional chiefs.
        /// </summary>
        public DbSet<Chief> Chief { get; set; }

        /// <summary>
        /// Represents the collection of community members.
        /// </summary>
        public DbSet<CommunityMember> Members { get; set; }

        /// <summary>
        /// Represents the collection of wards in the municipality or traditional council.
        /// </summary>
        public DbSet<Ward> Ward { get; set; }

        /// <summary>Municipal ward assignments held by councillors, past and present.</summary>
        public DbSet<CouncillorWard> CouncillorWards { get; set; }

        /// <summary>Recorded changes to a councillor's standing or party.</summary>
        public DbSet<CouncillorChange> CouncillorChanges { get; set; }

        /// <summary>Recorded changes to a traditional leader's standing or title.</summary>
        public DbSet<ChiefChange> ChiefChanges { get; set; }

        /// <summary>Recorded changes to a headman's standing, and jurisdictions released.</summary>
        public DbSet<HeadsmanChange> HeadsmanChanges { get; set; }

        /// <summary>Named successors to a traditional leadership position.</summary>
        public DbSet<ChiefSuccession> ChiefSuccessions { get; set; }

        /// <summary>
        /// Gets or sets every change of hands of a council's leadership position.
        /// </summary>
        public DbSet<CouncilLeadershipChange> CouncilLeadershipChanges { get; set; }

        /// <summary>How a council membership's standing, position or term came to be what it is.</summary>
        public DbSet<CouncilMembershipChange> CouncilMembershipChanges { get; set; }

        /// <summary>The positions a council member may hold. Requirement 9.</summary>
        public DbSet<CouncilPosition> CouncilPositions { get; set; }

        /// <summary>Positions held by members, including acting ones. Requirements 19, 39, 40.</summary>
        public DbSet<CouncilMemberPosition> CouncilMemberPositions { get; set; }

        /// <summary>Responsibilities of a position or a member. Requirements 18 and 24.</summary>
        public DbSet<CouncilResponsibility> CouncilResponsibilities { get; set; }

        /// <summary>What a council's composition is required to look like. Requirement 67.</summary>
        public DbSet<CouncilCompositionRule> CouncilCompositionRules { get; set; }

        /// <summary>A council's committees and subcommittees. Requirement 22.</summary>
        public DbSet<CouncilCommittee> CouncilCommittees { get; set; }

        /// <summary>Seats on those committees, and the positions held. Requirements 22, 23.</summary>
        public DbSet<CouncilCommitteeMember> CouncilCommitteeMembers { get; set; }

        /// <summary>Municipal wards a traditional council's communities fall within.</summary>
        public DbSet<TraditionalCouncilMunicipalWard> TraditionalCouncilMunicipalWards { get; set; }

        /// <summary>
        /// Represents the collection of ward councillors.
        /// </summary>
        public DbSet<Councillor> Councillor { get; set; }

        /// <summary>
        /// Represents the collection of traditional councils.
        /// </summary>
        public DbSet<Domain.Entities.TraditionalCouncil> TraditionalCouncil { get; set; }

        /// <summary>
        /// Represents the collection of traditional council offices.
        /// </summary>
        public DbSet<TraditionalCouncilOffice> Offices { get; set; }

        /// <summary>
        /// Represents the collection of members serving in traditional councils.
        /// </summary>
        public DbSet<TraditionalCouncilMembers> CouncilMembers { get; set; }

        /// <summary>
        /// Represents the collection of families registered in the community.
        /// </summary>
        public DbSet<Family> Families { get; set; }

        /// <summary>
        /// Represents the collection of headsmen under a chief or traditional council.
        /// </summary>
        public DbSet<Headsman> Headsmen { get; set; }

        /// <summary>
        /// Represents the collection of qualifications held by community members.
        /// </summary>
        public DbSet<Qualification> Qualifications { get; set; }

        /// <summary>
        /// Represents the collection of villages within the traditional council's jurisdiction.
        /// </summary>
        public DbSet<Village> Villages { get; set; }

        /// <summary>
        /// Represents the subdivisions of villages - sections, traditional wards, zones.
        /// Not municipal wards, which are Wards.
        /// </summary>
        public DbSet<VillageSection> VillageSections { get; set; }

        /// <summary>
        /// Represents the areas each headman is responsible for.
        /// </summary>
        public DbSet<HeadmanJurisdiction> HeadmanJurisdictions { get; set; }

        /// <summary>
        /// Represents the collection of dispute records.
        /// </summary>
        public DbSet<Dispute> Disputes { get; set; }

        /// <summary>
        /// Represents the collection of disciplinary actions taken within the community.
        /// </summary>
        public DbSet<DisciplinaryAction> DisciplinaryActions { get; set; }

        /// <summary>
        /// Represents the collection of disciplinary hearings conducted.
        /// </summary>
        public DbSet<Hearing> Hearing { get; set; }

        /// <summary>
        /// Represents the collection of user accounts in the system.
        /// </summary>
        public DbSet<UserAccount> UserAccount { get; set; }

        /// <summary>
        /// Represents the collection of community or development projects.
        /// </summary>
        public DbSet<Project> Project { get; set; }

        /// <summary>
        /// Represents the collection of economic or development opportunities available to the community.
        /// </summary>
        public DbSet<Opportunity> opportunities { get; set; }

        /// <summary>
        /// Represents the collection of registered service providers.
        /// </summary>
        public DbSet<ServiceProviders> ServiceProviders { get; set; }

        /// <summary>
        /// Represents the collection of subcontractors involved in projects.
        /// </summary>
        public DbSet<ProjectSubcontractor> ProjectSubcontractors { get; set; }

        /// <summary>
        /// Represents the many-to-many relationship between community members and opportunities.
        /// </summary>
        public DbSet<CommunityMemberOpportunity> CommunityMemberOpportunities { get; set; }

        /// <summary>
        /// Represents the collection of cemeteries under the council or community.
        /// </summary>
        public DbSet<Cemetery> Cemeteries { get; set; }

        /// <summary>
        /// Represents the collection of individual burial sites.
        /// </summary>
        public DbSet<BurialSite> BurialSites { get; set; }

        /// <summary>
        /// Represents the collection of burial records for deceased community members.
        /// </summary>
        public DbSet<BurialRecord> BurialRecords { get; set; }

        /// <summary>
        /// Represents the collection of death reports submitted by community members.
        /// </summary>
        public DbSet<DeathReport> DeathReports { get; set; }

        /// <summary>
        /// Represents the collection of yard burial approval requests.
        /// </summary>
        public DbSet<YardBurialApproval> YardBurialApprovals { get; set; }

        /// <summary>
        /// Represents the collection of circumcision initiates registered with the council.
        /// </summary>
        public DbSet<CircumcisionInitiate> CircumcisionInitiates { get; set; }

        /// <summary>
        /// Represents the collection of initiation schools recognized by the traditional council.
        /// </summary>
        public DbSet<InitiationSchool> InitiationSchools { get; set; }

        /// <summary>
        /// Represents the collection of payments made by community members.
        /// </summary>
        public DbSet<Payment> Payments { get; set; }

        /// <summary>
        /// Represents the collection of levies charged to community members.
        /// </summary>
        public DbSet<Levy> Levies { get; set; }

        /// <summary>
        /// Represents the many-to-many relationship between community members and levies.
        /// </summary>
        public DbSet<CommunityMemberLevy> CommunityMemberLevies { get; set; }

        /// <summary>
        /// Represents the collection of registered Spaza shops and hawkers.
        /// </summary>
        public DbSet<SpazaHawker> SpazaHawkers { get; set; }

        /// <summary>
        /// Represents the collection of cultural events in a year.
        /// </summary>
        public DbSet<CulturalEvent> CulturalEvents { get; set; }

        /// <summary>
        /// Represents the kinds of ceremony a council's villages hold.
        /// </summary>
        public DbSet<CulturalCeremonyType> CulturalCeremonyTypes { get; set; }

        /// <summary>
        /// Represents the collection of Plots in the village.
        /// </summary>
        public DbSet<Plot> Plots { get; set; }

        /// <summary>
        /// Represents the collection of PlotHistory in the village.
        /// </summary>
        public DbSet<PlotHistory> PlotHistory { get; set; }

        /// <summary>
        /// Represents the collection of PlotOccupants in the village.
        /// </summary>
        public DbSet<PlotOccupant> PlotOccupants { get; set; }

        /// <summary>
        /// Represents the collection of PlotDocuments.
        /// </summary>
        public DbSet<PlotDocument> PlotDocuments { get; set; }

        /// <summary>
        /// Represents the collection of PlotTransactions.
        /// </summary>
        public DbSet<PlotTransaction> PlotTransactions { get; set; }

        /// <summary>
        /// Represents the beacons making up plot boundaries.
        /// </summary>
        public DbSet<PlotBoundaryPoint> PlotBoundaryPoints { get; set; }

        /// <summary>
        /// Represents the collection of the Beneficiary.
        /// </summary>
        public DbSet<Beneficiary> Beneficiary { get; set; }

        /// <summary>
        /// Represents the collection of user roles.
        /// </summary>
        public DbSet<Role> Role { get; set; }

        /// <summary>
        /// Represents the collection of the user role mappings.
        /// </summary>
        public DbSet<UserRole> UserRole { get; set; }

        /// <summary>
        /// Represents the controllers and its corresponding actions.
        /// </summary>
        public DbSet<ControllerAction> ControllerAction { get; set; }

        /// <summary>
        /// Represents the collection of role permissions.
        /// </summary>
        public DbSet<RolePermission> RolePermission { get; set; }

        /// <summary>
        /// Represents the collection of Primary Keys.
        /// </summary>
        public DbSet<ProductKey> ProductKeys { get; set; }

        /// <summary>
        /// Represents the collection of role tenants.
        /// </summary>
        public DbSet<Tenant> Tenants { get; set; }
        #endregion

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<Ward>()
           .HasOne(w => w.Municipality)
           .WithMany(m => m.Wards)
           .HasForeignKey(w => w.MunicipalityId)
           .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<CommunityMember>()
           .HasOne(m => m.Ward).WithMany()
           .HasForeignKey(m => m.WardId)
           .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<CommunityMember>()
           .HasOne(m => m.Village).WithMany()
           .HasForeignKey(m => m.VillageId)
           .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<Opportunity>()
            .HasOne(o => o.Project)
            .WithMany(p => p.DirectOpportunities)
            .HasForeignKey(o => o.ProjectId)
            .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<Opportunity>()
            .HasOne(o => o.ProjectSubContractor)
            .WithMany(ps => ps.Opportunity)
            .HasForeignKey(o => o.ProjectSubcontractorId)
            .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<InitiationSchool>()
            .HasOne(i => i.Municipality)
            .WithMany()
            .HasForeignKey(i => i.MunicipalityId)
            .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<SpazaHawker>()
             .HasOne(i => i.CommunityMember)
             .WithMany()
             .HasForeignKey(i => i.CommunityMemberId)
             .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<SpazaHawker>()
                .HasOne(i => i.Contact)
                .WithMany()
                .HasForeignKey(i => i.ContactId)
                .OnDelete(DeleteBehavior.Restrict);

            // --- Service providers: where they are registered, and who runs them ---------
            //
            // Both relationships are stated rather than inferred. An unmapped foreign key plus
            // an inferrable navigation is how this model has twice ended up with a second,
            // invented column (UserId1, Opportunity.ProjectId1), and the shadow column dropped
            // in this slice's own migration was the third.
            modelBuilder.Entity<ServiceProviders>()
                .HasOne(p => p.Village)
                .WithMany()
                .HasForeignKey(p => p.VillageId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<ServiceProviders>()
                .HasOne(p => p.CommunityMember)
                .WithMany()
                .HasForeignKey(p => p.CommunityMemberId)
                .OnDelete(DeleteBehavior.Restrict);

            // A provider is looked up by its village on the screens that list a village's
            // businesses. The council index is declared with the other two, after the tenant
            // shadow property exists - putting it here fails at model build with "the property
            // 'TenantId' cannot be added ... no property type was specified", because the
            // shadow property is not declared until ApplyTenantIsolation runs.
            modelBuilder.Entity<ServiceProviders>()
                .HasIndex(p => p.VillageId)
                .HasDatabaseName("IX_ServiceProvider_Village");

            // Project.ServiceProviders is a collection nothing reads - not one service, not one
            // view - and leaving it inferrable gave ServiceProviders a shadow ProjectId, which
            // says a provider belongs to at most one project. That is false: a provider works
            // on as many as engage them, and ProjectSubcontractor is the join that says so.
            // The CLR property stays because ProjectViewModel maps a list of the same name that
            // the project screen fills over AJAX; what goes is the column.
            modelBuilder.Entity<Project>()
                .Ignore(p => p.ServiceProviders);

            modelBuilder.Entity<SpazaHawker>()
                .HasOne(i => i.Address)
                .WithMany()
                .HasForeignKey(i => i.AddressId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<SpazaHawker>()
                .HasOne(i => i.ServiceProvider)
                .WithMany()
                .HasForeignKey(i => i.ServiceProvidersId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<CulturalEvent>()
               .HasOne(e => e.Headsman)
               .WithMany()
               .HasForeignKey(e => e.HeadsmanId)
               .OnDelete(DeleteBehavior.NoAction);

            // --- Cultural life: ceremonies, schools and initiates ------------------------
            //
            // All three were reached only by convention. The navigations happened to bind to
            // the right foreign keys, so nothing was invented here - but the delete behaviour
            // came out of the box, and for an initiate that meant Cascade: deleting a resident
            // would have taken the record of his initiation, including a fatality recorded
            // against it, with him. Restrict everywhere, like the rest of the model.
            modelBuilder.Entity<CulturalEvent>()
                .HasOne(e => e.Village)
                .WithMany()
                .HasForeignKey(e => e.VillageId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<CulturalEvent>()
                .HasOne(e => e.Ward)
                .WithMany()
                .HasForeignKey(e => e.WardId)
                .OnDelete(DeleteBehavior.Restrict);

            // The kind of ceremony. Restrict, and the service refuses to delete a ceremony any
            // event names in any case: a retired ceremony stays readable on the events that
            // were held, which is the whole point of retiring one instead of removing it.
            modelBuilder.Entity<CulturalEvent>()
                .HasOne(e => e.CeremonyType)
                .WithMany(c => c.Events)
                .HasForeignKey(e => e.CeremonyTypeId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<CulturalCeremonyType>(e =>
            {
                e.Property(c => c.Name).IsRequired().HasMaxLength(150);
                e.Property(c => c.Description).HasMaxLength(500);

                // The uniqueness of a ceremony's name is declared further down, with the other
                // indexes that have to name the shadow TenantId - it does not exist yet here.
                e.HasIndex(c => c.DisplayOrder)
                    .HasDatabaseName("IX_CulturalCeremonyType_DisplayOrder");
            });

            modelBuilder.Entity<InitiationSchool>()
                .HasOne(s => s.Village)
                .WithMany()
                .HasForeignKey(s => s.VillageId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<CircumcisionInitiate>()
                .HasOne(i => i.CommunityMember)
                .WithMany()
                .HasForeignKey(i => i.CommunityMemberId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<CircumcisionInitiate>()
                .HasOne(i => i.InitiationSchool)
                .WithMany(s => s.Initiates)
                .HasForeignKey(i => i.InitiationSchoolId)
                .OnDelete(DeleteBehavior.Restrict);

            // A village's events and its schools are both read by village; an initiate is
            // looked up by the man being initiated, which is also how his council is derived.
            modelBuilder.Entity<CulturalEvent>()
                .HasIndex(e => e.VillageId)
                .HasDatabaseName("IX_CulturalEvent_Village");

            modelBuilder.Entity<InitiationSchool>()
                .HasIndex(s => s.VillageId)
                .HasDatabaseName("IX_InitiationSchool_Village");

            modelBuilder.Entity<ProductKey>(e =>
            {
                e.Property(p => p.Key).HasMaxLength(64).IsRequired();
                e.HasOne(p => p.Tenant)
                    .WithMany(t => t.ProductKeys)
                    .HasForeignKey(p => p.TenantId)
                    .OnDelete(DeleteBehavior.Cascade);
            });

            modelBuilder.Entity<Tenant>(e =>
            {
                e.Property(t => t.Name).HasMaxLength(128).IsRequired();
                e.Property(t => t.ContactEmail).HasMaxLength(256);
            });

            // Kept in the model deliberately, and not because anything here uses them.
            //
            // The survey entities reached the model only through the bogus UserRole.User
            // navigation removed below: UserRole.User pulled in User, and User.SurveyResponses
            // pulled in SurveyResponse and its answers. Taking that navigation away made three
            // tables unreachable, and EF duly scaffolded a migration that dropped Test.Answer's
            // link column and the User and SurveyResponse tables outright. They are empty
            // today, so nothing would have been lost - but dropping tables is not what fixing
            // a foreign key is for, and whoever revives the survey feature should find their
            // schema where they left it. Naming SurveyResponse keeps it and User mapped on
            // their own account.
            modelBuilder.Entity<SurveyResponse>();

            // Phase G. A role grant now points at the account it was granted to, which is
            // the one thing this table never did.
            //
            // UserRole.UserId holds a UserAccount identifier and is what the whole
            // authorization path reads, but it was never configured as a relationship. EF
            // therefore left it an unconstrained, unindexed column and built the two
            // relationships it could infer instead: UserAccount.UserRoles became a shadow
            // UserAccountId, and a navigation to the legacy survey User entity - which keys
            // on an int, so UserId could not serve - became UserId1, a real foreign key from
            // the permissions table to the survey table. Nothing wrote either column. So
            // every permission check scanned the table, a grant could name an account that
            // does not exist, deleting an account left its grants behind, and
            // UserAccount.UserRoles always came back empty because it joined on a column that
            // was always null.
            //
            // Naming UserId as the foreign key for the collection fixes all of that at once:
            // the shadow columns have nothing left to come from, so the migration drops them.
            modelBuilder.Entity<UserRole>(e =>
            {
                e.HasOne<UserAccount>()
                    .WithMany(u => u.UserRoles)
                    .HasForeignKey(ur => ur.UserId)

                    // NoAction, like the rest of the system. An account with grants against
                    // it should fail to delete loudly rather than have its permissions
                    // silently swept away with it - and the account screens deactivate
                    // rather than delete in any case.
                    .OnDelete(DeleteBehavior.NoAction)
                    .IsRequired();

                // One active grant of a role to an account. Re-granting a role that was
                // revoked used to insert a second row rather than revive the first, because
                // the "add missing" pass compared against the *active* grants only - so every
                // grant-and-revoke cycle left another row behind, with nothing to stop it.
                // Filtered on IsActive so that the revoked rows, which are the history of who
                // held what, can pile up as deep as they like without colliding.
                e.HasIndex(ur => new { ur.UserId, ur.RoleId })
                    .HasDatabaseName("IX_UserRole_User_Role_Active")
                    .IsUnique()
                    .HasFilter("[IsActive] = 1");

                // Requirement 52. A grant may record the council membership it was given on
                // the strength of, so that the membership ending can take it away again and
                // leave the account's own grants standing.
                //
                // No navigation property, deliberately: a navigation on this class is what
                // produced UserId1 and UserAccountId above. NoAction because memberships are
                // retained and never deleted (requirements 71 and 72), so the cascade would
                // never fire - and if a delete were ever attempted it should fail rather than
                // quietly take someone's permissions with it.
                e.HasOne<TraditionalCouncilMembers>()
                    .WithMany()
                    .HasForeignKey(ur => ur.TraditionalCouncilMemberId)
                    .OnDelete(DeleteBehavior.NoAction)
                    .IsRequired(false);

                // "Which grants did this membership earn" is asked every time a membership's
                // standing changes, so it is indexed. Not unique: a membership may earn
                // several roles, and the revoked history of each of them stays.
                e.HasIndex(ur => ur.TraditionalCouncilMemberId)
                    .HasDatabaseName("IX_UserRole_TraditionalCouncilMember");

                // The withdrawal flag only means anything on a revoked, membership-earned
                // grant: it is how reinstatement tells "the suspension took this away" from
                // "somebody decided to take this away". Saying so here makes it true of the
                // row rather than merely of the code path that wrote it.
                e.ToTable(t => t.HasCheckConstraint(
                    "CK_UserRole_WithdrawnWithMembership",
                    "[WithdrawnWithMembership] = 0"
                    + " OR ([IsActive] = 0 AND [TraditionalCouncilMemberId] IS NOT NULL)"));
            });


            modelBuilder.Entity<HeadmanJurisdiction>(e =>
            {
                // All three relationships are NoAction on delete, for two reasons.
                //
                // SQL Server refuses the default: a village reaches HeadmanJurisdiction twice,
                // directly through VillageId and again through its sections, which is the
                // "may cause cycles or multiple cascade paths" error.
                //
                // And cascading would be wrong anyway. A jurisdiction records who was
                // responsible for an area and from when; deleting a village should not silently
                // erase that. Everything in this application deactivates rather than deletes,
                // so a delete that reaches one of these parents is a mistake worth blocking.
                e.HasOne(j => j.Village)
                    .WithMany(v => v.HeadmanJurisdictions)
                    .HasForeignKey(j => j.VillageId)
                    .OnDelete(DeleteBehavior.NoAction);

                e.HasOne(j => j.VillageSection)
                    .WithMany(s => s.Jurisdictions)
                    .HasForeignKey(j => j.VillageSectionId)
                    .OnDelete(DeleteBehavior.NoAction);

                e.HasOne(j => j.Headsman)
                    .WithMany(h => h.Jurisdictions)
                    .HasForeignKey(j => j.HeadsmanId)
                    .OnDelete(DeleteBehavior.NoAction);
            });
            modelBuilder.Entity<PlotOccupant>(e =>
            {
                // At most one active primary occupant per plot. Nothing enforced this: the
                // service checked only that the same member was not added twice, so a plot
                // could carry any number of occupants all flagged primary, and Plot's own
                // CommunityMemberId would end up pointing at whichever was saved last.
                //
                // Filtered, so the constraint only covers the rows it is about. A filtered
                // index needs QUOTED_IDENTIFIER ON for inserts, which EF Core always sets but
                // classic sqlcmd does not - the same caveat as the unique index on
                // Villages.Code.
                e.HasIndex(o => o.PlotId)
                    .HasDatabaseName("IX_PlotOccupant_PlotId_Primary")
                    .IsUnique()
                    .HasFilter("[IsPrimaryOccupant] = 1 AND [IsActive] = 1");
            });

            // Applied last, so it sees every entity the configuration above has produced.
            // Adds the shadow TenantId column, its index, and the global query filter to
            // every entity that is not on the documented exemption list.
            TenantModelConfiguration.ApplyTenantIsolation(modelBuilder, this, this);

            // After tenant isolation, because these indexes include the shadow TenantId
            // column that it adds. Two councils in different tenants may share a name or a
            // reference number; two in the same tenant may not.
            //
            // The service checked both of these in application code and nothing backed it,
            // so two concurrent registrations could each find no duplicate and both insert.
            modelBuilder.Entity<Domain.Entities.TraditionalCouncil>(e =>
            {
                e.HasIndex(TenantModelConfiguration.TenantIdProperty, nameof(Domain.Entities.TraditionalCouncil.ReferenceNumber))
                    .HasDatabaseName("IX_TraditionalCouncil_TenantId_ReferenceNumber")
                    .IsUnique();

                e.HasIndex(TenantModelConfiguration.TenantIdProperty, nameof(Domain.Entities.TraditionalCouncil.Name))
                    .HasDatabaseName("IX_TraditionalCouncil_TenantId_Name")
                    .IsUnique();
            });

            // Same reasoning for villages: the service refuses a duplicate name and nothing
            // enforced it. Scoped to the tenant, so two councils may each have a Tshiame.
            modelBuilder.Entity<Village>()
                .HasIndex(TenantModelConfiguration.TenantIdProperty, nameof(Village.Name))
                .HasDatabaseName("IX_Villages_TenantId_Name")
                .IsUnique();

            // At most one ACTIVE councillor per ID number per tenant. Filtered, because the
            // requirement is to prevent duplicate *active* records - the same person may
            // legitimately appear again for a later term, and a plain unique index would
            // forbid that. The service checked the ID number with nothing behind it, so two
            // concurrent registrations could each find no duplicate and both insert.
            //
            // A filtered index needs QUOTED_IDENTIFIER ON for inserts, which EF Core always
            // sets but classic sqlcmd does not - the same caveat as Villages.Code and
            // PlotOccupant.
            // At most one ACTIVE councillor per ID number. No longer scoped to a tenant:
            // Councillor is shared now, so the same person must not be registered twice at
            // all, which is the point of sharing them.
            //
            // Still filtered on IsActive, because the requirement forbids duplicate *active*
            // records rather than a second term.
            modelBuilder.Entity<Councillor>()
                .HasIndex(nameof(Domain.Entities.Councillor.IdNumber))
                .HasDatabaseName("IX_Councillor_IdNumber_Active")
                .IsUnique()
                .HasFilter("[IsActive] = 1 AND [IdNumber] IS NOT NULL");

            // Requirement 21: at most one CURRENT SUBSTANTIVE councillor per municipal ward.
            // Filtered three ways, and each part earns its place:
            //   EndedOn IS NULL   - a past assignment must not block the next one;
            //   IsSubstantive = 1 - an acting councillor serves alongside a vacancy or a
            //                       suspended officeholder, so they must not collide;
            //   IsActive = 1      - a withdrawn assignment does not hold the ward.
            modelBuilder.Entity<CouncillorWard>()
                .HasIndex(nameof(CouncillorWard.WardId))
                .HasDatabaseName("IX_CouncillorWard_WardId_CurrentSubstantive")
                .IsUnique()
                .HasFilter("[EndedOn] IS NULL AND [IsSubstantive] = 1 AND [IsActive] = 1");

            modelBuilder.Entity<CouncillorWard>(e =>
            {
                e.HasOne(cw => cw.Councillor).WithMany(c => c.WardAssignments)
                    .HasForeignKey(cw => cw.CouncillorId).OnDelete(DeleteBehavior.NoAction);

                e.HasOne(cw => cw.Ward).WithMany(w => w.CouncillorAssignments)
                    .HasForeignKey(cw => cw.WardId).OnDelete(DeleteBehavior.NoAction);
            });

            // At most one SERVING chief per ID number. Filtered like the councillor's: the
            // service has always refused a duplicate and nothing enforced it, but a chief
            // who has left office must not block a later record for the same person.
            modelBuilder.Entity<Chief>()
                .HasIndex(TenantModelConfiguration.TenantIdProperty, nameof(Domain.Entities.Chief.IDNumber))
                .HasDatabaseName("IX_Chief_TenantId_IDNumber_Active")
                .IsUnique()
                .HasFilter("[IsActive] = 1 AND [IDNumber] IS NOT NULL");

            modelBuilder.Entity<ChiefChange>()
                .HasOne(c => c.Chief).WithMany(c => c.Changes)
                .HasForeignKey(c => c.ChiefId).OnDelete(DeleteBehavior.NoAction);

            // NoAction, like every other history table: a headman's record of how their
            // tenure ended must outlive any attempt to tidy up the headman row. Note that
            // Headsman.ChiefId is CASCADE from Chief, so deleting a chief already deletes
            // their headmen - this FK makes that fail loudly once any history exists rather
            // than taking the history with it.
            modelBuilder.Entity<HeadsmanChange>()
                .HasOne(h => h.Headsman).WithMany(h => h.Changes)
                .HasForeignKey(h => h.HeadsmanId).OnDelete(DeleteBehavior.NoAction);

            // A headman's identification number is theirs alone while they serve. Filtered on
            // IsActive, so a tenure that has ended frees the number for a later record of the
            // same person - the same rule as Chief above.
            modelBuilder.Entity<Headsman>()
                .HasIndex(TenantModelConfiguration.TenantIdProperty, nameof(Domain.Entities.Headsman.IDNumber))
                .HasDatabaseName("IX_Headsman_TenantId_IDNumber_Active")
                .IsUnique()
                .HasFilter("[IsActive] = 1 AND [IDNumber] IS NOT NULL");

            // Every relationship NoAction: a succession record outlives the people in it,
            // and three paths reach it (council, outgoing chief, successor), which SQL
            // Server refuses to cascade anyway.
            modelBuilder.Entity<ChiefSuccession>(e =>
            {
                e.HasOne(s => s.TraditionalCouncil).WithMany(c => c.Successions)
                    .HasForeignKey(s => s.TraditionalCouncilId).OnDelete(DeleteBehavior.NoAction);

                e.HasOne(s => s.OutgoingChief).WithMany()
                    .HasForeignKey(s => s.OutgoingChiefId).OnDelete(DeleteBehavior.NoAction);

                e.HasOne(s => s.SuccessorChief).WithMany()
                    .HasForeignKey(s => s.SuccessorChiefId).OnDelete(DeleteBehavior.NoAction);
            });

            // One chief leads at most one council, but any number of councils may be vacant
            // at once - so the uniqueness is over occupied seats only. This replaces the
            // plain unique index that the [Index] attribute on TraditionalCouncil used to
            // declare, which could not express the filter.
            modelBuilder.Entity<Domain.Entities.TraditionalCouncil>()
                .HasIndex(c => c.ChiefId)
                .HasDatabaseName("IX_TraditionalCouncil_ChiefId_Occupied")
                .IsUnique()
                .HasFilter("[ChiefId] IS NOT NULL");

            // NoAction throughout: the record outlives the people named in it, and two paths
            // reach a chief, which SQL Server refuses to cascade anyway.
            modelBuilder.Entity<CouncilLeadershipChange>(e =>
            {
                e.HasOne(c => c.TraditionalCouncil).WithMany(c => c.LeadershipChanges)
                    .HasForeignKey(c => c.TraditionalCouncilId).OnDelete(DeleteBehavior.NoAction);

                e.HasOne(c => c.OutgoingChief).WithMany()
                    .HasForeignKey(c => c.OutgoingChiefId).OnDelete(DeleteBehavior.NoAction);

                e.HasOne(c => c.IncomingChief).WithMany()
                    .HasForeignKey(c => c.IncomingChiefId).OnDelete(DeleteBehavior.NoAction);
            });

            modelBuilder.Entity<CouncillorChange>()
                .HasOne(c => c.Councillor).WithMany(c => c.Changes)
                .HasForeignKey(c => c.CouncillorId).OnDelete(DeleteBehavior.NoAction);

            ConfigureCouncilMembership(modelBuilder);

            modelBuilder.Entity<TraditionalCouncilMunicipalWard>(e =>
            {
                e.HasOne(x => x.TraditionalCouncil).WithMany(c => c.MunicipalWards)
                    .HasForeignKey(x => x.TraditionalCouncilId).OnDelete(DeleteBehavior.NoAction);

                e.HasOne(x => x.Ward).WithMany(w => w.TraditionalCouncils)
                    .HasForeignKey(x => x.WardId).OnDelete(DeleteBehavior.NoAction);
            });
        }

        /// <summary>
        /// Configures traditional council membership: who may hold what, and only once.
        /// </summary>
        /// <param name="modelBuilder">The model being built.</param>
        /// <remarks>
        /// Module 03 requirements 20 and 21. The service checks both of these before it
        /// writes, which is where the readable error message comes from; these indexes are
        /// the backstop, because a check followed by a save is two operations and two
        /// concurrent registrations can both pass the check. Nothing enforced either rule
        /// before - the one guard the service had queried the wrong table entirely.
        /// </remarks>
        private static void ConfigureCouncilMembership(ModelBuilder modelBuilder)
        {
            // Requirement 20: at most one serving holder of a single-occupant position per
            // council. The filter's position list is built from the domain rule rather than
            // written out here, so the index and the service cannot drift apart. Filtered on
            // IsActive, which the service keeps in step with the membership status, so a
            // position is freed the moment its holder's membership ends - and a *suspended*
            // member still blocks it, which is deliberate.
            var singleOccupant = string.Join(
                ", ", CouncilPositionRules.SingleOccupantOrdinals);

            modelBuilder.Entity<TraditionalCouncilMembers>()
                .HasIndex(
                    TenantModelConfiguration.TenantIdProperty,
                    nameof(TraditionalCouncilMembers.TraditionalCouncilId),
                    nameof(TraditionalCouncilMembers.Position))
                .HasDatabaseName("IX_CouncilMembers_Council_Position_Occupied")
                .IsUnique()
                .HasFilter($"[IsActive] = 1 AND [Position] IN ({singleOccupant})");

            // ----------------------------------------------------------------------------
            // Phase C. A member may now hold more than one position (requirement 19) and the
            // positions themselves are configurable rows rather than enum members
            // (requirement 9). That raised a problem worth stating, because the answer looks
            // like belt and braces and is not.
            //
            // Single occupancy is guaranteed by a FILTERED UNIQUE INDEX, and a filtered index
            // cannot read another table. So the rule cannot be expressed over a configurable
            // CouncilPosition row at all; it can only be expressed over a flag denormalised
            // onto whatever row the index covers.
            //
            // The member's Position column therefore stays authoritative for the SUBSTANTIVE
            // seat, with the index above untouched - that is the rule Phase B proved, and
            // rewriting it would have put a signed-off guarantee at risk for no gain. Every
            // substantive seat is also MIRRORED into CouncilMemberPosition, so additional and
            // acting holdings are enforced against substantive ones in the same place.
            //
            // The two indexes encode the same rule, so a violation of one is a violation of
            // the other; they can only disagree if Position and the member's substantive
            // holding drift apart, which the service writes together and the migration has a
            // guard for.
            //
            // Acting holdings are excluded from occupancy. Somebody acts in a position
            // precisely when its substantive holder cannot serve - a suspension, usually - so
            // an acting row must not collide with the substantive one it covers for
            // (requirements 39, 40).
            // ----------------------------------------------------------------------------
            modelBuilder.Entity<CouncilMemberPosition>()
                .HasIndex(
                    TenantModelConfiguration.TenantIdProperty,
                    nameof(CouncilMemberPosition.TraditionalCouncilId),
                    nameof(CouncilMemberPosition.CouncilPositionId))
                .HasDatabaseName("IX_CouncilMemberPosition_Council_Position_Occupied")
                .IsUnique()
                .HasFilter(
                    "[HeldUntil] IS NULL AND [IsActive] = 1 AND [IsSingleOccupant] = 1 AND [IsActing] = 0");

            // A member holds at most one substantive position at a time. Without this, two
            // substantive rows could disagree about what the cached Position column should
            // say, and nothing would reveal which was right.
            modelBuilder.Entity<CouncilMemberPosition>()
                .HasIndex(
                    nameof(CouncilMemberPosition.TraditionalCouncilMemberId),
                    nameof(CouncilMemberPosition.IsSubstantive))
                .HasDatabaseName("IX_CouncilMemberPosition_Member_Substantive")
                .IsUnique()
                .HasFilter("[HeldUntil] IS NULL AND [IsActive] = 1 AND [IsSubstantive] = 1");

            // The same member must not hold the same position twice at once, acting or not.
            modelBuilder.Entity<CouncilMemberPosition>()
                .HasIndex(
                    nameof(CouncilMemberPosition.TraditionalCouncilMemberId),
                    nameof(CouncilMemberPosition.CouncilPositionId),
                    nameof(CouncilMemberPosition.IsActing))
                .HasDatabaseName("IX_CouncilMemberPosition_Member_Position_Held")
                .IsUnique()
                .HasFilter("[HeldUntil] IS NULL AND [IsActive] = 1");

            modelBuilder.Entity<CouncilMemberPosition>(e =>
            {
                e.HasOne(p => p.TraditionalCouncilMember).WithMany(m => m.Positions)
                    .HasForeignKey(p => p.TraditionalCouncilMemberId)
                    .OnDelete(DeleteBehavior.NoAction);

                e.HasOne(p => p.CouncilPosition).WithMany(p => p.Holders)
                    .HasForeignKey(p => p.CouncilPositionId)
                    .OnDelete(DeleteBehavior.NoAction);
            });

            // ----------------------------------------------------------------------------
            // Committees. Requirements 22 and 23.
            //
            // The occupancy index is keyed on the COMMITTEE, not the council: a council may
            // have as many committee chairpersons as it has committees, and one member may
            // chair two of them. What is refused is two current chairpersons of one committee.
            // The filter is written from CommitteePositionRules.SingleOccupantOrdinals by way
            // of the denormalised IsSingleOccupant column, for the same reason as the council
            // position index above - a filtered index cannot read another table.
            // ----------------------------------------------------------------------------
            modelBuilder.Entity<CouncilCommitteeMember>()
                .HasIndex(
                    TenantModelConfiguration.TenantIdProperty,
                    nameof(CouncilCommitteeMember.CouncilCommitteeId),
                    nameof(CouncilCommitteeMember.Position))
                .HasDatabaseName("IX_CouncilCommitteeMember_Committee_Position_Occupied")
                .IsUnique()
                .HasFilter("[ServedUntil] IS NULL AND [IsActive] = 1 AND [IsSingleOccupant] = 1");

            // One member sits on one committee once at a time. Without this, the same member
            // could be recorded twice on a committee - once as secretary and once as an
            // ordinary member - and the committee would appear to have more members than
            // people on it.
            modelBuilder.Entity<CouncilCommitteeMember>()
                .HasIndex(
                    nameof(CouncilCommitteeMember.CouncilCommitteeId),
                    nameof(CouncilCommitteeMember.TraditionalCouncilMemberId))
                .HasDatabaseName("IX_CouncilCommitteeMember_Committee_Member_Serving")
                .IsUnique()
                .HasFilter("[ServedUntil] IS NULL AND [IsActive] = 1");

            modelBuilder.Entity<CouncilCommitteeMember>(e =>
            {
                e.HasOne(s => s.CouncilCommittee).WithMany(c => c.Members)
                    .HasForeignKey(s => s.CouncilCommitteeId)
                    .OnDelete(DeleteBehavior.NoAction);

                e.HasOne(s => s.TraditionalCouncilMember).WithMany()
                    .HasForeignKey(s => s.TraditionalCouncilMemberId)
                    .OnDelete(DeleteBehavior.NoAction);
            });

            // A committee's name is its identity on screen, so one council must not have two
            // committees of one name. Not filtered on DisbandedOn: a disbanded committee keeps
            // its name, because its membership history still refers to it, and reusing the name
            // of a body that was disbanded would make that history ambiguous.
            modelBuilder.Entity<CouncilCommittee>()
                .HasIndex(
                    TenantModelConfiguration.TenantIdProperty,
                    nameof(CouncilCommittee.TraditionalCouncilId),
                    nameof(CouncilCommittee.Name))
                .HasDatabaseName("IX_CouncilCommittee_Council_Name")
                .IsUnique();

            modelBuilder.Entity<CouncilCommittee>(e =>
            {
                e.HasOne(c => c.TraditionalCouncil).WithMany()
                    .HasForeignKey(c => c.TraditionalCouncilId)
                    .OnDelete(DeleteBehavior.NoAction);

                e.HasOne(c => c.ParentCommittee).WithMany(c => c.Subcommittees)
                    .HasForeignKey(c => c.ParentCommitteeId)
                    .OnDelete(DeleteBehavior.NoAction);
            });

            // A position's name is its identity on screen, so two positions in one tenant
            // must not share one. Not filtered on IsActive: a retired position keeps its
            // name, because memberships still refer to it.
            modelBuilder.Entity<CouncilPosition>()
                .HasIndex(TenantModelConfiguration.TenantIdProperty, nameof(CouncilPosition.Name))
                .HasDatabaseName("IX_CouncilPosition_TenantId_Name")
                .IsUnique();

            // Requirements 18 and 24 in one table, so a member's effective responsibilities
            // are one query. Exactly one parent must be set; the check constraint is what
            // stops a row that belongs to both or neither, which no amount of service code
            // can guarantee on its own.
            modelBuilder.Entity<CouncilResponsibility>(e =>
            {
                e.HasOne(r => r.CouncilPosition).WithMany(p => p.Responsibilities)
                    .HasForeignKey(r => r.CouncilPositionId)
                    .OnDelete(DeleteBehavior.NoAction);

                e.HasOne(r => r.TraditionalCouncilMember).WithMany(m => m.Responsibilities)
                    .HasForeignKey(r => r.TraditionalCouncilMemberId)
                    .OnDelete(DeleteBehavior.NoAction);

                // Written as a sum of CASE expressions rather than the obvious
                // "(a IS NULL) <> (b IS NULL)", because SQL Server has no boolean value type:
                // IS NULL yields a predicate, which cannot be compared to another predicate.
                // The readable form is a syntax error, and it fails at CREATE TABLE.
                e.ToTable(t => t.HasCheckConstraint(
                    "CK_CouncilResponsibility_OneParent",
                    "(CASE WHEN [CouncilPositionId] IS NULL THEN 0 ELSE 1 END"
                    + " + CASE WHEN [TraditionalCouncilMemberId] IS NULL THEN 0 ELSE 1 END) = 1"));
            });

            // Requirement 67. One set of requirements in force per council, which is the whole
            // point of the row: the compliance screen asks "what is required of this council
            // now" and must get one answer. Filtered on IsActive so a withdrawn determination
            // can stay for the record without blocking the one that replaced it.
            modelBuilder.Entity<CouncilCompositionRule>(e =>
            {
                e.HasOne(r => r.TraditionalCouncil).WithMany()
                    .HasForeignKey(r => r.TraditionalCouncilId)
                    .OnDelete(DeleteBehavior.NoAction);

                e.HasIndex(
                        TenantModelConfiguration.TenantIdProperty,
                        nameof(CouncilCompositionRule.TraditionalCouncilId))
                    .HasDatabaseName("IX_CouncilCompositionRule_Council_Active")
                    .IsUnique()
                    .HasFilter("[IsActive] = 1");

                // A minimum above a maximum is not a stricter rule, it is a rule nothing can
                // satisfy, and every council would be reported in breach of it. Refused here
                // as well as in the service, because a threshold that cannot be met would
                // otherwise sit in the table looking authoritative.
                e.ToTable(t => t.HasCheckConstraint(
                    "CK_CouncilCompositionRule_SizeOrder",
                    "[MinimumMembers] IS NULL OR [MaximumMembers] IS NULL"
                    + " OR [MinimumMembers] <= [MaximumMembers]"));

                // Percentages. A threshold over 100 can never be met and a negative one is
                // meaningless; the data annotations say the same thing to the user, but the
                // table is what a crafted post or a direct insert has to get past.
                e.ToTable(t => t.HasCheckConstraint(
                    "CK_CouncilCompositionRule_Percentages",
                    "([WomenThresholdPercent] IS NULL"
                    + " OR ([WomenThresholdPercent] >= 0 AND [WomenThresholdPercent] <= 100))"
                    + " AND ([ElectedThresholdPercent] IS NULL"
                    + " OR ([ElectedThresholdPercent] >= 0 AND [ElectedThresholdPercent] <= 100))"));
            });

            // Requirement 21, both ways this system knows a person: the resident they are
            // linked to, and - for a member who is not on the residents' register - their
            // identification number.
            modelBuilder.Entity<TraditionalCouncilMembers>()
                .HasIndex(
                    TenantModelConfiguration.TenantIdProperty,
                    nameof(TraditionalCouncilMembers.TraditionalCouncilId),
                    nameof(TraditionalCouncilMembers.CommunityMemberId))
                .HasDatabaseName("IX_CouncilMembers_Council_Resident_Active")
                .IsUnique()
                .HasFilter("[IsActive] = 1 AND [CommunityMemberId] IS NOT NULL");

            modelBuilder.Entity<TraditionalCouncilMembers>()
                .HasIndex(
                    TenantModelConfiguration.TenantIdProperty,
                    nameof(TraditionalCouncilMembers.TraditionalCouncilId),
                    nameof(TraditionalCouncilMembers.IDNumber))
                .HasDatabaseName("IX_CouncilMembers_Council_IDNumber_Active")
                .IsUnique()
                .HasFilter("[IsActive] = 1 AND [IDNumber] IS NOT NULL");

            // The reference is quoted on letters and membership cards, so it has to be the
            // council's own and unmistakable.
            modelBuilder.Entity<TraditionalCouncilMembers>()
                .HasIndex(
                    TenantModelConfiguration.TenantIdProperty,
                    nameof(TraditionalCouncilMembers.MembershipReference))
                .HasDatabaseName("IX_CouncilMembers_TenantId_MembershipReference")
                .IsUnique()
                .HasFilter("[MembershipReference] IS NOT NULL");

            // Requirement 62 searches on the status and the reference; requirement 51 reads
            // the term end across a council.
            modelBuilder.Entity<TraditionalCouncilMembers>()
                .HasIndex(
                    nameof(TraditionalCouncilMembers.TraditionalCouncilId),
                    nameof(TraditionalCouncilMembers.MembershipStatus));

            modelBuilder.Entity<CouncilMembershipChange>()
                .HasOne(c => c.TraditionalCouncilMember).WithMany(m => m.Changes)
                .HasForeignKey(c => c.TraditionalCouncilMemberId).OnDelete(DeleteBehavior.NoAction);

            // Phase D, requirements 7, 25 and 28. Every one of these is optional and none of
            // them cascades: a village, a section, a ward, an office or a leader is a thing the
            // membership points at, and deleting one must never delete memberships. NoAction
            // rather than SetNull for the same reason it is used everywhere else here - the
            // delete is refused, loudly, instead of silently emptying a column somebody relies
            // on.
            modelBuilder.Entity<TraditionalCouncilMembers>(e =>
            {
                e.HasOne(m => m.Village).WithMany()
                    .HasForeignKey(m => m.VillageId).OnDelete(DeleteBehavior.NoAction);

                e.HasOne(m => m.VillageSection).WithMany()
                    .HasForeignKey(m => m.VillageSectionId).OnDelete(DeleteBehavior.NoAction);

                e.HasOne(m => m.Ward).WithMany()
                    .HasForeignKey(m => m.WardId).OnDelete(DeleteBehavior.NoAction);

                e.HasOne(m => m.TraditionalCouncilOffice).WithMany()
                    .HasForeignKey(m => m.TraditionalCouncilOfficeId).OnDelete(DeleteBehavior.NoAction);

                e.HasOne(m => m.Chief).WithMany()
                    .HasForeignKey(m => m.ChiefId).OnDelete(DeleteBehavior.NoAction);

                e.HasOne(m => m.Headsman).WithMany()
                    .HasForeignKey(m => m.HeadsmanId).OnDelete(DeleteBehavior.NoAction);

                // Requirement 29. NoAction for the same reason as the rest: deleting an
                // account must not take a membership record with it, and requirements 71 and
                // 72 say membership records are retained.
                e.HasOne(m => m.UserAccount).WithMany()
                    .HasForeignKey(m => m.UserAccountId).OnDelete(DeleteBehavior.NoAction);
            });

            // Requirement 29's guarantee, and the one the service cannot give on its own: an
            // account serves at most one current membership. Filtered on IsActive so that a
            // person whose membership ended and who is appointed again keeps the same account,
            // exactly as the identification number and the position indexes already allow.
            modelBuilder.Entity<TraditionalCouncilMembers>()
                .HasIndex(
                    TenantModelConfiguration.TenantIdProperty,
                    nameof(TraditionalCouncilMembers.UserAccountId))
                .HasDatabaseName("IX_CouncilMembers_UserAccount_Active")
                .IsUnique()
                .HasFilter("[IsActive] = 1 AND [UserAccountId] IS NOT NULL");

            // Requirement 7's register view: "who are this council's members from Ha Mofokeng".
            modelBuilder.Entity<TraditionalCouncilMembers>()
                .HasIndex(
                    nameof(TraditionalCouncilMembers.TraditionalCouncilId),
                    nameof(TraditionalCouncilMembers.VillageId));

            // Requirement 28 joins requirement 21. A leader's membership is a third way this
            // system knows a person, so it needs the same guarantee the other two have: one
            // current membership per leader per council, enforced by the database and not only
            // by the service. Two filtered indexes rather than one, because a chief and a
            // headman are different records and a composite over both columns would let the
            // same chief in twice behind two different headman values.
            modelBuilder.Entity<TraditionalCouncilMembers>()
                .HasIndex(
                    TenantModelConfiguration.TenantIdProperty,
                    nameof(TraditionalCouncilMembers.TraditionalCouncilId),
                    nameof(TraditionalCouncilMembers.ChiefId))
                .HasDatabaseName("IX_CouncilMembers_Council_Chief_Active")
                .IsUnique()
                .HasFilter("[IsActive] = 1 AND [ChiefId] IS NOT NULL");

            modelBuilder.Entity<TraditionalCouncilMembers>()
                .HasIndex(
                    TenantModelConfiguration.TenantIdProperty,
                    nameof(TraditionalCouncilMembers.TraditionalCouncilId),
                    nameof(TraditionalCouncilMembers.HeadsmanId))
                .HasDatabaseName("IX_CouncilMembers_Council_Headsman_Active")
                .IsUnique()
                .HasFilter("[IsActive] = 1 AND [HeadsmanId] IS NOT NULL");

            // A membership has one identity source. The check constraint is what makes that
            // true of the stored row rather than merely of the code path that wrote it: at most
            // one of the resident link, the chief link and the headman link may be set.
            modelBuilder.Entity<TraditionalCouncilMembers>()
                .ToTable(t => t.HasCheckConstraint(
                    "CK_CouncilMembers_OneIdentitySource",
                    "(CASE WHEN [CommunityMemberId] IS NULL THEN 0 ELSE 1 END"
                    + " + CASE WHEN [ChiefId] IS NULL THEN 0 ELSE 1 END"
                    + " + CASE WHEN [HeadsmanId] IS NULL THEN 0 ELSE 1 END) <= 1"));

            // A section without a village is not a place. The service says so with a message;
            // this says so about the row.
            modelBuilder.Entity<TraditionalCouncilMembers>()
                .ToTable(t => t.HasCheckConstraint(
                    "CK_CouncilMembers_SectionNeedsVillage",
                    "[VillageSectionId] IS NULL OR [VillageId] IS NOT NULL"));

            // Phase H, the places and the people in them. Both of these carry a council derived
            // from their village, and both are now read through the council query filter - so
            // the column is indexed, because every single read of either table now has that
            // predicate on it.
            //
            // No foreign key to TraditionalCouncil on either. The column is a derived copy of
            // the village's council, not a claim of its own, and a constraint on it would say
            // that it is one thing the row asserts - which is exactly the reading
            // StampCouncilFromOwner exists to prevent. The village's own foreign key is what
            // keeps the value honest.
            modelBuilder.Entity<CommunityMember>()
                .HasIndex(
                    TenantModelConfiguration.TenantIdProperty,
                    nameof(CommunityMember.TraditionalCouncilId))
                .HasDatabaseName("IX_CommunityMember_Council");

            modelBuilder.Entity<VillageSection>()
                .HasIndex(
                    TenantModelConfiguration.TenantIdProperty,
                    nameof(VillageSection.TraditionalCouncilId))
                .HasDatabaseName("IX_VillageSection_Council");

            // A service provider's council is derived the same way, from the same place, for
            // the same reason - and nullable, because a provider with no village is shared
            // with every council rather than belonging to none.
            modelBuilder.Entity<ServiceProviders>()
                .HasIndex(
                    TenantModelConfiguration.TenantIdProperty,
                    nameof(Domain.Entities.ServiceProviders.TraditionalCouncilId))
                .HasDatabaseName("IX_ServiceProvider_Council");

            // Cultural life. An event's and a school's council come from their village; an
            // initiate's comes from the man being initiated. All three are read by council on
            // every screen in the module, so all three are indexed the same way.
            modelBuilder.Entity<CulturalEvent>()
                .HasIndex(
                    TenantModelConfiguration.TenantIdProperty,
                    nameof(CulturalEvent.TraditionalCouncilId))
                .HasDatabaseName("IX_CulturalEvent_Council");

            modelBuilder.Entity<InitiationSchool>()
                .HasIndex(
                    TenantModelConfiguration.TenantIdProperty,
                    nameof(InitiationSchool.TraditionalCouncilId))
                .HasDatabaseName("IX_InitiationSchool_Council");

            modelBuilder.Entity<CircumcisionInitiate>()
                .HasIndex(
                    TenantModelConfiguration.TenantIdProperty,
                    nameof(CircumcisionInitiate.TraditionalCouncilId))
                .HasDatabaseName("IX_CircumcisionInitiate_Council");

            // A ceremony type's council is nullable for the same reason a service provider's
            // is: the standard list belongs to every council in the tenant rather than to
            // none of them. The picker reads by council on every event form.
            modelBuilder.Entity<CulturalCeremonyType>()
                .HasIndex(
                    TenantModelConfiguration.TenantIdProperty,
                    nameof(CulturalCeremonyType.TraditionalCouncilId))
                .HasDatabaseName("IX_CulturalCeremonyType_Council");

            // Two ceremonies of one name in one council read as a mistake on a form and a
            // duplicate in a register. Filtered on IsActive so a council can add back a
            // ceremony it once retired, and keyed on the council so that one council's
            // addition does not block another's. SQL Server treats NULLs as equal for
            // uniqueness, so the shared rows - the standard list, which carries a null
            // council - are policed among themselves as well, which is what is wanted.
            modelBuilder.Entity<CulturalCeremonyType>()
                .HasIndex(
                    TenantModelConfiguration.TenantIdProperty,
                    nameof(CulturalCeremonyType.TraditionalCouncilId),
                    nameof(CulturalCeremonyType.Name))
                .IsUnique()
                .HasFilter("[IsActive] = 1")
                .HasDatabaseName("UX_CulturalCeremonyType_Council_Name");
        }

        /// <inheritdoc />
        public override int SaveChanges(bool acceptAllChangesOnSuccess)
        {
            StampTenantOnNewEntities();
            StampCouncilFromOwner();
            RefuseCouncilEscape();
            return base.SaveChanges(acceptAllChangesOnSuccess);
        }

        /// <inheritdoc />
        public override Task<int> SaveChangesAsync(
            bool acceptAllChangesOnSuccess,
            CancellationToken cancellationToken = default)
        {
            StampTenantOnNewEntities();
            StampCouncilFromOwner();
            RefuseCouncilEscape();
            return base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);
        }

        /// <summary>
        /// Derives the council of a row whose council is another row's, and writes it.
        /// </summary>
        /// <remarks>
        /// <para>
        /// Phase H. A resident's council is a fact about the village they live in, and a
        /// section's is a fact about the village it subdivides. Neither is something a form
        /// should be able to assert, so neither is left to a caller: the column is derived here
        /// on every insert and on every change of village, for the same reason the shadow
        /// tenant column is stamped centrally — a column no caller can set is a column no
        /// caller can get wrong or forget.
        /// </para>
        /// <para>
        /// The owning row is usually a village but is not always one: an initiate's council is
        /// the one he lives in rather than the one whose school admitted him, so his follows
        /// the community member. <c>CouncilModelConfiguration.CouncilDerived</c> names the
        /// owner for each entity; everything below is the same for both kinds, because an
        /// owner has to be council-scoped itself for its council column to be readable here.
        /// </para>
        /// <para>
        /// It runs <b>before</b> <see cref="RefuseCouncilEscape"/>, which then checks the
        /// derived value like any other. That ordering is the point of doing it here rather
        /// than in a service: a confined clerk who names another council's village gets the
        /// council of that village stamped on the row, and the refusal that follows names what
        /// actually happened instead of letting the row through on a council nobody checked.
        /// </para>
        /// <para>
        /// The village is looked for among the tracked entities first, so that a village and a
        /// resident of it created in one <c>SaveChanges</c> work; failing that it is read from
        /// the database <b>with both filters suppressed</b>. Suppression is right here and
        /// nowhere else in a request: this is deriving a fact about a row, not deciding what
        /// somebody may see, and reading the village through the council filter would make an
        /// out-of-council village look as though it did not exist — which would stamp
        /// <see cref="Guid.Empty"/> and create a row no council could ever read. The refusal
        /// below is what confines the write; this only has to get the fact right.
        /// </para>
        /// </remarks>
        /// <exception cref="InvalidOperationException">
        /// Thrown when the village named by the row cannot be found at all, because the
        /// alternative is a row belonging to no council.
        /// </exception>
        private void StampCouncilFromOwner()
        {
            foreach (var entry in ChangeTracker.Entries().ToList())
            {
                if (entry.State != EntityState.Added && entry.State != EntityState.Modified)
                {
                    continue;
                }

                if (CouncilModelConfiguration.GetCouncilSource(entry.Metadata.ClrType)
                    is not CouncilSource source)
                {
                    continue;
                }

                var councilProperty = CouncilModelConfiguration.GetCouncilProperty(entry.Metadata.ClrType);

                if (councilProperty == null)
                {
                    // The two dictionaries have drifted apart: this row's council would be
                    // maintained and never read. Said out loud rather than ignored.
                    throw new InvalidOperationException(
                        $"{entry.Metadata.ClrType.Name} derives its council from another row but "
                        + "is not council-scoped. Add it to CouncilModelConfiguration.");
                }

                var owner = entry.Property(source.ForeignKey).CurrentValue;
                var council = entry.Property(councilProperty);

                if (owner is not Guid ownerId || ownerId == Guid.Empty)
                {
                    // No owning row. For the types whose owner is optional that is a fact about
                    // the row - a provider not registered in any village is shared - so the
                    // council has to be cleared and not merely left alone. Leaving a stale
                    // council behind is the worse of the two failures available: the row would
                    // keep claiming a council nothing on it supports, and the filter would go
                    // on honouring the claim.
                    if (CouncilModelConfiguration.IsSharedWhenNull(entry.Metadata.ClrType)
                        && council.CurrentValue != null)
                    {
                        council.CurrentValue = null;
                    }

                    continue;
                }

                // Nothing to do on a modification that did not move the row to another owner.
                // Checked rather than always rewritten so that a correction to a name does not
                // quietly re-derive a council somebody has already looked at.
                if (entry.State == EntityState.Modified
                    && !entry.Property(source.ForeignKey).IsModified
                    && council.CurrentValue is Guid held && held != Guid.Empty)
                {
                    continue;
                }

                council.CurrentValue = CouncilOfOwner(source.Owner, ownerId, entry.Metadata.ClrType.Name);
            }
        }

        /// <summary>
        /// Finds the council an owning row belongs to, among the tracked entities or in the
        /// database.
        /// </summary>
        /// <param name="owner">The owning entity type, from <see cref="CouncilSource"/>.</param>
        /// <param name="ownerId">The owning row.</param>
        /// <param name="entityName">The entity being stamped, for the error message.</param>
        /// <returns>The council the owning row belongs to.</returns>
        /// <remarks>
        /// The two owners are listed rather than reached by reflection. A council source has to
        /// be an entity whose own council is stamped and filtered already, and there are two
        /// such entities; writing them out means the compiler checks the property names, and a
        /// third one added to the dictionary without a branch here fails loudly on its first
        /// save instead of silently stamping nothing.
        /// </remarks>
        private Guid CouncilOfOwner(Type owner, Guid ownerId, string entityName)
        {
            if (owner == typeof(Village))
            {
                return CouncilOf(Villages, nameof(Village.TraditionalCouncilId), ownerId, "village", entityName);
            }

            if (owner == typeof(CommunityMember))
            {
                return CouncilOf(
                    Members,
                    nameof(CommunityMember.TraditionalCouncilId),
                    ownerId,
                    "community member",
                    entityName);
            }

            throw new InvalidOperationException(
                $"{entityName} derives its council from a {owner?.Name ?? "null"}, which "
                + "ApplicationDbContext.CouncilOfOwner does not know how to read. Add a branch "
                + "for it, or stop using it as a council source.");
        }

        /// <summary>
        /// The indefinite article for an entity type's name.
        /// </summary>
        /// <param name="entityName">The entity type's name.</param>
        /// <remarks>
        /// These messages are read by whoever is looking at a failed write, and half the
        /// council-scoped entity names begin with a vowel - <c>InitiationSchool</c>,
        /// <c>Opportunity</c>. Spelling of the entity name itself is never changed: it has to
        /// stay greppable against the code.
        /// </remarks>
        private static string ArticleFor(string entityName)
            => !string.IsNullOrEmpty(entityName) && "AEIOU".Contains(char.ToUpperInvariant(entityName[0]))
                ? "an"
                : "a";

        /// <summary>
        /// Reads the council off an owning row, preferring one already tracked.
        /// </summary>
        /// <typeparam name="TOwner">The owning entity type.</typeparam>
        /// <param name="set">The set to read the owning row from.</param>
        /// <param name="councilProperty">The owner's own council column.</param>
        /// <param name="ownerId">The owning row.</param>
        /// <param name="ownerKind">What the owner is, for the error message.</param>
        /// <param name="entityName">The entity being stamped, for the error message.</param>
        /// <returns>The council the owning row belongs to.</returns>
        /// <remarks>
        /// <para>
        /// The owner is looked for among the tracked entities first, so that an owner and a row
        /// following it created in one <c>SaveChanges</c> work; failing that it is read from the
        /// database <b>with both filters suppressed</b>. Suppression is right here and nowhere
        /// else in a request: this is deriving a fact about a row, not deciding what somebody
        /// may see, and reading the owner through the council filter would make an out-of-council
        /// owner look as though it did not exist — which would stamp <see cref="Guid.Empty"/>
        /// and create a row no council could ever read. <c>RefuseCouncilEscape</c> is what
        /// confines the write; this only has to get the fact right.
        /// </para>
        /// </remarks>
        private Guid CouncilOf<TOwner>(
            DbSet<TOwner> set,
            string councilProperty,
            Guid ownerId,
            string ownerKind,
            string entityName)
            where TOwner : class, Domain.Entities.Common.IEntity
        {
            // "Id" is a literal because IEntity does not declare one - every entity in this
            // model has a Guid primary key of that name, but the interface they share only
            // covers the audit columns.
            const string PrimaryKey = "Id";

            var tracked = ChangeTracker.Entries<TOwner>()
                .FirstOrDefault(e => Equals(e.Property(PrimaryKey).CurrentValue, ownerId)
                    && e.State != EntityState.Deleted
                    && e.State != EntityState.Detached);

            if (tracked != null
                && tracked.Property(councilProperty).CurrentValue is Guid trackedCouncil
                && trackedCouncil != Guid.Empty)
            {
                return trackedCouncil;
            }

            using (_tenantContext?.SuppressFilter() ?? NullScope.Instance)
            using (_councilContext?.SuppressFilter() ?? NullScope.Instance)
            {
                var council = set
                    .AsNoTracking()
                    .Where(o => EF.Property<Guid>(o, PrimaryKey) == ownerId)
                    .Select(o => EF.Property<Guid>(o, councilProperty))
                    .FirstOrDefault();

                if (council == Guid.Empty)
                {
                    throw new InvalidOperationException(
                        $"Cannot write {ArticleFor(entityName)} {entityName} for {ownerKind} "
                        + $"{ownerId}: no such "
                        + $"{ownerKind}. A row whose council cannot be derived would belong to "
                        + "no council and would be invisible to everyone.");
                }

                return council;
            }
        }


        /// <summary>
        /// Refuses a write that would put a row in, or take a row out of, a council other than
        /// the one the signed-in user is confined to.
        /// </summary>
        /// <remarks>
        /// <para>
        /// This is the other half of <see cref="CouncilModelConfiguration"/>, and the half that
        /// is easy to forget: EF Core does not apply query filters to inserts, and an update
        /// may move a row between councils. Without this, a confined clerk could still post
        /// another council's identifier into any of the module's forms and have it written —
        /// the filter would merely hide the row from them afterwards, which is worse than
        /// refusing it, because the other council would be left holding a record nobody there
        /// created.
        /// </para>
        /// <para>
        /// The council is not stamped the way the tenant is. A tenant is implicit in who you
        /// are, so stamping it is the only way to get it right; a council is a choice the form
        /// makes among several a user may legitimately have, so the right treatment of a wrong
        /// one is to refuse it and say so, not to silently rewrite what was asked for.
        /// </para>
        /// <para>
        /// Both <see cref="EntityState.Added"/> and <see cref="EntityState.Modified"/> are
        /// checked, and for a modified row the original value is checked too: moving one of
        /// this council's rows out is as much an escape as reaching into another council's.
        /// </para>
        /// </remarks>
        /// <exception cref="InvalidOperationException">
        /// Thrown when a confined operation writes outside its council.
        /// </exception>
        private void RefuseCouncilEscape()
        {
            if (!IsScoped || ((ICouncilFilterSource)this).IsSuppressed)
            {
                return;
            }

            var councilId = CouncilId;

            foreach (var entry in ChangeTracker.Entries().ToList())
            {
                if (entry.State != EntityState.Added && entry.State != EntityState.Modified)
                {
                    continue;
                }

                var propertyName = CouncilModelConfiguration.GetCouncilProperty(entry.Metadata.ClrType);

                if (propertyName == null)
                {
                    continue;
                }

                var property = entry.Property(propertyName);

                Refuse(entry.Metadata.ClrType.Name, property.CurrentValue, councilId);

                if (entry.State == EntityState.Modified)
                {
                    Refuse(entry.Metadata.ClrType.Name, property.OriginalValue, councilId);

                    RefuseSharing(
                        entry.Metadata.ClrType,
                        property.OriginalValue,
                        property.CurrentValue);
                }
            }

            static void Refuse(string entityName, object value, Guid councilId)
            {
                // A null council is not an escape. On an entity whose null means "shared with
                // every council" - see CouncilModelConfiguration.IsSharedWhenNull - a row with
                // no council is one every council may read and write, so there is no council
                // boundary here to cross. RefuseSharing below covers the separate question of
                // moving a row across that boundary.
                if (value is Guid written && written != councilId)
                {
                    throw new InvalidOperationException(
                        $"Cannot write {ArticleFor(entityName)} {entityName} belonging to " +
                        $"council {written} while " +
                        $"signed in to council {councilId}. The request named a council the " +
                        "signed-in account is not a member of.");
                }
            }

            // Changing a shared row into one council's, or one council's into a shared row, is
            // a change to who can see it, and a user confined to a single council is not in a
            // position to make it: in one direction they would be taking a record the other
            // councils rely on - the district undertaker - out of their reach, and in the
            // other they would be handing their own council's trader to everybody else.
            // Neither is refused by the council comparison above, because one side of the
            // change is null and null is nobody's council.
            //
            // An unconfined administrator may do both, which is how a provider becomes shared
            // in the first place; IsScoped is false for them and this method does not run.
            static void RefuseSharing(Type clrType, object original, object current)
            {
                if (!CouncilModelConfiguration.IsSharedWhenNull(clrType))
                {
                    return;
                }

                if ((original == null) == (current == null))
                {
                    return;
                }

                throw new InvalidOperationException(
                    $"Cannot change whether a {clrType.Name} is shared between councils while "
                    + "signed in to a single council. Registering it in a village makes it that "
                    + "council's, and clearing the village makes it every council's - both are "
                    + "decisions for an administrator who is not confined to one council.");
            }
        }

        /// <summary>
        /// Stamps the current tenant onto every new tenant-scoped entity.
        /// </summary>
        /// <remarks>
        /// <para>
        /// Done centrally because the column is a shadow property: no service or controller
        /// can set it, so none of them can get it wrong or forget it.
        /// </para>
        /// <para>
        /// An insert with no tenant in scope and no suppression is refused rather than
        /// written with an empty tenant, which would create a row no council could ever
        /// see and that the filters would hide from everyone.
        /// </para>
        /// </remarks>
        private void StampTenantOnNewEntities()
        {
            var tenantId = TenantId;
            var suppressed = IsSuppressed;

            foreach (var entry in ChangeTracker.Entries().ToList())
                {
                if (entry.State != EntityState.Added ||
                    !TenantModelConfiguration.IsTenantScoped(entry.Metadata.ClrType))
                {
                    continue;
                }

                var property = entry.Metadata.FindProperty(TenantModelConfiguration.TenantIdProperty);
                if (property == null)
                {
                    continue;
                }

                var current = entry.Property(TenantModelConfiguration.TenantIdProperty);

                // A suppressed operation (seeding, migration) may set the tenant itself.
                if (current.CurrentValue is Guid existing && existing != Guid.Empty)
                {
                    continue;
                }

                if (tenantId == Guid.Empty)
                {
                    if (suppressed)
                    {
                        continue;
                    }

                    throw new InvalidOperationException(
                        $"Cannot save a new {entry.Metadata.ClrType.Name} without a tenant. " +
                        "The signed-in user has no tenantId claim, or this is a background " +
                        "operation that should run inside ITenantContext.SuppressFilter().");
                }

                current.CurrentValue = tenantId;
            }
        }
    }
}
