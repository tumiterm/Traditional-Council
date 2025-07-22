// <copyright file="CircumcisionInitiateService.cs" company="Forek ICT Services">
//     Copyright © Forek ICT Services.
// </copyright>
// Created By:      Itumeleng Oliphant - (on DESKTOP-72504AI)
// Created Date:    22/06/2025 13:29 PM
// Purpose:         Defines the CircumcisionInitiateService.

#region Usings
using AutoMapper;
using ForekBase.Application.Common.GuardClauses;
using ForekBase.Application.Common.Interfaces;
using ForekBase.Domain.Entities;
using ForekBase.Domain;
using ForekBase.Domain.Entities.Common;
using ForekBase.Domain.Entities.Enums;
using ForekBase.Domain.Entities.ViewModels;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using ForekBase.Application.Service.Community;
using ForekBase.Application.Common.Utility;
#endregion

namespace ForekBase.Application.Service.Initiation
{
    /// <summary>
    /// Service responsible for managing Initiates operations.
    /// </summary>
    public class CircumcisionInitiateService : ICircumcisionInitiateService
    {
        #region Private Fields
        private readonly IUnitOfWork _context;
        private readonly ILogger<CircumcisionInitiateService> _logger;
        private readonly ICommunityMembersService _communityMembersService;
        private readonly IMapper _mapper;
        #endregion

        /// <summary>
        /// Initializes a new instance of the <see cref="CircumcisionInitiateService"/> class.
        /// </summary>
        /// <param name="context">The database context.</param>
        /// <param name="logger">The logger instance.</param>
        /// <param name="mapper">The auto mapper instance.</param>
        public CircumcisionInitiateService(IUnitOfWork context, ILogger<CircumcisionInitiateService> logger, IMapper mapper, ICommunityMembersService communityMembersService)
        {
            _context = context ?? throw new ArgumentNullException(nameof(context));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
            _mapper = mapper ?? throw new ArgumentNullException(nameof(mapper));
            _communityMembersService = communityMembersService ?? throw new ArgumentNullException(nameof(communityMembersService));

        }

        /// <summary>
        /// Asynchronously adds a new Initiate to the database.
        /// </summary>
        /// <param name="circumcisionInitiateViewModel">The view model containing the Initiate details to add.</param>
        /// <returns>A <see cref="ValidationResponse"/> indicating success or containing an error message if the operation fails.</returns>
        /// <exception cref="Exception">Thrown if an unexpected error occurs during the operation.</exception>
        public async Task<ValidationResponse> AddCircumcisionInitiateAsync(CircumcisionInitiateViewModel circumcisionInitiateViewModel)
        {
            Guard.AgainstNull(circumcisionInitiateViewModel, nameof(circumcisionInitiateViewModel));

            var exists = await _context.CircumcisionInitiates.DoesEntityExistAsync<CircumcisionInitiate>(sch => sch.CommunityMemberId == circumcisionInitiateViewModel.CommunityMemberId);

            if (exists)
            {
                const string errorMessage = "This community member is already registered as an initiate.";
                _logger.LogError(errorMessage);
                return new ValidationResponse(errorMessage);
            }

            try
            {
                var circumcisionInitiates = _mapper.Map<CircumcisionInitiate>(circumcisionInitiateViewModel);

                //get member to see if they are not below 18
                var getCommunityMember = await _communityMembersService.GetCommunityMemberByIdAsync(circumcisionInitiates.CommunityMemberId);
                var age = ValidationHelper.CalculateAge(true, getCommunityMember.IDNumber);

                if(age == 0)
                {
                    return new ValidationResponse("System is not yet configured to work with non-South Africans.");
                }

                if (age < 18)
                {
                    _logger.LogWarning("Attempted to register minor (Age: {Age})", age);
                    return new ValidationResponse("Unable to register a minor - registration starts from 18 years.");
                }

                var results = await _context.CircumcisionInitiates.CreateEntityAsync(circumcisionInitiates);

                var saveResult = await _context.SaveChangesAsync();

                if (!saveResult.IsError)
                {
                    return new ValidationResponse();
                }
                else
                {
                    string errorMessage = "Failed to save the Initiate";
                    _logger.LogError(errorMessage);
                    return new ValidationResponse(errorMessage);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "An error occurred while adding the initiate.");
                return new ValidationResponse("An unexpected error occurred while processing the request.");
            }
        }

