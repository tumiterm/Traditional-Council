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
using ForekBase.Domain.Entities.Events;
using ForekBase.Domain.Entities.Finance;
using ForekBase.Domain.Entities.Permissions;
using ForekBase.Domain.Entities.Trading;
using Microsoft.EntityFrameworkCore;
#endregion

namespace ForekBase.Infrastructure.Data
{
    public class ApplicationDbContext : DbContext
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : base(options) { }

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
        }
    }
}
