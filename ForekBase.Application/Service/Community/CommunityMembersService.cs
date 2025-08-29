// <copyright file="CommunityMembersService.cs" company="Forek ICT Services">
//     Copyright © Forek ICT Services.
// </copyright>
// Created By:      Itumeleng Oliphant - (on DESKTOP-72504AI)
// Created Date:    21/04/2025 18:11 PM
// Purpose:         Defines the CommunityMembersService Service

#region Usings
using AutoMapper;
using ForekBase.Application.Common.GuardClauses;
using ForekBase.Application.Common.Interfaces;
using ForekBase.Domain.Entities;
using ForekBase.Domain.Entities.Common;
using ForekBase.Domain.Entities.Enums;
using ForekBase.Domain.Entities.ViewModels;
using ForekBase.Domain.Entities.ViewModels.Community;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
#endregion

namespace ForekBase.Application.Service.Community
{
    /// <summary>
    /// Provides implementation for CommunityMembers-related operations.
    /// </summary>
    public class CommunityMembersService : ICommunityMembersService
    {
        #region Fields
        /// <summary>
        /// The unit of work used for accessing repositories and committing changes.
        /// </summary>
        private readonly IUnitOfWork _context;

        /// <summary>
        /// Logger instance for logging service operations and errors.
        /// </summary
        private readonly ILogger<CommunityMembersService> _logger;

        /// <summary>
        /// Auto-Mapper instance for for mapping.
        /// </summary
        private readonly IMapper _mapper;
        #endregion

        /// <summary>
        /// Initializes a new instance of the <see cref="CommunityMembersService"/> class.
        /// </summary>
        /// <param name="context">The unit of work for data access and persistence.</param>
        /// <param name="logger">The logger used for logging operations.</param>
        public CommunityMembersService(IUnitOfWork context, ILogger<CommunityMembersService> logger, IMapper mapper)
        {
            _context = context;
            _logger = logger;
            _mapper = mapper ?? throw new ArgumentNullException(nameof(mapper));
        }

        /// <summary>
        /// Asynchronously adds a new community member to the database.
        /// </summary>
        /// <param name="request">The view model containing the community member's details.</param>
        /// <returns>
        /// A <see cref="ValidationResponse"/> indicating the success or failure of the operation.
        /// </returns>
        /// <exception cref="Exception">Thrown when an unexpected error occurs during the operation.</exception>
        public async Task<ValidationResponse> AddCommunityMemberAsync(CommunityMemberViewModel request)
        {
            _logger.LogInformation("Adding new community member...");

            if (request == null)
            {
                return new ValidationResponse("Input data is null");
            }

            List<Beneficiary> beneficiaries = new();

            try
            {
                var exists = await _context.CommunityMembers.DoesEntityExistAsync<CommunityMember>(cm => cm.IDNumber == request.IDNumber);

                if (exists)
                {
                    return new ValidationResponse("Member already exists");
                }

                #region Global Id's
                request.Id = Guid.NewGuid();
                Guid addressId = Guid.NewGuid();
                Guid contactId = Guid.NewGuid();
                Guid qualificationId = Guid.NewGuid();
                #endregion

                CommunityMember communityMember = new()
                {
                    Address = new()
                    {
                        StreetLine = request.StreetLine,
                        AddressType = eAddressType.Residential,
                        city = request.City,
                        Province = request.Province,
                        PostalCode = request.PostalCode,
                        IsActive = true,
                        CreatedBy = "System",
                        CreatedOn = DateTime.Now,
                        Id = addressId,
                        ModifiedBy = "System",
                        ModifiedOn = DateTime.Now,
                        Version = "1.0.0"
                    },
                    AddressId = addressId,
                    ContactDetails = new()
                    {
                        Id = contactId,
                        SecondaryCellphoneNumber = request.PhoneNumber,
                        PrimaryCellphoneNumber = request.PhoneNumber,
                        Email = request.Email,
                    },
                    DateOfBirth = request.DateOfBirth,
                    ContactDetailsId = contactId,
                    FullName = request.FullName,
                    LastName = request.LastName,
                    Gender = request.Gender,
                    IDNumber = request.IDNumber,
                    IsEmployed = request.IsEmployed,
                    IsForeigner = request.IsForeigner,
                    IsDisabled = request.IsDisabled,
                    Occupation = request.Occupation,
                    Race = request.Race,
                    Title = request.Title,
                    YearOfDwellership = request.YearOfOccupancy,
                    IsActive = true,
                    CreatedBy = "System",
                    CreatedOn = DateTime.UtcNow,
                    ModifiedBy = "System",
                    ModifiedOn = DateTime.UtcNow,
                    Id = request.Id,
                    Version = "1.0.0",
                    QualificationId = qualificationId,
                    Qualification = new()
                    {
                        HighSchoolName = request.HighSchoolName,
                        Status = request.Status,
                        HasPostMatricQualification = request.HasPostMatricQualification,
                        HighestGradePassed = request.HighestGradePassed,
                        Name = request.QualificationName,
                        CreatedBy = "System",
                        CreatedOn = DateTime.UtcNow,
                        IsActive = true,
                        ModifiedBy = "System",
                        ModifiedOn = DateTime.UtcNow,
                        Version = "1.0.0",
                        Id = qualificationId,
                        QualificationFile = "File"

                    },
                    WardId = request.WardId,
                    VillageId = request.VillageId,
                    GetBeneficiaries = new List<Beneficiary>
                    {
                        new Beneficiary { FirstName = request.FullName, LastName = request.LastName } }
                    };

                var result = await _context.CommunityMembers.CreateEntityAsync(communityMember);

                if (result == null)
                {
                    return new ValidationResponse("Something went wrong while registering the member");
                }

                var finalResults = await _context.SaveChangesAsync();

                if (!finalResults.IsError)
                {
                    return new ValidationResponse();
                }

                return new ValidationResponse("Database save operation failed.");

            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to add Community Member");
                return new ValidationResponse("An unexpected error occurred.");
            }
        }

