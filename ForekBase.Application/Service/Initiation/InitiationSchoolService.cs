// <copyright file="InitiationSchoolService.cs" company="Forek ICT Services">
//     Copyright © Forek ICT Services.
// </copyright>
// Created By:      Itumeleng Oliphant - (on DESKTOP-72504AI)
// Created Date:    21/Jun/2025 11:39 AM
// Purpose:         Defines the InitiationSchoolService.

#region Usings
using AutoMapper;
using ForekBase.Application.Common.GuardClauses;
using ForekBase.Application.Common.Interfaces;
using ForekBase.Domain;
using ForekBase.Domain.Entities;
using ForekBase.Domain.Entities.Common;
using ForekBase.Domain.Entities.Enums;
using ForekBase.Domain.Entities.ViewModels;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
#endregion

namespace ForekBase.Application.Service.Initiation
{
    /// <summary>
    /// Service responsible for managing Initiation-School operations.
    /// </summary>
    public class InitiationSchoolService : IInitiationSchoolService
    {
        #region Private Fields
        private readonly IUnitOfWork _context;
        private readonly ILogger<InitiationSchoolService> _logger;
        private readonly IMapper _mapper;
        #endregion

        /// <summary>
        /// Initializes a new instance of the <see cref="InitiationSchoolService"/> class.
        /// </summary>
        /// <param name="context">The database context.</param>
        /// <param name="logger">The logger instance.</param>
        /// <param name="mapper">The auto mapper instance.</param>
        public InitiationSchoolService(IUnitOfWork context, ILogger<InitiationSchoolService> logger, IMapper mapper)
        {
            _context = context ?? throw new ArgumentNullException(nameof(context));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
            _mapper = mapper ?? throw new ArgumentNullException(nameof(mapper));
        }

        /// <summary>
        /// Asynchronously adds a new Initiation-School to the database.
        /// </summary>
        /// <param name="initiationSchoolViewModel">The view model containing the Initiation-School details to add.</param>
        /// <returns>A <see cref="ValidationResponse"/> indicating success or containing an error message if the operation fails.</returns>
        /// <exception cref="Exception">Thrown if an unexpected error occurs during the operation.</exception>
        public async Task<ValidationResponse> AddInitiationSchoolAsync(InitiationSchoolViewModel initiationSchoolViewModel)
        {
            Guard.AgainstNull(initiationSchoolViewModel, nameof(initiationSchoolViewModel));

            var exists = await _context.InitiationSchool.DoesEntityExistAsync<InitiationSchool>(sch => sch.Name == initiationSchoolViewModel.Name);

            if (exists)
            {
                string errorMessage = "Initiation-School with this name already exists";
                _logger.LogError(errorMessage);
                return new ValidationResponse(errorMessage);
            }

            try
            {
                Guid key = Guid.NewGuid();
                Guid initSkulIdKey = Guid.NewGuid();

                var initiationSchool = new InitiationSchool()
                {
                    Id = initSkulIdKey,
                    AdminRemarks = initiationSchoolViewModel.AdminRemarks,
                    DateApproved = null,
                    DateRegistered = DateTime.UtcNow,
                    LeadInstructorName = initiationSchoolViewModel?.LeadInstructorName, 
                    Name = initiationSchoolViewModel?.Name, 
                    OperatingFrom = initiationSchoolViewModel?.OperatingFrom,
                    OperatingTo = initiationSchoolViewModel?.OperatingTo,
                    VillageId = initiationSchoolViewModel.VillageId,
                    Status = eInitiationStatus.Pending,
                    ContactId = key,
                    MunicipalityId = initiationSchoolViewModel.MunicipalityId,
                    RegistrationFee = initiationSchoolViewModel.RegistrationFee,
                    PracticeNumber = initiationSchoolViewModel.PracticeNumber,
                    Contact = new()
                    {
                        Id = key,
                        Email = initiationSchoolViewModel?.Email,
                        PhoneNumber = initiationSchoolViewModel?.PhoneNumber,
                        Name = $"{initiationSchoolViewModel?.Name}.ContactDetails",
                    },
                    PermitDocuments = new List<InitiationSchoolPermitDocument>
                    {
                        new InitiationSchoolPermitDocument
                        {
                            Id = Guid.NewGuid(),
                            Description = "Initial permit",
                            InitiationSchoolId = initSkulIdKey,
                            UploadedOn = DateTime.UtcNow,
                            FilePath = initiationSchoolViewModel.FilePath
                        }
                    }
                };

                var results = await _context.InitiationSchool.CreateEntityAsync(initiationSchool);

                var saveResult = await _context.SaveChangesAsync();

                if (!saveResult.IsError)
                {
                    return new ValidationResponse();
                }
                else
                {
                    string errorMessage = "Failed to save the Initiation-School";
                    _logger.LogError(errorMessage);
                    return new ValidationResponse(errorMessage);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "An error occurred while adding the Initiation-School");
                return new ValidationResponse("An error occurred while adding the Initiation-School");
            }
        }

