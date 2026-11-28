// <copyright file="BeneficiaryService.cs" company="Forek ICT Services">
//     Copyright © Forek ICT Services.
// </copyright>
// Created By:      Itumeleng Oliphant - (on DESKTOP-72504AI)
// Created Date:    21/04/2025 18:11 PM
// Purpose:         Defines the BeneficiaryService Service

#region Usings
using AutoMapper;
using ForekBase.Application.Common.GuardClauses;
using ForekBase.Application.Common.Interfaces;
using ForekBase.Application.Service.Finance;
using ForekBase.Domain.Entities;
using ForekBase.Domain.Entities.Common;
using ForekBase.Domain.Entities.Finance;
using ForekBase.Domain.Entities.ViewModels;
using ForekBase.Domain.Entities.ViewModels.Community;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
#endregion

namespace ForekBase.Application.Service.Community
{
    /// <summary>
    /// Service responsible for managing Beneficiary operations.
    /// </summary>
    public class BeneficiaryService : IBeneficiaryService
    {
        #region Private Fields
        private readonly IUnitOfWork _context;
        private readonly ILogger<Beneficiary> _logger;
        private readonly IMapper _mapper;
        private readonly ICommunityMembersService _communityMembersService;
        #endregion

        /// <summary>
        /// Initializes a new instance of the <see cref="BeneficiaryService"/> class.
        /// </summary>
        /// <param name="context">The database context.</param>
        /// <param name="logger">The logger instance.</param>
        /// <param name="mapper">The auto mapper instance.</param>
        /// <param name="communityMembersService">The community member services.</param>
        public BeneficiaryService(IUnitOfWork context, ILogger<Beneficiary> logger, IMapper mapper, ICommunityMembersService communityMembersService)
        {
            _context = context ?? throw new ArgumentNullException(nameof(context));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
            _mapper = mapper ?? throw new ArgumentNullException(nameof(mapper));
            _communityMembersService = communityMembersService ?? throw new ArgumentNullException(nameof(communityMembersService));
        }

