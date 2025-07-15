// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Created By:      IF Oliphant (on IFOliphantPC)
// Created Date:    02/Jun/2025 11:02 PM
// Purpose:         Defines the VillageStatisticsViewModel.
#region
using System;
using System.Collections.Generic;
#endregion

namespace ForekBase.Domain.Entities.ViewModels
{
    public record VillageStatisticsViewModel
    {
        public Guid VillageId { get; set; }
        public string VillageName { get; set; }

        // Demographics
        public int TotalPopulation { get; set; }
        public int TotalYouth { get; set; }
        public int ChildrenCount { get; set; } // Age 0–12
        public int TeenCount { get; set; }     // Age 13–17
        public int YoungAdultCount { get; set; } // Age 18–35
        public int AdultCount { get; set; }    // Age 36–60
        public int ElderlyCount { get; set; }  // Age 60+

        // Gender and Nationality
        public int TotalMales { get; set; }
        public int TotalFemales { get; set; }
        public int TotalForeigners { get; set; }

        // Disability & Health
        public int PeopleWithDisabilities { get; set; }
        public int PeopleWithChronicIllnesses { get; set; }

        // Education
        public int CompletedHighSchool { get; set; }
        public int TertiaryQualified { get; set; }
        public int SchoolDropouts { get; set; }

        // Employment
        public int EmployedCount { get; set; }
        public int UnemployedCount { get; set; }
        public int SkilledWorkersCount { get; set; }

        // Marital Status
        public int SingleCount { get; set; }
        public int MarriedCount { get; set; }
        public int DivorcedCount { get; set; }
        public int WidowedCount { get; set; }

        // Household
        public int HouseholdCount { get; set; }
        public int PermanentHousingCount { get; set; }
        public int InformalHousingCount { get; set; }

        // Tribal Court & Conduct
        public int MisconductReports { get; set; }
        public Dictionary<string, int> OffenseTypeBreakdown { get; set; } = new();

        // Migration
        public int PeopleMovedOut { get; set; }
        public int NewArrivals { get; set; }

        // Social Services
        public int GrantRecipients { get; set; }
        public int TrainingProgramParticipants { get; set; }

        // Governance & Civic
        public int RegisteredVoters { get; set; }

        // Utility
        public DateTime ReportGeneratedAt { get; set; } = DateTime.UtcNow;
    }
}
