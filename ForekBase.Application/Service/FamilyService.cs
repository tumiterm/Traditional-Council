// <copyright file="FamilyService.cs" company="Forek ICT Services">
//     Copyright © Forek ICT Services.
// </copyright>
// Created By:      Itumeleng Oliphant - (on DESKTOP-72504AI)
// Created Date:    05/04/2025 19:523 PM
// Purpose:         Defines the FamilyService class

#region Usings
using AutoMapper;
using ForekBase.Application.Common.Interfaces;
using ForekBase.Domain.Entities;
using ForekBase.Domain.Entities.Common;
using ForekBase.Domain.Entities.ViewModels.Family;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
#endregion

namespace ForekBase.Application.Service
{
    /// <summary>
    /// Service responsible for managing family operations.
    /// </summary>
    public class FamilyService : IFamilyService
    {
        #region Private Fields
        private readonly IUnitOfWork _context;
        private readonly ILogger<FamilyService> _logger;
        private readonly IMapper _mapper;
        #endregion

        /// <summary>
        /// Initializes a new instance of the <see cref="FamilyService"/> class.
        /// </summary>
        /// <param name="context">The database context.</param>
        /// <param name="logger">The logger instance.</param>
        /// <param name="mapper">The auto mapper instance.</param>

        public FamilyService(IUnitOfWork context, ILogger<FamilyService> logger, IMapper mapper)
        {
            _context = context ?? throw new ArgumentNullException(nameof(context));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
            _mapper = mapper ?? throw new ArgumentNullException(nameof(mapper));
        }
        public async Task<ValidationResponse> AddFamilyAsync(FamilyViewModel familyViewModel)
        {
            if (familyViewModel == null)
            {
                return new ValidationResponse("Input data is null");
            }

            if (string.IsNullOrWhiteSpace(familyViewModel.FamilyIdentifier))
            {
                return new ValidationResponse("FamilyIdentifier cannot be empty.");
            }

            var exists = await _context.Family.DoesEntityExistAsync<Family>(f => f.Surname == familyViewModel.Surname);

            if (exists)
            {
                return new ValidationResponse("Family with this name already exists");
            }

            try
            {
                Family family = new()
                {
                    Id = Guid.NewGuid(),
                    FamilyIdentifier = familyViewModel.FamilyIdentifier,
                    Surname = familyViewModel.Surname,
                    VillageId = familyViewModel.VillageId,
                    Name = familyViewModel.Surname + familyViewModel.FamilyIdentifier,
                    Description = familyViewModel.Description,
                    AncestralRoot = familyViewModel.AncestralRoot,
                    ClanName = familyViewModel.ClanName,
                    IsHeadOfFamily = familyViewModel.IsHeadOfFamily,
                    TraditionalTitle = familyViewModel.TraditionalTitle,                   
                    IsActive = true,
                    CreatedOn = DateTime.UtcNow,
                    CreatedBy = "System",
                    ModifiedBy = "System",
                    ModifiedOn = DateTime.UtcNow,
                    Version = "1.0.0",
                };

                var results = await _context.Family.CreateEntityAsync(family);

                if (results == null)
                {
                    return new ValidationResponse("Something went wrong while creating the Family"); //overload == failure;
                }
                var finalResults = await _context.SaveChangesAsync();

                return new ValidationResponse(); //no overload == success;

            }
            catch (Exception ex)
            {
                throw new Exception(ex.Message);

            }
        }

        public async Task<ValidationResponse> DeleteFamilyAsync(Guid familyId)
        {
            throw new NotImplementedException();
        }

        public Task<IEnumerable<FamilyViewModel>> GetAllFamiliesAsync()
        {
            throw new NotImplementedException();
        }

        public async Task<IEnumerable<FamilyViewModel>> GetFamiliesByVillageIdAsync(Guid villageId)
        {
            if(villageId == Guid.Empty)
            {
                throw new ArgumentException("Village ID cannot be empty.", nameof(villageId));
            }

            var families = await _context.Family.GetAllAsync<Family>(v => v.VillageId == villageId);

            if (families == null || !families.Any())
            {
                return Enumerable.Empty<FamilyViewModel>();
            }

            var viewModelList = _mapper.Map<IEnumerable<FamilyViewModel>>(families).ToList();

            return viewModelList;
        }

        public Task<FamilyViewModel> GetFamily(Guid familyId)
        {
            throw new NotImplementedException();
        }

        public Task<ValidationResponse> UpdateFamilyAsync(FamilyViewModel familyViewModel)
        {
            throw new NotImplementedException();
        }
    }
}