        /// <summary>
        /// Deletes a community member by their unique identifier.
        /// </summary>
        /// <param name="id">The unique identifier (GUID) of the community member to delete.</param>
        /// <returns>
        /// A <see cref="Task{bool}"/> representing the asynchronous operation, indicating whether the deletion was successful.
        /// </returns>
        /// <exception cref="NotImplementedException">Thrown as the method is not yet implemented.</exception>
        public Task<bool> DeleteCommunityMemberAsync(Guid id)
        {
            throw new NotImplementedException();
        }

        /// <summary>
        /// Retrieves all community members who are not deceased, including their related contact details, qualifications, address, village, and ward.
        /// </summary>
        /// <returns>
        /// A collection of <see cref="CommunityMemberViewModel"/> representing all active community members.
        /// Returns an empty collection if no members are found.
        /// </returns>
        public async Task<IEnumerable<CommunityMemberViewModel>> GetAllCommunityMembersAsync()
        {
            var members = await _context.CommunityMembers.GetAllAsync<CommunityMember>(filter: cm => !cm.IsDeceased, includes: "ContactDetails,Qualification,Address,Village,Ward");

            if (members == null || !members.Any())
            {
                return Enumerable.Empty<CommunityMemberViewModel>();
            }

            return members.Select(m => new CommunityMemberViewModel
            {
                DateOfBirth = m.DateOfBirth,
                IDNumber = m.IDNumber,
                IsDisabled = m.IsDisabled,
                FullName = m.FullName,
                LastName = m.LastName,
                IsEmployed = m.IsEmployed,
                Title = m.Title,
                Race = m.Race,
                Gender = m.Gender,
                Occupation = m.Occupation,
                YearOfOccupancy = m.YearOfDwellership,
                IsForeigner = m.IsForeigner,
                Id = m.Id,
                SpouseId = m.SpouseId,
                City = m.Address.city,
                PostalCode = m.Address.PostalCode,
                Province = m.Address.Province,
                StreetLine = m.Address.StreetLine,
                HighestGradePassed = m.Qualification.HighestGradePassed,
                QualificationId = m.QualificationId,
                HasPostMatricQualification = m.Qualification.HasPostMatricQualification,
                QualificationName = m.Qualification.Name,
                Email = m.ContactDetails.Email,
                PhoneNumber = m.ContactDetails.PrimaryCellphoneNumber,
                HighSchoolName = m.Qualification.HighSchoolName,
                Status = m.Qualification.Status,
                Ward = m.Ward,
                WardId = m.WardId,
                Qualification = m.Qualification,
                Village = m.Village,
                VillageId = m.VillageId,

            }).ToList();

        }

