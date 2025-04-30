// <copyright file="CommunityMembersService.cs" company="Forek ICT Services">
//     Copyright © Forek ICT Services.
// </copyright>
// Created By:      Itumeleng Oliphant - (on DESKTOP-72504AI)
// Created Date:    21/04/2025 18:11 PM
// Purpose:         Defines the CommunityMembersService Service

#region Usings
using AutoMapper;
using ForekBase.Application.Common.Interfaces;
using ForekBase.Domain.Entities;
using ForekBase.Domain.Entities.Common;
using ForekBase.Domain.Entities.Enums;
using ForekBase.Domain.Entities.ViewModels.Community;
using ForekBase.Domain.Entities.ViewModels.Family;
using ForekBase.Domain.Entities.ViewModels.Village;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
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
        public async Task<ValidationResponse> AddCommunityMemberAsync(CommunityMemberViewModel request)
        {
            _logger.LogInformation("Adding new community member...");

            if (request == null)
            {
                return new ValidationResponse("Input data is null");
            }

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
                        Version ="1.0.0"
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
                    FamilyId = request.FamilyId,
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
                };

                var result = await _context.CommunityMembers.CreateEntityAsync(communityMember);

                if (result == null)
                {
                    return new ValidationResponse("Something went wrong while registering the member");
                }

                var finalResults = await _context.SaveChangesAsync();

                if(!finalResults.IsError)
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

        public Task<bool> DeleteCommunityMemberAsync(Guid id)
        {
            throw new NotImplementedException();
        }

        public async Task<IEnumerable<CommunityMemberViewModel>> GetAllCommunityMembersAsync()
        {
            var members = await _context.CommunityMembers.GetAllAsync<CommunityMember>(filter:null,includes: "ContactDetails,Qualification,Address");

            if(members == null || !members.Any())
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
                FamilyId = m.FamilyId,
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
                
            }).ToList();

        }


    

    public Task<CommunityMemberViewModel> GetCommunityMemberByIdAsync(Guid id)
        {
            throw new NotImplementedException();
        }

        public Task<CommunityMemberViewModel> GetCommunityMemberByIdNumberAsync(string idNumber)
        {
            throw new NotImplementedException();
        }
    }
}
