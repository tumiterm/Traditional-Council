// <copyright file="HeadsmenService.cs" company="Forek ICT Services">
//     Copyright © Forek ICT Services.
// </copyright>
// Created By:      Itumeleng Oliphant - (on DESKTOP-72504AI)
// Created Date:    02/June/2025 11:22 AM
// Purpose:         Defines the VillageStatistics Service

#region Usings
using AutoMapper;
using ForekBase.Application.Common.Interfaces;
using ForekBase.Domain.Entities;
using ForekBase.Domain.Entities.ViewModels;
using Microsoft.Extensions.Logging;
using System;
using System.Linq;
using System.Threading.Tasks;
#endregion

namespace ForekBase.Application.Service.Report
{
    public class VillageStatisticsService : IVillageStatisticsService
    {
        #region Private Fields
        /// <summary>
        /// The unit of work used for accessing repositories and committing changes.
        /// </summary>
        private readonly IUnitOfWork _context;

        /// <summary>
        /// Logger instance for logging service operations and errors.
        /// </summary
        private readonly ILogger<VillageStatisticsService> _logger;

        /// <summary>
        /// Auto-Mapper instance for for mapping.
        /// </summary
        private readonly IMapper _mapper;
        #endregion

        public VillageStatisticsService(IUnitOfWork context, ILogger<VillageStatisticsService> logger, IMapper mapper)
        {
            _context = context;
            _logger = logger;
            _mapper = mapper;
        }

        public async Task<VillageStatisticsViewModel> GetVillageStatisticsAsync(Guid villageId)
        {
            var now = DateTime.UtcNow;

            //var members = await _context.CommunityMembers
            //    .Where(m => m.VillageId == villageId)
            //    .ToListAsync();

            var members = await _context.CommunityMembers.GetAllAsync<Domain.Entities.CommunityMember>(cm => cm.VillageId == villageId);
            var village = await _context.Village.GetEntityAsync<Domain.Entities.Village>(v => v.Id == villageId);
            var total = members.Count;
            //var membersList = members.ToList();

            var viewModel = new VillageStatisticsViewModel
            {
                VillageId = villageId,
                VillageName = village.Name,

                TotalPopulation = total,
                TotalYouth = members.Count(m => GetAge(m.DateOfBirth, now) <= 35),
                ChildrenCount = members.Count(m => GetAge(m.DateOfBirth, now) <= 12),
                TeenCount = members.Count(m => GetAge(m.DateOfBirth, now) is >= 13 and <= 17),
                YoungAdultCount = members.Count(m => GetAge(m.DateOfBirth, now) is >= 18 and <= 35),
                AdultCount = members.Count(m => GetAge(m.DateOfBirth, now) is >= 36 and <= 60),
                ElderlyCount = members.Count(m => GetAge(m.DateOfBirth, now) > 60),

                TotalMales = members.Count(m => m.Gender == Domain.Entities.Enums.eGender.Male),
                TotalFemales = members.Count(m => m.Gender == Domain.Entities.Enums.eGender.Female),
                TotalForeigners = members.Count(m => m.IsForeigner),
                PeopleWithDisabilities = members.Count(m => m.IsDisabled),
                //PeopleWithChronicIllnesses = members.Count(m => m.HasChronicIllness),

                CompletedHighSchool = members.Count(m => m.Qualification.HasPostMatricQualification),
                TertiaryQualified = members.Count(m => m.Qualification.HasPostMatricQualification),
                SchoolDropouts = members.Count(m => m.Qualification.Status == Domain.Entities.Enums.eStatus.Incomplete),

                EmployedCount = members.Count(m => m.IsEmployed),
                UnemployedCount = members.Count(m => !m.IsEmployed),
                //SkilledWorkersCount = members.Count(m => m.HasTechnicalSkill),

                //SingleCount = members.Count(m => m.),
                //MarriedCount = members.Count(m => m.MaritalStatus == "Married"),
                //DivorcedCount = members.Count(m => m.MaritalStatus == "Divorced"),
                //WidowedCount = members.Count(m => m.MaritalStatus == "Widowed"),

                HouseholdCount =  _context.CommunityMembers.GetAllAsync<CommunityMember>(h => h.VillageId == villageId).Result.Count(),
                //PermanentHousingCount = await _context.Households.CountAsync(h => h.Type == "Permanent" && h.VillageId == villageId),
                //InformalHousingCount = await _context.Households.CountAsync(h => h.Type == "Informal" && h.VillageId == villageId),

                //MisconductReports = await _context.TribalCourtCases.CountAsync(c => c.VillageId == villageId),
                //OffenseTypeBreakdown = await _context.TribalCourtCases
                //    .Where(c => c.VillageId == villageId)
                //    .GroupBy(c => c.OffenseType)
                //    .ToDictionaryAsync(g => g.Key, g => g.Count()),

                //PeopleMovedOut = await _context.MigrationLogs.CountAsync(m => m.OriginVillageId == villageId),
                //NewArrivals = await _context.MigrationLogs.CountAsync(m => m.DestinationVillageId == villageId),

                //GrantRecipients = members.Count(m => m.ReceivesGrant),
                //TrainingProgramParticipants = members.Count(m => m.IsInTrainingProgram),

                //RegisteredVoters = members.Count(m => m.IsRegisteredVoter),

                ReportGeneratedAt = now
            };
            return viewModel;

            throw new NotImplementedException();
        }

        private int GetAge(DateTime dateOfBirth, DateTime now)
        {
            var age = now.Year - dateOfBirth.Year;
            if (dateOfBirth > now.AddYears(-age)) age--;
            return age;
        }
    }
}
    

