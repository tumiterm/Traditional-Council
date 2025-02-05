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
    public class ApplicationDbContext : IdentityDbContext<ApplicationUser>
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : base(options) { }

        #region DbSets
        public DbSet<Survey> Surveys { get; set; }
        public DbSet<Question> Questions { get; set; }
        public DbSet<ApplicationUser> ApplicationUsers { get; set; }
        public DbSet<Chief> Chief { get; set; }
        public DbSet<CommunityMember> Members { get; set; }
        public DbSet<TraditionalCouncilOffice> Offices { get; set; }
        public DbSet<Household> Households { get; set; }
        public DbSet<Headsman> Headsmen { get; set; }

        #endregion

        protected override void OnModelCreating(ModelBuilder builder)
        {
            base.OnModelCreating(builder);

            builder.Entity<CommunityMember>()
                .HasOne(cm => cm.Household) 
                .WithMany(hh => hh.FamilyMembers) 
                .HasForeignKey(cm => cm.HouseholdId) 
                .OnDelete(DeleteBehavior.Cascade); 

            builder.Entity<Household>()
                .HasOne(hh => hh.HeadOfHousehold) 
                .WithOne() 
                .HasForeignKey<Household>(hh => hh.HeadOfHouseholdId) 
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<Village>()
              .HasOne(v => v.Headsman) // Village has one Headsman (Can always change later)
              .WithOne(h => h.Village) // Headsman has one Village (Can always change later)
              .HasForeignKey<Headsman>(h => h.VillageId) // Foreign key on Headsman
              .OnDelete(DeleteBehavior.Cascade); // Specify delete behavior
        }

    }
}