        /// <summary>
        /// Asynchronously adds a new beneficiary to the database.
        /// </summary>
        /// <param name="beneficiaryViewModel">The view model containing the beneficiary details to add.</param>
        /// <returns>A <see cref="ValidationResponse"/> indicating success or containing an error message if the operation fails.</returns>
        /// <exception cref="Exception">Thrown if an unexpected error occurs during the operation.</exception>
        public async Task<ValidationResponse> AddBeneficiaryAsync(BeneficiaryViewModel beneficiaryViewModel)
        {
            Guard.AgainstNull(beneficiaryViewModel, nameof(beneficiaryViewModel));
            Guard.AgainstEmptyGuid(beneficiaryViewModel.CommunityMemberId, nameof(beneficiaryViewModel.CommunityMemberId));

            #region keys
            Guid AddressId = Guid.NewGuid();
            Guid ContactId = Guid.NewGuid();
            #endregion

            if (string.IsNullOrWhiteSpace(beneficiaryViewModel.IdNumber) || !Regex.IsMatch(beneficiaryViewModel.IdNumber, @"^\d{13}$"))
            {
                _logger.LogWarning("Invalid IdNumber format: {IdNumber}", beneficiaryViewModel.IdNumber);
                return new ValidationResponse("Invalid ID number.");
            }

            if (beneficiaryViewModel.PercentageShare <= 0 || beneficiaryViewModel.PercentageShare > 100)
            {
                _logger.LogWarning("Invalid percentage share: {PercentageShare}", beneficiaryViewModel.PercentageShare);
                return new ValidationResponse("Percentage share must be between 1 and 100.");
            }

            try
            {
                var mainMember = await _communityMembersService.GetCommunityMemberByIdAsync(beneficiaryViewModel.CommunityMemberId);
                if (mainMember == null)
                {
                    _logger.LogWarning("Community member with ID {CommunityMemberId} not found.", beneficiaryViewModel.CommunityMemberId);
                    return new ValidationResponse("Community member does not exist.");
                }

                if (mainMember.IDNumber == beneficiaryViewModel.IdNumber)
                {
                    _logger.LogWarning("Beneficiary IdNumber {IdNumber} matches main member's IdNumber for CommunityMemberId {CommunityMemberId}.",
                        beneficiaryViewModel.IdNumber, beneficiaryViewModel.CommunityMemberId);
                    return new ValidationResponse("A community member cannot be their own beneficiary.");
                }

                var exists = await _context.Beneficiary.DoesEntityExistAsync<Beneficiary>(b => b.IdNumber == beneficiaryViewModel.IdNumber);

                if (exists)
                {
                     string errorMessage = $"Beneficiary with IdNumber {beneficiaryViewModel.IdNumber} already exists.";
                    _logger.LogWarning(errorMessage);
                    return new ValidationResponse(errorMessage);
                }

                var beneficiary = new Beneficiary
                {
                    DateOfBirth = beneficiaryViewModel.DateOfBirth,
                    IdNumber = beneficiaryViewModel.IdNumber,
                    Notes = beneficiaryViewModel.Notes,
                    FirstName = beneficiaryViewModel.FirstName,
                    LastName = beneficiaryViewModel.LastName,
                    Gender = beneficiaryViewModel.Gender,
                    PercentageShare = beneficiaryViewModel.PercentageShare,
                    CommunityMemberId = beneficiaryViewModel.CommunityMemberId,
                    IsPrimary = beneficiaryViewModel.IsPrimary,
                    Relationship = beneficiaryViewModel.Relationship,
                    ContactId = ContactId,
                    AddressId = AddressId,
                    Address = new Address
                    {
                        StreetLine = beneficiaryViewModel.Address,
                        AddressType = Domain.Entities.Enums.eAddressType.Residential,
                        Id = AddressId
                    },
                    Contact = new()
                    {
                        PhoneNumber = beneficiaryViewModel.ContactNumber,
                        Email = beneficiaryViewModel.Email,
                        SocialMediaHandle = null,
                        Website = null,
                        Id = ContactId
                    },
                    OtherNames = "N/A"
                };

                if (beneficiary == null)
                {
                    _logger.LogError("Failed to map BeneficiaryViewModel to Beneficiary entity.");
                    return new ValidationResponse("Failed to process beneficiary data.");
                }

                var results = await _context.Beneficiary.CreateEntityAsync(beneficiary);

                var saveResult = await _context.SaveChangesAsync();

                if (!saveResult.IsError)
                {
                    return new ValidationResponse();
                }
                else
                {
                    string errorMessage = $"Failed to save beneficiary with IdNumber {beneficiary.IdNumber}.";
                    _logger.LogWarning(errorMessage);
                    return new ValidationResponse(errorMessage);
                }
            }
            catch (DbUpdateException ex)
            {
                _logger.LogError(ex, "Unexpected error occurred while adding beneficiary with IdNumber {IdNumber}.", beneficiaryViewModel.IdNumber);
                return new ValidationResponse("An unexpected error occurred while processing the request.");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Unexpected error in AddBeneficiaryAsync for CommunityMemberId {CommunityMemberId}.",
                    beneficiaryViewModel.CommunityMemberId);
                return new ValidationResponse("An unexpected error occurred while processing the request.");
            }
        }