        /// <summary>
        /// Asynchronously deletes an Initiate from the database.
        /// </summary>
        /// <param name="circumcisionInitiateViewModel">The view model containing the Initiate details, including the ID of the Initiate to delete.</param>
        /// <returns>A <see cref="ValidationResponse"/> indicating success or containing an error message if the operation fails.</returns>
        /// <exception cref="Exception">Thrown if an unexpected error occurs during the operation.</exception>
        public async Task<ValidationResponse> DeleteCircumcisionInitiateAsync(CircumcisionInitiateViewModel circumcisionInitiateViewModel)
        {
            Guard.AgainstNull(circumcisionInitiateViewModel, nameof(circumcisionInitiateViewModel));

            Guard.AgainstEmptyGuid(circumcisionInitiateViewModel.Id, nameof(circumcisionInitiateViewModel.Id));

            try
            {
                var CircumcisionInitiates = await _context.CircumcisionInitiates.GetEntityAsync<CircumcisionInitiate>(sch => sch.Id == circumcisionInitiateViewModel.Id);

                if (CircumcisionInitiates == null)
                {
                    string errorMessage = "Initiate not found";
                    _logger.LogError(errorMessage);
                    return new ValidationResponse(errorMessage);
                }

                await _context.CircumcisionInitiates.DeleteEntityAsync(CircumcisionInitiates);
                var saveResult = await _context.SaveChangesAsync();

                if (!saveResult.IsError)
                {
                    return new ValidationResponse();
                }
                else
                {
                    string errorMessage = "Failed to delete the Initiate";
                    _logger.LogError(errorMessage);
                    return new ValidationResponse(errorMessage);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "An error occurred while deleting the Initiate");
                return new ValidationResponse("An error occurred while deleting the Initiate");
            }
        }

        /// <summary>
        /// Asynchronously retrieves all Initiate from the database.
        /// </summary>
        /// <returns>An <see cref="IEnumerable{InitiationSchoolViewModel}"/> containing all Initiate, or an empty collection if none are found.</returns>
        /// <exception cref="Exception">Thrown if an unexpected error occurs during the retrieval process.</exception>
        public async Task<IEnumerable<CircumcisionInitiateViewModel>> GetAllCircumcisionInitiatesAsync()
        {
            try
            {
                var initiationSchools = await _context.CircumcisionInitiates.GetAllAsync<CircumcisionInitiate>(includes: "CommunityMember,InitiationSchool");

                if (initiationSchools == null || !initiationSchools.Any())
                {
                    _logger.LogInformation("No Initiates found");
                    return Enumerable.Empty<CircumcisionInitiateViewModel>();
                }

                return _mapper.Map<IEnumerable<CircumcisionInitiateViewModel>>(initiationSchools);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "An error occurred while retrieving Initiates...");
                throw;
            }
        }

        /// <summary>
        /// Asynchronously retrieves a Initiate by its unique identifier.
        /// </summary>
        /// <param name="Id">The unique identifier of the Initiate to retrieve.</param>
        /// <returns>A <see cref="InitiationSchoolViewModel"/> representing the Initiate, or null if not found.</returns>
        /// <exception cref="Exception">Thrown if an unexpected error occurs during the retrieval process.</exception>
        public async Task<CircumcisionInitiateViewModel> GetCircumcisionInitiateByIdAsync(Guid Id)
        {
            Guard.AgainstEmptyGuid(Id, nameof(Id));

            try
            {
                var initationSchool = await _context.CircumcisionInitiates.GetEntityAsync<CircumcisionInitiate>(sch => sch.Id == Id);

                Guard.AgainstNull(initationSchool, nameof(initationSchool));

                return _mapper.Map<CircumcisionInitiateViewModel>(initationSchool);

            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "An error occurred while retrieving the Initation-School");
                throw;
            }
        }

        /// <summary>
        /// Asynchronously updates an existing Initiate in the database.
        /// </summary>
        /// <param name="circumcisionInitiateViewModel">The view model containing the updated Initiate details.</param>
        /// <returns>A <see cref="ValidationResponse"/> indicating success or containing an error message if the operation fails.</returns>
        /// <exception cref="Exception">Thrown if an unexpected error occurs during the operation.</exception>
        public async Task<ValidationResponse> UpdateCircumcisionInitiateAsync(CircumcisionInitiateViewModel circumcisionInitiateViewModel, CircumcisionPartialViewModel partialViewModel)
        {
            Guard.AgainstNull(circumcisionInitiateViewModel, nameof(circumcisionInitiateViewModel));

            Guard.AgainstEmptyGuid(circumcisionInitiateViewModel.Id, nameof(circumcisionInitiateViewModel.Id));

            try
            {
                var existingInitiationSchool = await _context.CircumcisionInitiates.GetEntityAsync<CircumcisionInitiate>(sch => sch.Id == circumcisionInitiateViewModel.Id);

                Guard.AgainstNull(circumcisionInitiateViewModel, nameof(existingInitiationSchool));

                _mapper.Map(existingInitiationSchool, circumcisionInitiateViewModel);

                existingInitiationSchool.Status = partialViewModel.Status;
                existingInitiationSchool.FatalityDetail = partialViewModel.FatalityDetail;

                var results = await _context.ServiceProvider.UpdateEntityAsync(existingInitiationSchool);

                if (results!= null)
                {
                    return new ValidationResponse();
                }
                else
                {
                    string errorMessage = "Failed to update the Initiate";
                    _logger.LogError(errorMessage);
                    return new ValidationResponse(errorMessage);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "An error occurred while updating the Initiate");
                return new ValidationResponse("An error occurred while updating the Initiate");
            }
        }
    }
}
