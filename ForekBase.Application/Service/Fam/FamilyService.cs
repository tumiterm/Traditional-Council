// <copyright file="FamilyService.cs" company="Forek ICT Services">
//     Copyright © Forek ICT Services.
// </copyright>
// Created By:      Itumeleng Oliphant - (on DESKTOP-72504AI)
// Created Date:    05/04/2025 19:23 PM
// Purpose:         Defines the FamilyService class

#region Usings
using AutoMapper;
using ForekBase.Application.Common.Interfaces;
using ForekBase.Domain.Entities;
using ForekBase.Domain.Entities.Common;
using ForekBase.Domain.Entities.ViewModels.Family;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
#endregion

namespace ForekBase.Application.Service.Fam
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

        /// <summary>
        /// Adds a new family to the system after validating the input data.
        /// </summary>
        /// <param name="familyViewModel">The family data to be added.</param>
        /// <returns>
        /// A <see cref="ValidationResponse"/> indicating success or failure of the operation.
        /// </returns>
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

        /// <summary>
        /// Deletes a family record based on the provided unique identifier.
        /// </summary>
        /// <param name="familyId">The unique identifier of the family to delete.</param>
        /// <returns>
        /// A <see cref="ValidationResponse"/> indicating the result of the deletion operation.
        /// </returns>
        public async Task<ValidationResponse> DeleteFamilyAsync(Guid familyId)
        {
            throw new NotImplementedException();
        }

        /// <summary>
        /// Retrieves a list of families, optionally filtered by village ID or family identifier.
        /// </summary>
        /// <param name="villageId">Optional village ID to filter families.</param>
        /// <param name="familyIdentifier">Optional family identifier to filter families.</param>
        /// <returns>
        /// A list of <see cref="FamilyViewModel"/> representing the matching families.
        /// </returns>
        public async Task<IEnumerable<FamilyViewModel>> GetFamiliesAsync(Guid? villageId = null, string familyIdentifier = null)
        {
            IEnumerable<Family> families;

            if (!string.IsNullOrWhiteSpace(familyIdentifier))
            {
                families = await _context.Family.GetAllAsync<Family>(f => f.FamilyIdentifier == familyIdentifier, includes: "Village");
            }
            else if (villageId.HasValue && villageId.Value != Guid.Empty)
            {
                families = await _context.Family.GetAllAsync<Family>(f => f.VillageId == villageId.Value, includes: "Village");
            }
            else
            {
                families = await _context.Family.GetAllAsync<Family>(includes: "Village");
            }

            if (families == null || !families.Any())
            {
                return Enumerable.Empty<FamilyViewModel>();
            }

            return _mapper.Map<IEnumerable<FamilyViewModel>>(families);
        }

        public async Task<FamilyViewModel> GetFamilyAsync(Guid familyId)
        {
            if (familyId == Guid.Empty)
            {
                throw new ArgumentNullException(nameof(familyId));
            }

            var family = await _context.Family.GetEntityAsync<Family>(f => f.Id == familyId, includes: "Village"); ;   

            if (family == null)
            {
                throw new InvalidOperationException($"Family with ID {familyId} was not found.");
            }

           FamilyViewModel familyVM = new()
            {
                Id = family.Id,
                FamilyIdentifier = family.FamilyIdentifier,
                Surname = family.Surname,
                VillageId = family.VillageId,
                Description = family.Description,
                AncestralRoot = family.AncestralRoot,
                ClanName = family.ClanName,
                IsHeadOfFamily = family.IsHeadOfFamily,
                TraditionalTitle = family.TraditionalTitle,
                Village = family.Village,
            };

            return familyVM;
        }

        /// <summary>
        /// Updates the details of an existing family.
        /// </summary>
        /// <param name="familyViewModel">The updated family data.</param>
        /// <returns>
        /// A <see cref="ValidationResponse"/> indicating the result of the update operation.
        /// </returns>
        public Task<ValidationResponse> UpdateFamilyAsync(FamilyViewModel familyViewModel)
        {
            throw new NotImplementedException();
        }
    }
}