        /// <summary>
        /// Retrieves a community member by their unique identifier, including related contact details, qualifications, address, ward, and village.
        /// </summary>
        /// <param name="id">The unique identifier (GUID) of the community member.</param>
        /// <returns>
        /// A <see cref="CommunityMemberViewModel"/> representing the community member's details.
        /// </returns>
        /// <exception cref="ArgumentNullException">Thrown when the provided <paramref name="id"/> is an empty GUID.</exception>
        public async Task<CommunityMemberViewModel> GetCommunityMemberByIdAsync(Guid id)
        {
            if (id == Guid.Empty)
            {
                throw new ArgumentNullException(nameof(id));
            }

            var member = await _context.CommunityMembers.GetEntityAsync<CommunityMember>(cm => cm.Id == id, includes: "ContactDetails,Qualification,Address,Ward,Village");

            CommunityMemberViewModel memberViewModel = new()
            {
                City = member.Address.city,
                Province = member.Address.Province,
                PostalCode = member.Address.PostalCode,
                StreetLine = member.Address.StreetLine,
                Title = member.Title,
                FullName = member.FullName,
                LastName = member.LastName,
                IDNumber = member.IDNumber,
                Id = member.Id,
                HighSchoolName = member.Qualification.HighSchoolName,
                HasPostMatricQualification = member.Qualification.HasPostMatricQualification,
                DateOfBirth = member.DateOfBirth,
                Email = member.ContactDetails.Email,
                PhoneNumber = member.ContactDetails.PrimaryCellphoneNumber,
                HighestGradePassed = member.Qualification.HighestGradePassed,
                IsDisabled = member.IsDisabled,
                Race = member.Race,
                Occupation = member.Occupation,
                YearOfOccupancy = member.YearOfDwellership,
                Gender = member.Gender,
                IsEmployed = member.IsEmployed,
                QualificationId = member.QualificationId,
                QualificationName = member.Qualification.Name,
                IsForeigner = member.IsForeigner,
                Ward = member.Ward,
                WardId = member.WardId,
                Village = member.Village,
                VillageId = member.VillageId,
                Qualification = member.Qualification,
            };

            return memberViewModel;
        }

        /// <summary>
        /// Retrieves a community member by their ID number, including related contact details, qualifications, address, ward, and village.
        /// </summary>
        /// <param name="idNumber">The ID number of the community member.</param>
        /// <returns>
        /// A <see cref="CommunityMemberViewModel"/> representing the community member's details.
        /// </returns>
        /// <exception cref="ArgumentNullException">Thrown when the <paramref name="idNumber"/> is null or empty.</exception>
        /// <exception cref="Exception">Thrown when an unexpected error occurs during the operation.</exception>
        public async Task<CommunityMemberViewModel> GetCommunityMemberByIdNumberAsync(string idNumber)
        {
            Guard.AgainstNullOrEmpty(idNumber, nameof(idNumber));

            try
            {
                var member = await _context.CommunityMembers.GetEntityAsync<CommunityMember>(cm => cm.IDNumber == idNumber, includes: "ContactDetails,Qualification,Address,Ward.Municipality,Village");
                Guard.AgainstNull(member, nameof(member));

                var getMember = _mapper.Map<CommunityMemberViewModel>(member);

                return getMember;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex.Message, ex);
                throw new Exception(ex.StackTrace);
            }
        }

