// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Created By:      IF Oliphant (on IFOliphantPC)
// Created Date:    01/01/2025 14:33 PM
// Purpose:         Defines the ApplicationDbContext Class


#region Usings
using ForekBase.Domain.Entities;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection.Emit;
using System.Text;
using System.Threading.Tasks;
#endregion

namespace ForekBase.Infrastructure.Data
{
    public class ApplicationDbContext : DbContext
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : base(options) { }

        #region DbSets
        public DbSet<Address> addresses { get; set; }
        public DbSet<ContactDetails> Contacts { get; set; }
        public DbSet<Survey> Surveys { get; set; }
        public DbSet<Question> Questions { get; set; }
        public DbSet<Chief> Chief { get; set; }
        public DbSet<CommunityMember> Members { get; set; }
        public DbSet<Domain.Entities.TraditionalCouncil> TraditionalCouncil { get; set; }
        public DbSet<TraditionalCouncilOffice> Offices { get; set; }
        public DbSet<TraditionalCouncilMembers> CouncilMembers { get; set; }
        public DbSet<Family> Families { get; set; }
        public DbSet<Headsman> Headsmen { get; set; }
        public DbSet<Qualification> Qualifications { get; set; }
        public DbSet<Village> Villages { get; set; }
        public DbSet<Dispute> Disputes { get; set; }
        public DbSet<DisciplinaryAction> DisciplinaryActions { get; set; }
        public DbSet<Hearing> Hearing { get; set; }

        #endregion

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            // CommunityMember to Family relationship

            modelBuilder.Entity<CommunityMember>()
                .HasOne(cm => cm.Family)
                .WithMany(f => f.CommunityMembers)
                .HasForeignKey(cm => cm.FamilyId)
                .OnDelete(DeleteBehavior.Restrict);

            // Village to Chief (CommunityMember) relationship
            modelBuilder.Entity<Village>()
                .HasOne(v => v.Chief)
                .WithMany()
                .HasForeignKey(v => v.ChiefId)
                .OnDelete(DeleteBehavior.SetNull);

            // CommunityMember self-reference for Spouse
            modelBuilder.Entity<CommunityMember>()
                .HasOne(cm => cm.Spouse)
                .WithOne()
                .HasForeignKey<CommunityMember>(cm => cm.SpouseId)
                .OnDelete(DeleteBehavior.Restrict);

            // Headsman relationship
            modelBuilder.Entity<Headsman>()
                .HasKey(h => new { h.VillageId, h.CommunityMemberId });

            modelBuilder.Entity<Headsman>()
                .HasOne(h => h.CommunityMember)
                .WithMany()
                .HasForeignKey(h => h.CommunityMemberId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<Headsman>()
                .HasOne(h => h.Village)
                .WithMany(v => v.Headsman)
                .HasForeignKey(h => h.VillageId)
                .OnDelete(DeleteBehavior.Restrict);

            // TraditionalCouncil and related entities
            modelBuilder.Entity<Domain.Entities.TraditionalCouncil>()
                .HasOne(tc => tc.Village)
                .WithOne(v => v.TraditionalCouncil)
                .HasForeignKey<Domain.Entities.TraditionalCouncil>(tc => tc.VillageId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<TraditionalCouncilMembers>()
                .HasKey(tcm => new { tcm.TraditionalCouncilId, tcm.CommunityMemberId });

            modelBuilder.Entity<TraditionalCouncilMembers>()
                .HasOne(tcm => tcm.CommunityMember)
                .WithMany()
                .HasForeignKey(tcm => tcm.CommunityMemberId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<TraditionalCouncilOffice>()
                .HasOne(tco => tco.TraditionalCouncil)
                .WithOne(tc => tc.Office)
                .HasForeignKey<TraditionalCouncilOffice>(tco => tco.TraditionalCouncilId)
                .OnDelete(DeleteBehavior.Restrict);
        }

    }
}