        /// <summary>
        /// Asynchronously retrieves a beneficiary by its unique identifier.
        /// </summary>
        /// <param name="id">The unique identifier of the beneficiary to retrieve.</param>
        /// <returns>A <see cref="BeneficiaryViewModel"/> representing the beneficiary, or null if not found.</returns>
        /// <exception cref="Exception">Thrown if an unexpected error occurs during the retrieval process.</exception>
        public async Task<BeneficiaryViewModel> GetBeneficiaryByIdAsync(Guid id)
        {
            Guard.AgainstEmptyGuid(id, nameof(id));

            try
            {
                var beneficiary = await _context.Beneficiary.GetEntityAsync<Beneficiary>(b => b.Id == id);

                Guard.AgainstNull(beneficiary, nameof(beneficiary));

                return _mapper.Map<BeneficiaryViewModel>(beneficiary);

            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "An error occurred while retrieving the beneficiary");
                throw;
            }
        }

        /// <summary>
        /// Retrieves all beneficiaries associated with a main member.
        /// </summary>
        /// <param name="mainMemberId">The ID of the main community member.</param>
        /// <returns>A collection of BeneficiaryViewModel objects.</returns>
        /// <exception cref="ArgumentException">Thrown when mainMemberId is empty.</exception>
        /// <exception cref="KeyNotFoundException">Thrown when the main member does not exist.</exception>
        /// <exception cref="InvalidOperationException">Thrown when mapping fails.</exception>
        public async Task<ICollection<BeneficiaryViewModel>> GetBeneficiariesByMainMemberIdAsync(Guid mainMemberId)
        {
            if (mainMemberId == Guid.Empty)
            {
                _logger.LogWarning("GetBeneficiariesByMainMemberIdAsync called with empty mainMemberId.");
                throw new ArgumentException("Main member ID cannot be empty.", nameof(mainMemberId));
            }

            try
            {
                var mainMemberExists = await _communityMembersService.GetCommunityMemberByIdAsync(mainMemberId);
                if (mainMemberExists == null)
                {
                    _logger.LogWarning("Community member with ID {MainMemberId} not found.", mainMemberId);
                    throw new KeyNotFoundException($"Community member with ID {mainMemberId} does not exist.");
                }


                var beneficiaries = await _context.Beneficiary.GetAllAsync<Beneficiary>(bn => bn.CommunityMemberId == mainMemberId);

                // Map to view models
                var beneficiaryViewModels = _mapper.Map<ICollection<BeneficiaryViewModel>>(beneficiaries);
                if (beneficiaryViewModels == null)
                {
                    _logger.LogError("Failed to map Beneficiaries to BeneficiaryViewModels for MainMemberId {MainMemberId}.", mainMemberId);
                    throw new InvalidOperationException("Failed to map beneficiaries to view models.");
                }

                _logger.LogInformation("Successfully retrieved {Count} beneficiaries for MainMemberId {MainMemberId}.",
                    beneficiaryViewModels.Count, mainMemberId);
                return beneficiaryViewModels;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Unexpected error occurred while retrieving beneficiaries for MainMemberId {MainMemberId}.", mainMemberId);
                throw;
            }
        }

        /// <summary>
        /// Asynchronously updates an existing beneficiary in the database.
        /// </summary>
        /// <param name="beneficiaryViewModel">The view model containing the updated beneficiary details.</param>
        /// <returns>A <see cref="ValidationResponse"/> indicating success or containing an error message if the operation fails.</returns>
        /// <exception cref="Exception">Thrown if an unexpected error occurs during the operation.</exception>
        public async Task<ValidationResponse> UpdateBeneficiaryAsync(BeneficiaryViewModel beneficiaryViewModel)
        {
            Guard.AgainstNull(beneficiaryViewModel, nameof(beneficiaryViewModel));

            Guard.AgainstEmptyGuid(beneficiaryViewModel.Id, nameof(beneficiaryViewModel.Id));

            try
            {
                var existingBeneficiary = await _context.Beneficiary.GetEntityAsync<Beneficiary>(b => b.Id == beneficiaryViewModel.Id);

                Guard.AgainstNull(beneficiaryViewModel, nameof(existingBeneficiary));

                _mapper.Map(beneficiaryViewModel, existingBeneficiary);
                await _context.Beneficiary.UpdateEntityAsync(existingBeneficiary);
                var saveResult = await _context.SaveChangesAsync();

                if (!saveResult.IsError)
                {
                    return new ValidationResponse();
                }
                else
                {
                    string errorMessage = "Failed to update the Beneficiary ";
                    _logger.LogError(errorMessage);
                    return new ValidationResponse(errorMessage);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "An error occurred while updating the Beneficiary ");
                return new ValidationResponse("An error occurred while updating the Beneficiary ");
            }
        }
    }
}