        /// <summary>
        /// Asynchronously retrieves contact information for all community members 
        /// who have either an email address or a primary cellphone number.
        /// </summary>
        /// <returns>
        /// A task that represents the asynchronous operation. The task result contains a collection of <see cref="ContactViewModel"/> instances.
        /// </returns>
        public async Task<ICollection<ContactViewModel>> GetAllContactInfoAsync()
        {
            var contacts = await _context.CommunityMembers.GetAllByAsync<CommunityMember, ContactViewModel>(
                includes: "ContactDetails",
                filter: m =>
                    !string.IsNullOrEmpty(m.ContactDetails.Email) ||
                    !string.IsNullOrEmpty(m.ContactDetails.PrimaryCellphoneNumber),
                        selector: m => new ContactViewModel
                        {
                            Email = m.ContactDetails.Email,
                            CellphoneNumber = m.ContactDetails.PrimaryCellphoneNumber
                        }
            );

            return contacts;
        }

        /// <summary>
        /// Asynchronously retrieves a collection of partial community member information, including name, last name, and ID.
        /// </summary>
        /// <returns>
        /// A <see cref="Task{ICollection{CommunityMemberPartialViewModel}}"/> containing a collection of partial community member view models.
        /// </returns>
        public async Task<ICollection<CommunityMemberPartialViewModel>> GetCommunityMembersPartialInfoAsync()
        {
            var contacts = await _context.CommunityMembers.GetAllByAsync<CommunityMember, CommunityMemberPartialViewModel>(
                filter: m =>
                    !string.IsNullOrEmpty(m.FullName) ||
                    !string.IsNullOrEmpty(m.LastName),
                        selector: m => new CommunityMemberPartialViewModel
                        {
                            Name = m.FullName,
                            LastName = m.LastName,
                            Id = m.Id
                        }
            );

            return contacts;
        }

        /// <summary>
        /// Asynchronously retrieves a collection of community members formatted for selection controls.
        /// </summary>
        /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
        /// <returns>
        /// A task that represents the asynchronous operation. The task result contains a collection of <see cref="SelectViewModel"/> instances.
        /// </returns>
        public async Task<IEnumerable<SelectViewModel>> GetCommunityMembersForSelectAsync(CancellationToken cancellationToken = default)
        {
            return await _context.CommunityMembers.GetAllByAsync<CommunityMember, SelectViewModel>(cm => !cm.IsDeceased, selector: cm => new SelectViewModel
            {
                Id = cm.Id,
                DisplayText = $"{cm.Title} {cm.FullName} {cm.LastName}"
            });
        }

        /// <summary>
        /// Asynchronously updates an existing community-member in the database.
        /// </summary>
        /// <param name="communityMemberViewModel">The view model containing the updated community-member details.</param>
        /// <returns>A <see cref="ValidationResponse"/> indicating success or containing an error message if the operation fails.</returns>
        /// <exception cref="Exception">Thrown if an unexpected error occurs during the operation.</exception>
        public async Task<ValidationResponse> UpdateCommunityMemberAsync(CommunityMemberViewModel communityMemberViewModel)
        {
            Guard.AgainstNull(communityMemberViewModel, nameof(communityMemberViewModel));
            Guard.AgainstEmptyGuid(communityMemberViewModel.Id, nameof(communityMemberViewModel.Id));

            try
            {
                var existingCommunityMember = await _context.CommunityMembers.GetEntityAsync<CommunityMember>(cm => cm.Id == communityMemberViewModel.Id && (!cm.IsDeceased));

                if (existingCommunityMember == null)
                {
                    string errorMessage = "Community-member not found";
                    _logger.LogError(errorMessage);
                    return new ValidationResponse(errorMessage);
                }

                _mapper.Map(communityMemberViewModel, existingCommunityMember);
                var member = await _context.CommunityMembers.UpdateEntityAsync(existingCommunityMember);
                await _context.SaveChangesAsync();

                if (member != null)
                {
                    return new ValidationResponse();
                }
                else
                {
                    string errorMessage = "Failed to update the Community-member";
                    _logger.LogError(errorMessage);
                    return new ValidationResponse(errorMessage);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "An error occurred while updating the Community-member");
                return new ValidationResponse("An error occurred while updating the Community-member");
            }
        }
    }
}