        /// <summary>
        /// Asynchronously deletes an Initiation-School from the database.
        /// </summary>
        /// <param name="initiationSchoolViewModel">The view model containing the Initiation-School details, including the ID of the Initiation-School to delete.</param>
        /// <returns>A <see cref="ValidationResponse"/> indicating success or containing an error message if the operation fails.</returns>
        /// <exception cref="Exception">Thrown if an unexpected error occurs during the operation.</exception>
        public async Task<ValidationResponse> DeleteInitiationSchoolAsync(InitiationSchoolViewModel initiationSchoolViewModel)
        {
            Guard.AgainstNull(initiationSchoolViewModel, nameof(initiationSchoolViewModel));

            Guard.AgainstEmptyGuid(initiationSchoolViewModel.Id, nameof(initiationSchoolViewModel.Id));    

            try
            {
                var initiationSchool = await _context.InitiationSchool.GetEntityAsync<InitiationSchool>(sch => sch.Id == initiationSchoolViewModel.Id);

                if (initiationSchool == null)
                {
                    string errorMessage = "Initiation-School not found";
                    _logger.LogError(errorMessage);
                    return new ValidationResponse(errorMessage);
                }

                await _context.InitiationSchool.DeleteEntityAsync(initiationSchool);
                var saveResult = await _context.SaveChangesAsync();

                if (!saveResult.IsError)
                {
                    return new ValidationResponse();
                }
                else
                {
                    string errorMessage = "Failed to delete the Initiation-School";
                    _logger.LogError(errorMessage);
                    return new ValidationResponse(errorMessage);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "An error occurred while deleting the Initiation-School");
                return new ValidationResponse("An error occurred while deleting the Initiation-School");
            }
        }

        /// <summary>
        /// Asynchronously retrieves all Initiation-School from the database.
        /// </summary>
        /// <returns>An <see cref="IEnumerable{InitiationSchoolViewModel}"/> containing all Initiation-School, or an empty collection if none are found.</returns>
        /// <exception cref="Exception">Thrown if an unexpected error occurs during the retrieval process.</exception>
        public async Task<IEnumerable<InitiationSchoolViewModel>> GetAllInitiationSchoolsAsync()
        {
            try
            {
                var initiationSchools = await _context.InitiationSchool.GetAllAsync<InitiationSchool>(includes: "Contact,Municipality,Village,Initiates,Initiates.CommunityMember,PermitDocuments");

                if (initiationSchools == null || !initiationSchools.Any())
                {
                    _logger.LogInformation("No Initiation-Schools found");
                    return Enumerable.Empty<InitiationSchoolViewModel>();
                }

                return _mapper.Map<IEnumerable<InitiationSchoolViewModel>>(initiationSchools);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "An error occurred while retrieving Initiation-Schools...");
                throw;
            }
        }

        /// <summary>
        /// Asynchronously retrieves a Initiation-School by its unique identifier.
        /// </summary>
        /// <param name="id">The unique identifier of the Initiation-School to retrieve.</param>
        /// <returns>A <see cref="InitiationSchoolViewModel"/> representing the Initiation-School, or null if not found.</returns>
        /// <exception cref="Exception">Thrown if an unexpected error occurs during the retrieval process.</exception>
        public async Task<InitiationSchoolViewModel> GetInitiationSchoolByIdAsync(Guid Id)
        {
            Guard.AgainstEmptyGuid(Id, nameof(Id));

            try
            {
                var initationSchool = await _context.InitiationSchool.GetEntityAsync<InitiationSchool>(sch => sch.Id == Id);

                Guard.AgainstNull(initationSchool, nameof(initationSchool));    

                return _mapper.Map<InitiationSchoolViewModel>(initationSchool);

            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "An error occurred while retrieving the Initation-School");
                throw;
            }
        }

        /// <summary>
        /// Asynchronously updates an existing Initiation-School in the database.
        /// </summary>
        /// <param name="initiationSchoolViewModel">The view model containing the updated Initiation-School details.</param>
        /// <returns>A <see cref="ValidationResponse"/> indicating success or containing an error message if the operation fails.</returns>
        /// <exception cref="Exception">Thrown if an unexpected error occurs during the operation.</exception>
        public async Task<ValidationResponse> UpdateInitiationSchoolAsync(InitiationSchoolViewModel initiationSchoolViewModel)
        {
            Guard.AgainstNull(initiationSchoolViewModel, nameof(initiationSchoolViewModel));

            Guard.AgainstEmptyGuid(initiationSchoolViewModel.Id, nameof(initiationSchoolViewModel.Id));

            try
            {
                var existingInitiationSchool = await _context.InitiationSchool.GetEntityAsync<InitiationSchool>(sch => sch.Id == initiationSchoolViewModel.Id);

                Guard.AgainstNull(existingInitiationSchool, nameof(existingInitiationSchool));

                _mapper.Map(initiationSchoolViewModel, existingInitiationSchool);
                await _context.ServiceProvider.UpdateEntityAsync(existingInitiationSchool);
                var saveResult = await _context.SaveChangesAsync();

                if (!saveResult.IsError)
                {
                    return new ValidationResponse();
                }
                else
                {
                    string errorMessage = "Failed to update the Initiation-School";
                    _logger.LogError(errorMessage);
                    return new ValidationResponse(errorMessage);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "An error occurred while updating the Initiation-School");
                return new ValidationResponse("An error occurred while updating the Initiation-School");
            }
        }
    }
}
